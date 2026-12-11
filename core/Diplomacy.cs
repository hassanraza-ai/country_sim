using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum DiplomaticAction { StateVisit = 1, Summit, Sanctions, Aid, CulturalExchange }
public enum AgreementKind { None, Trade, Cultural, NonAggression, PortsForum }

public readonly record struct DiplomaticOrder(CountryId Target, DiplomaticAction Action, AgreementKind Agreement = AgreementKind.None);

public sealed record ScheduledDiplomaticOrder(DateOnly Month, DiplomaticOrder Order);

public sealed class ScheduledDiplomacyException(string message) : ArgumentException(message)
{
}

public sealed record DiplomaticActionDefinition(
    DiplomaticAction Id, string Name, string Description, double Cost, int Relation, int Trust, double DemandGrowth = 0);

public sealed record AgreementDefinition(
    AgreementKind Id, string Name, string Description, int MinimumRelation, int MinimumTrust, int DurationMonths,
    double MonthlyCost = 0, double DemandGrowth = 0, int MonthlyTrust = 0);

public sealed record BilateralRelation(CountryId Partner, int Relation, int Trust);
public sealed record DiplomaticAgreement(AgreementKind Kind, CountryId? Partner, DateOnly Starts, DateOnly? Expires);
public sealed record TradeSanction(CountryId Partner, DateOnly Expires);
public sealed record DiplomaticDispatch(DateOnly Month, DiplomaticOrder Order, string Result);
public sealed record DiplomacySnapshot(
    ImmutableArray<BilateralRelation> Relations, ImmutableArray<DiplomaticAgreement> Agreements,
    ImmutableArray<TradeSanction> Sanctions, DiplomaticDispatch? LastDispatch = null);

public sealed record DiplomaticPreview(string? BlockedReason, string? RefusalReason);

internal sealed record DiplomacyTurn(
    DiplomacySnapshot Next, ImmutableArray<DiplomaticAgreement> InForce, ImmutableArray<TradeSanction> Sanctions,
    double Spending, double DemandGrowth, DiplomacyRules Rules)
{
    public bool HasPact(CountryId partner) => InForce.Any(item => item.Kind == AgreementKind.NonAggression && item.Partner == partner);
    public bool HasTradeAgreement(CountryId partner) => InForce.Any(item => item.Kind == AgreementKind.Trade && item.Partner == partner);
    public bool InPortsForum => InForce.Any(item => item.Kind == AgreementKind.PortsForum);
    public double TradeAvailability(CountryId partner) =>
        Sanctions.Any(item => item.Partner == partner) ? Rules.SanctionsAvailability : 1;
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record DiplomacyRules(
    int Version, ImmutableArray<BilateralRelation> Partners, ImmutableArray<DiplomaticActionDefinition> Actions,
    ImmutableArray<AgreementDefinition> Agreements, int SanctionsMonths, double SanctionsAvailability,
    double AgreementExportMultiplier, double AgreementTariffMultiplier, double ForumFreightMultiplier)
{
    public static DiplomacyRules V1 { get; } = Load();

    private static DiplomacyRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.HarborRecovery.Diplomacy.V1.json", ScenarioJsonContext.Default.DiplomacyRules);
        var scenario = Scenario.HarborRecovery;
        if (rules.Version != 1 || rules.Partners.IsDefaultOrEmpty || rules.Actions.IsDefault || rules.Agreements.IsDefault ||
            !rules.Partners.Select(item => item.Partner.Value).Order().SequenceEqual(scenario.Trade.Partners.Select(item => item.CountryId).Order()) ||
            !rules.Partners.Any(item => item.Partner.Value == scenario.Conflict.RivalId) ||
            rules.Partners.Any(item => item.Relation is < -100 or > 100 || item.Trust is < 0 or > 100) ||
            !rules.Actions.Select(item => item.Id).Order().SequenceEqual(Enum.GetValues<DiplomaticAction>()) ||
            !rules.Agreements.Select(item => item.Id).Order().SequenceEqual(Enum.GetValues<AgreementKind>().Skip(1)) ||
            rules.Actions.Any(item => string.IsNullOrWhiteSpace(item.Name) || string.IsNullOrWhiteSpace(item.Description) ||
                item.Cost is < 0 or > 5 || Math.Abs(item.Relation) > 100 || Math.Abs(item.Trust) > 100 || Math.Abs(item.DemandGrowth) > 0.05) ||
            rules.Agreements.Any(item => string.IsNullOrWhiteSpace(item.Name) || string.IsNullOrWhiteSpace(item.Description) ||
                item.MinimumRelation is < -100 or > 100 || item.MinimumTrust is < 0 or > 100 ||
                (item.Id == AgreementKind.PortsForum ? item.DurationMonths != 0 : item.DurationMonths is < 1 or > 12) ||
                item.MonthlyCost is < 0 or > 5 || Math.Abs(item.DemandGrowth) > 0.05 || item.MonthlyTrust is < 0 or > 10) ||
            rules.SanctionsMonths is < 1 or > 12 || rules.SanctionsAvailability is <= 0 or >= 1 ||
            rules.AgreementExportMultiplier is <= 1 or > 2 || rules.AgreementTariffMultiplier is <= 0 or >= 1 ||
            rules.ForumFreightMultiplier is <= 0 or >= 1)
            throw new InvalidDataException("The Harbor Recovery diplomacy data is invalid.");
        return rules;
    }

    public DiplomacySnapshot Open() => new(Partners, [], []);

    // Future bookings check permanent restrictions. Relations, agreements, and sanctions are evaluated on the due date.
    public string? BookingBlockedReason(DateOnly month, int monthsRemaining, DiplomaticOrder order) =>
        Preview(Open(), month, monthsRemaining, order).BlockedReason;

    public DiplomaticPreview Preview(DiplomacySnapshot state, DateOnly month, int monthsRemaining, DiplomaticOrder order)
    {
        var partner = state.Relations.FirstOrDefault(item => item.Partner == order.Target);
        if (partner is null || !Enum.IsDefined(order.Action) || !Enum.IsDefined(order.Agreement) ||
            order.Action != DiplomaticAction.Summit && order.Agreement != AgreementKind.None)
            return new("Choose an available action and partner.", null);

        bool underSanctions = state.Sanctions.Any(item => item.Partner == order.Target && item.Expires > month);
        bool protectedByAgreement = state.Agreements.Any(item =>
            (item.Partner == order.Target || item.Kind == AgreementKind.PortsForum) && IsUnexpired(item, month));
        if (order.Action == DiplomaticAction.Sanctions && (underSanctions || protectedByAgreement))
            return new(underSanctions ? "Sanctions are already in force." : "An agreement bars sanctions on this partner.", null);
        if (order.Agreement == AgreementKind.None)
            return new(null, null);
        if (monthsRemaining < 2)
            return new("The campaign ends before a new agreement can take effect.", null);
        if (order.Agreement == AgreementKind.NonAggression && order.Target.Value != Scenario.HarborRecovery.Conflict.RivalId)
            return new("The pact is available with Eastmark.", null);

        bool forum = order.Agreement == AgreementKind.PortsForum;
        CountryId? agreementPartner = forum ? null : order.Target;
        if (state.Agreements.Any(item => item.Kind == order.Agreement && item.Partner == agreementPartner && IsUnexpired(item, month)))
            return new("This agreement is already signed.", null);
        if (underSanctions || forum && state.Sanctions.Any(item => item.Expires > month))
            return new(null, "The proposal would be refused while sanctions are in force.");

        var terms = Agreements.Single(item => item.Id == order.Agreement);
        IEnumerable<BilateralRelation> participants = forum ? state.Relations : [partner];
        return participants.All(item => item.Relation >= terms.MinimumRelation && item.Trust >= terms.MinimumTrust)
            ? new(null, null)
            : new(null, FormattableString.Invariant($"The proposal needs relation {terms.MinimumRelation} and trust {terms.MinimumTrust}") +
                (forum ? " with both members." : " with this partner."));
    }

    public DiplomacyTurn Resolve(DiplomacySnapshot state, DateOnly month, int monthsRemaining, DiplomaticOrder? order)
    {
        DateOnly nextMonth = month.AddMonths(1);
        var relations = state.Relations.ToBuilder();
        var agreements = state.Agreements.Where(item => IsUnexpired(item, month)).ToList();
        var active = agreements.Where(item => item.Starts <= month).ToImmutableArray();
        var sanctions = state.Sanctions.Where(item => item.Expires > month).ToList();
        var dispatch = state.LastDispatch;
        double cost = 0;
        double demand = 0;

        if (order is { } selected)
        {
            var preview = Preview(state, month, monthsRemaining, selected);
            if (preview.BlockedReason is { } blocked)
                throw new ArgumentException(blocked, nameof(order));

            var action = Actions.Single(item => item.Id == selected.Action);
            cost += action.Cost;
            string result;
            if (preview.RefusalReason is { } refused)
            {
                result = $"Proposal declined. {refused}";
            }
            else
            {
                int index = state.Relations.IndexOf(state.Relations.Single(item => item.Partner == selected.Target));
                relations[index] = Adjust(relations[index], action.Relation, action.Trust);
                demand += action.DemandGrowth;
                result = FormattableString.Invariant($"{action.Name} concluded. Relation {action.Relation:+0;-0;0}, trust {action.Trust:+0;-0;0}.");
                if (selected.Action == DiplomaticAction.Sanctions)
                {
                    var end = month.AddMonths(SanctionsMonths);
                    sanctions.Add(new TradeSanction(selected.Target, end));
                    result += FormattableString.Invariant($" Trade restrictions run through {end.AddMonths(-1):MMMM yyyy}.");
                }
                if (selected.Agreement != AgreementKind.None)
                {
                    var terms = Agreements.Single(item => item.Id == selected.Agreement);
                    bool forum = terms.Id == AgreementKind.PortsForum;
                    agreements.Add(new(terms.Id, forum ? null : selected.Target, nextMonth,
                        forum ? null : nextMonth.AddMonths(terms.DurationMonths)));
                    result = FormattableString.Invariant($"{terms.Name} ratified. Takes effect in {nextMonth:MMMM yyyy}.");
                }
            }
            dispatch = new(month, selected, result);
        }

        foreach (var agreement in active)
        {
            var terms = Agreements.Single(item => item.Id == agreement.Kind);
            cost += terms.MonthlyCost;
            demand += terms.DemandGrowth;
            for (int index = 0; index < relations.Count; index++)
            {
                if (agreement.Partner is null || agreement.Partner == relations[index].Partner)
                    relations[index] = Adjust(relations[index], 0, terms.MonthlyTrust);
            }
        }

        var next = new DiplomacySnapshot(relations.ToImmutable(),
            agreements.Where(item => IsUnexpired(item, nextMonth)).ToImmutableArray(),
            sanctions.Where(item => item.Expires > nextMonth).ToImmutableArray(), dispatch);
        return new(next, active, sanctions.ToImmutableArray(), Math.Round(cost, 6), Math.Round(demand, 6), this);
    }

    private static bool IsUnexpired(DiplomaticAgreement item, DateOnly month) => item.Expires is null || item.Expires > month;

    private static BilateralRelation Adjust(BilateralRelation state, int relation, int trust) =>
        state with { Relation = Math.Clamp(state.Relation + relation, -100, 100), Trust = Math.Clamp(state.Trust + trust, 0, 100) };
}

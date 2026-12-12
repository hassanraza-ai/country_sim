using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum EventTrigger
{
    ExportsRecorded,
    DomesticShortage,
    CeasefireReached,
    ScheduledBriefing,
    FollowUp,
    DebtAbove,
    UnemploymentAbove,
    BudgetDeficit,
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record EventEffect(int DelayMonths, double Spending, double DemandGrowth, string Headline, int FollowUpEventId = 0);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record EventOption(int Id, string Label, ImmutableArray<EventEffect> Effects);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record EventDefinition(
    int Id, string Title, string Briefing, EventTrigger Trigger, int EarliestTurn,
    double Threshold, int CooldownMonths, ImmutableArray<EventOption> Options);

public readonly record struct EventResponse(int InstanceId, int OptionId);
public sealed record QueuedEvent(int InstanceId, int DefinitionId, DateOnly RaisedIn);
public sealed record EventCooldown(int DefinitionId, DateOnly AvailableFrom);
public sealed record ScheduledEventEffect(int DefinitionId, int OptionId, int EffectIndex, DateOnly Due);
public sealed record NewspaperEntry(string Headline, string Detail,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] NewsKind Kind = NewsKind.Legacy,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? CharacterId = null);
public sealed record NewspaperEdition(DateOnly Month, ImmutableArray<NewspaperEntry> Entries);

public sealed record CampaignEventsSnapshot(
    int NextInstanceId,
    ImmutableArray<QueuedEvent> Inbox,
    ImmutableArray<EventCooldown> Cooldowns,
    ImmutableArray<ScheduledEventEffect> ScheduledEffects,
    ImmutableArray<NewspaperEdition> Newspaper,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DateOnly? LastCrisisMonth = null);

internal sealed class CampaignEvents
{
    public ImmutableArray<EventDefinition> Definitions { get; }
    private readonly HarborBriefings? briefings;

    public CampaignEvents(EventDefinition[] events, int duration, HarborBriefings? briefings = null)
    {
        this.briefings = briefings;
        if (events is null || events.Any(item => item is null || item.Id <= 0 || !Enum.IsDefined(item.Trigger) ||
                string.IsNullOrWhiteSpace(item.Title) || string.IsNullOrWhiteSpace(item.Briefing) ||
                item.EarliestTurn < 1 || item.EarliestTurn >= duration || item.Threshold < 0 ||
                item.CooldownMonths < 1 || item.Options.IsDefaultOrEmpty || item.Options.Length < 2 ||
                item.Options.Any(option => option is null || option.Id <= 0 || string.IsNullOrWhiteSpace(option.Label) ||
                    option.Effects.IsDefaultOrEmpty || option.Effects.Any(effect => effect is null ||
                        effect.DelayMonths < 0 || effect.DelayMonths >= duration - item.EarliestTurn ||
                        effect.Spending is < 0 or > 5 || Math.Abs(effect.DemandGrowth) > 0.05 ||
                        string.IsNullOrWhiteSpace(effect.Headline))) ||
                item.Options.Select(option => option.Id).Distinct().Count() != item.Options.Length ||
                item.Options.Select(option => option.Label).Distinct(StringComparer.OrdinalIgnoreCase).Count() != item.Options.Length) ||
            events.Select(item => item.Id).Distinct().Count() != events.Length ||
            events.Select(item => item.Title).Distinct(StringComparer.OrdinalIgnoreCase).Count() != events.Length)
            throw new InvalidDataException("The scenario contains invalid event definitions.");

        Definitions = events.OrderBy(item => item.Id).ToImmutableArray();
        // Follow-ups use increasing IDs, so incoming chains have already been evaluated.
        var earliest = new Dictionary<int, int>();
        foreach (var definition in Definitions)
        {
            int openingTurn = definition.EarliestTurn;
            if (definition.Trigger == EventTrigger.FollowUp && !earliest.TryGetValue(definition.Id, out openingTurn))
                throw new InvalidDataException($"The scenario contains unreachable follow-up event {definition.Id}.");

            foreach (var effect in definition.Options.SelectMany(option => option.Effects).Where(item => item.FollowUpEventId != 0))
            {
                var target = Get(effect.FollowUpEventId);
                int availableTurn = openingTurn + 1 + effect.DelayMonths;
                if (target.Trigger != EventTrigger.FollowUp || target.Id <= definition.Id || effect.DelayMonths == 0 ||
                    target.EarliestTurn > availableTurn || availableTurn >= duration)
                    throw new InvalidDataException($"Invalid follow-up from event {definition.Id} to {target.Id} on turn {availableTurn}.");

                earliest[target.Id] = Math.Min(availableTurn, earliest.GetValueOrDefault(target.Id, duration));
            }
        }
    }

    public EventDefinition Get(int id) => Definitions.FirstOrDefault(item => item.Id == id)
        ?? throw new InvalidDataException($"Unknown event definition {id}.");

    public static CampaignEventsSnapshot Open() => new(1, [], [], [], []);

    public void ValidateResponse(CampaignEventsSnapshot? state, EventResponse? response)
    {
        if (response is null)
            return;

        var queued = state?.Inbox.FirstOrDefault(item => item.InstanceId == response.Value.InstanceId);
        if (queued is null || !Get(queued.DefinitionId).Options.Any(option => option.Id == response.Value.OptionId))
            throw new ArgumentException("The selected event choice is no longer available.", nameof(response));
    }

    public EventTurn Begin(CampaignEventsSnapshot state, CalendarSnapshot calendar, EventResponse? response)
    {
        ValidateResponse(state, response);
        var month = calendar.Month;
        var closing = calendar.MonthAfterCampaign;
        var turn = new EventTurn(state);
        foreach (var scheduled in state.ScheduledEffects)
        {
            if (scheduled.Due > month)
                continue;

            turn.Scheduled.Remove(scheduled);
            var effect = Get(scheduled.DefinitionId).Options.Single(option => option.Id == scheduled.OptionId).Effects[scheduled.EffectIndex];
            turn.Apply(effect, NewsKindFor(NewsKind.DelayedEffect), briefings?.Crisis(scheduled.DefinitionId)?.CharacterId);
        }

        if (response is { } selected)
        {
            var queued = turn.Inbox.Single(item => item.InstanceId == selected.InstanceId);
            turn.Inbox.Remove(queued);
            var definition = Get(queued.DefinitionId);
            var option = definition.Options.Single(item => item.Id == selected.OptionId);
            turn.SelectedChoice = (definition.Id, option.Id);
            turn.Cooldowns.RemoveAll(cooldown => cooldown.DefinitionId == definition.Id);
            turn.Cooldowns.Add(new EventCooldown(definition.Id, month.AddMonths(definition.CooldownMonths)));
            string? speaker = briefings?.Crisis(definition.Id)?.CharacterId;
            turn.Entries.Add(new NewspaperEntry(definition.Title, option.Label, NewsKindFor(NewsKind.Response), speaker));
            for (int index = 0; index < option.Effects.Length; index++)
            {
                var effect = option.Effects[index];
                if (effect.DelayMonths == 0)
                    turn.Apply(effect, NewsKindFor(NewsKind.Effect), speaker);
                else if (month.AddMonths(effect.DelayMonths) < closing)
                    turn.Scheduled.Add(new ScheduledEventEffect(definition.Id, option.Id, index, month.AddMonths(effect.DelayMonths)));
            }
        }
        return turn;
    }

    public CampaignEventsSnapshot Finish(EventTurn turn, DateOnly month, WorldSnapshot outcome,
        bool includeEnvironmentNews = false, bool includeReserveNews = false)
    {
        var systems = outcome.PlayerCountry.Systems!;
        if (!outcome.Calendar.IsComplete)
        {
            foreach (var definition in Definitions)
            {
                if (briefings?.Crisis(definition.Id) is not null || outcome.Calendar.MonthsResolved < definition.EarliestTurn ||
                    turn.Inbox.Any(item => item.DefinitionId == definition.Id) ||
                    turn.Cooldowns.Any(item => item.DefinitionId == definition.Id && item.AvailableFrom > month) ||
                    !Matches(definition, systems, turn))
                    continue;

                turn.Inbox.Add(new QueuedEvent(turn.NextInstanceId++, definition.Id, month));
                turn.Entries.Add(new NewspaperEntry(definition.Title, definition.Briefing, NewsKindFor(NewsKind.Briefing)));
            }

            if (briefings?.SelectCrisis(outcome, turn, month) is { } crisis)
            {
                turn.Inbox.Add(new QueuedEvent(turn.NextInstanceId++, crisis.Event.Id, month));
                turn.Entries.Add(new NewspaperEntry(crisis.Event.Title, crisis.Event.Briefing, NewsKind.Crisis, crisis.CharacterId));
                turn.LastCrisisMonth = month;
            }
        }

        if (briefings is not null)
        {
            var ledger = systems.LastReport!;
            string balance = FormattableString.Invariant(
                $"Revenue {ledger.Revenue:F2} · Spending {ledger.Spending:F2} · Balance {ledger.BudgetBalance:+0.00;-0.00;0.00}");
            turn.Entries.Add(new("Treasury publishes the monthly accounts", balance, NewsKind.Economy, "nera-sol"));
            if (includeEnvironmentNews && systems.Economy is { Water: { Anomaly: { } anomaly } water } economy &&
                systems.Trade is { } trade)
            {
                var food = FoodSupply.Account(economy, trade);
                string headline = anomaly.Multiplier > 1 ? "Rainfall recovery lifts reservoir recharge" :
                    water.ConstrainsOutput ? "Dry spell limits farm output" : "Dry spell slows reservoir recharge";
                string sources = includeReserveNews && food.ReserveSupply > 0 ? "Farms, reserves, and imports" : "Farms and imports";
                string detail = FormattableString.Invariant(
                    $"Reservoir recharge {water.Recharge:F2} units against {anomaly.SeasonalRecharge:F2} in a typical month. {sources} covered {food.Coverage:P1} of food demand.");
                turn.Entries.Add(new(headline, detail, NewsKind.Economy));
            }
            if (includeReserveNews && systems.Economy is { } settledEconomy)
            {
                if (settledEconomy.Power?.Storage is { Discharged: > 0 } battery)
                    turn.Entries.Add(new("Grid batteries cover part of the power shortfall", FormattableString.Invariant(
                        $"Stored wind supplied {battery.Discharged:F2} units of electricity. The batteries hold {battery.Closing:F2} units."), NewsKind.Economy));
                if (settledEconomy.Sectors.First(sector => sector.Id == "AGR").Grain is { Released: > 0 } grain)
                    turn.Entries.Add(new("Grain reserves release supplies", FormattableString.Invariant(
                        $"The reserve supplied {grain.Released:F2} units before imports cleared. It holds {grain.Closing:F2} units."), NewsKind.Economy));
            }
            if (outcome.Diplomacy?.LastDispatch is { } dispatch && dispatch.Month == month)
                turn.Entries.Add(new($"Dispatch from {outcome.GetCountry(dispatch.Order.Target).Name}", dispatch.Result, NewsKind.Diplomacy, "samira-renn"));
            if (systems.Politics?.Election is { } election)
            {
                string seats = string.Join(" · ", election.Parties.Select(party => FormattableString.Invariant($"{party.Name} {party.Seats}")));
                turn.Entries.Add(new("Legislative election results certified", seats, NewsKind.Election, "lale-arven"));
            }
        }

        var editions = turn.Entries.Count == 0 ? turn.Previous.Newspaper :
            turn.Previous.Newspaper.Add(new NewspaperEdition(month, turn.Entries.ToImmutableArray()));
        return new CampaignEventsSnapshot(turn.NextInstanceId, turn.Inbox.ToImmutableArray(),
            turn.Cooldowns.ToImmutableArray(), turn.Scheduled.ToImmutableArray(), editions, turn.LastCrisisMonth);
    }

    public CampaignEventsSnapshot RecordHandover(CampaignEventsSnapshot state, GovernmentTransition outcome)
    {
        if (briefings is null)
            return state;

        var last = state.Newspaper[^1];
        string government = outcome.Partner is { } partner ? $"{outcome.LeadParty} and {partner}" : outcome.LeadParty;
        string status = outcome.Outcome == GovernmentOutcome.Caretaker ? "Caretaker government" : "Takes office";
        string detail = FormattableString.Invariant($"{government} · {outcome.Seats} seats.") +
            (outcome.Commitment is { } commitment ? $" {commitment}" : "");
        return state with { Newspaper = state.Newspaper.SetItem(state.Newspaper.Length - 1,
            last with { Entries = last.Entries.Add(new(status, detail, NewsKind.Handover, "lale-arven")) }) };
    }

    private NewsKind NewsKindFor(NewsKind kind) => briefings is null ? NewsKind.Legacy : kind;

    private static bool Matches(EventDefinition definition, CountrySystems systems, EventTurn turn) => definition.Trigger switch
    {
        EventTrigger.ExportsRecorded => systems.Trade?.Exports > definition.Threshold,
        EventTrigger.DomesticShortage => systems.Trade?.UnmetDomesticDemand > definition.Threshold,
        EventTrigger.CeasefireReached => systems.Conflict is { Phase: ConflictPhase.Settled },
        EventTrigger.ScheduledBriefing => true,
        EventTrigger.FollowUp => turn.FollowUps.Contains(definition.Id),
        EventTrigger.DebtAbove => systems.PublicDebt > definition.Threshold,
        EventTrigger.UnemploymentAbove => systems.Economy?.UnemploymentRate > definition.Threshold,
        EventTrigger.BudgetDeficit => systems.LastReport?.BudgetBalance < -definition.Threshold,
        _ => false,
    };

    public void ValidateState(CampaignEventsSnapshot state, CalendarSnapshot calendar)
    {
        if (state.Inbox.IsDefault || state.Cooldowns.IsDefault || state.ScheduledEffects.IsDefault ||
            state.Newspaper.IsDefault || state.NextInstanceId < 1 ||
            state.LastCrisisMonth is { } last && (briefings is null || last >= calendar.Month) ||
            state.Inbox.Any(item => item is null || item.InstanceId <= 0 || item.InstanceId >= state.NextInstanceId ||
                item.RaisedIn >= calendar.Month || !Definitions.Any(definition => definition.Id == item.DefinitionId)) ||
            state.Inbox.Select(item => item.InstanceId).Distinct().Count() != state.Inbox.Length ||
            state.Inbox.Select(item => item.DefinitionId).Distinct().Count() != state.Inbox.Length ||
            state.Cooldowns.Any(item => item is null || !Definitions.Any(definition => definition.Id == item.DefinitionId)) ||
            state.Cooldowns.Select(item => item.DefinitionId).Distinct().Count() != state.Cooldowns.Length ||
            state.ScheduledEffects.Any(item => item is null || item.Due < calendar.Month || item.EffectIndex < 0 ||
                !Get(item.DefinitionId).Options.Any(option => option.Id == item.OptionId &&
                    item.EffectIndex < option.Effects.Length && option.Effects[item.EffectIndex].DelayMonths > 0)) ||
            state.Newspaper.Any(edition => edition is null || edition.Month >= calendar.Month || edition.Entries.IsDefaultOrEmpty ||
                edition.Entries.Any(entry => entry is null || string.IsNullOrWhiteSpace(entry.Headline) ||
                    !Enum.IsDefined(entry.Kind) || (briefings is null && entry.Kind != NewsKind.Legacy) ||
                    entry.CharacterId is { } id && (briefings is null || !briefings.Characters.Any(item => item.Id == id)))) ||
            briefings is not null && state.Newspaper.Length != calendar.MonthsResolved)
            throw new InvalidDataException("The save contains invalid event state.");
    }
}

internal sealed class EventTurn(CampaignEventsSnapshot previous)
{
    public CampaignEventsSnapshot Previous { get; } = previous;
    public int NextInstanceId { get; set; } = previous.NextInstanceId;
    public (int EventId, int OptionId)? SelectedChoice { get; set; }
    public List<QueuedEvent> Inbox { get; } = previous.Inbox.ToList();
    public List<EventCooldown> Cooldowns { get; } = previous.Cooldowns.ToList();
    public List<ScheduledEventEffect> Scheduled { get; } = previous.ScheduledEffects.ToList();
    public List<NewspaperEntry> Entries { get; } = [];
    public HashSet<int> FollowUps { get; } = [];
    public DateOnly? LastCrisisMonth { get; set; } = previous.LastCrisisMonth;
    public double Spending { get; private set; }
    public double DemandGrowth { get; private set; }

    public void Apply(EventEffect effect, NewsKind kind, string? speaker)
    {
        Spending += effect.Spending;
        DemandGrowth += effect.DemandGrowth;
        if (effect.FollowUpEventId != 0)
            FollowUps.Add(effect.FollowUpEventId);
        string detail = FormattableString.Invariant(
            $"{effect.Spending:F2} spending · {effect.DemandGrowth * 100:+0.00;-0.00;0.00} pp demand");
        Entries.Add(new NewspaperEntry(effect.Headline, detail, kind, speaker));
    }
}

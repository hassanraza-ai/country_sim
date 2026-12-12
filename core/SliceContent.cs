using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum PolicyCategory
{
    Production,
    Employment,
    Trade,
    Households,
    PublicServices,
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record PolicyDefinition(
    [property: JsonRequired] int Id,
    [property: JsonRequired] string Title,
    [property: JsonRequired] PolicyCategory Category,
    [property: JsonRequired] string Description,
    [property: JsonRequired] string SectorId,
    [property: JsonRequired] double Spending,
    [property: JsonRequired] double DemandGrowth,
    [property: JsonRequired] double CapacityChange,
    [property: JsonRequired] double ImportSupplyChange);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record PolicyContent(int Version, int BalanceVersion, PolicyDefinition[] Policies, EventDefinition[] Events);

internal sealed class SliceContent
{
    public const int Version = 1;
    public static SliceContent V1 { get; } = new(ScenarioData.Load("Sovereign.HarborRecovery.Content.V1.json",
        ScenarioJsonContext.Default.PolicyContent));

    public ImmutableArray<PolicyDefinition> Policies { get; }
    public CampaignEvents Events { get; }

    private SliceContent(PolicyContent content)
    {
        var scenario = Scenario.HarborRecovery;
        if (content.Version != Version || content.BalanceVersion != BalanceRules.V1.Version ||
            content.Policies is not { Length: 40 } || content.Events is not { Length: 30 })
            throw new InvalidDataException("Harbor Recovery content has an unsupported version or catalog size.");

        if (content.Policies.Any(policy => PolicyValidationError(policy, scenario) is not null) ||
            content.Policies.Select(policy => policy.Id).Distinct().Count() != content.Policies.Length ||
            content.Policies.Select(policy => policy.Title).Distinct(StringComparer.OrdinalIgnoreCase).Count() != content.Policies.Length)
            throw new InvalidDataException("Harbor Recovery contains invalid policy definitions.");

        Policies = content.Policies.OrderBy(policy => policy.Id).ToImmutableArray();
        Events = new CampaignEvents(content.Events, scenario.DurationMonths);
    }

    public static string? PolicyValidationError(PolicyDefinition? policy, Scenario scenario, bool requiresSectorEffect = true)
    {
        if (policy is null || policy.Id <= 0 ||
            string.IsNullOrWhiteSpace(policy.Title) || string.IsNullOrWhiteSpace(policy.Description) ||
            !Enum.IsDefined(policy.Category))
            return "A program needs a positive ID, title, description, and valid category.";
        if (!scenario.Economy.Sectors.Any(sector => sector.Id == policy.SectorId))
            return $"Unknown sector '{policy.SectorId}'.";
        if (!double.IsFinite(policy.Spending) || policy.Spending is < 0 or > 5 ||
            !ValidChange(policy.DemandGrowth, 0.05) || !ValidChange(policy.CapacityChange, 0.25) ||
            !ValidChange(policy.ImportSupplyChange, 0.5))
            return "Spending or effect is outside the supported range.";
        if (policy.ImportSupplyChange != 0 && !scenario.Trade.Partners.SelectMany(partner => partner.Routes)
            .Any(route => route.SectorId == policy.SectorId && route.ImportSupply > 0))
            return $"Sector '{policy.SectorId}' has no import route.";
        return requiresSectorEffect && policy.DemandGrowth == 0 && policy.CapacityChange == 0 && policy.ImportSupplyChange == 0
            ? "A program needs at least one sector effect." : null;
    }

    private static bool ValidChange(double value, double limit) => double.IsFinite(value) && Math.Abs(value) <= limit;
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record AiPolicyBalance(double Growth, double BalanceRate, double PricePressure);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record AiBalance(double MonthlyShock, double InflationTarget, double DebtRatioTarget,
    double MinimumInflation, double MaximumInflation, double ShockPriceShare,
    AiPolicyBalance LowerInflation, AiPolicyBalance ReduceDeficit, AiPolicyBalance Invest);
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record ConflictBalance(int CeasefireDays, int PressureInterval, int NormalPressure,
    int IntervalPressure, int ShortageOffset, int ShortageMoraleLoss, int MoraleInterval,
    int IntervalMoraleLoss, int SuppliedResolveLoss);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record BalanceRules(int Version, double IncomeTaxStep, double TradeDistanceKilometers,
    AiBalance Ai, ConflictBalance Conflict)
{
    // Save rules 1–9 use this immutable balance revision.
    public static BalanceRules V1 { get; } = Load();

    private static BalanceRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.HarborRecovery.Balance.V1.json", ScenarioJsonContext.Default.BalanceRules);
        if (rules.Version != 1 || rules.IncomeTaxStep is <= 0 or > 0.1 || rules.TradeDistanceKilometers <= 0 ||
            rules.Ai is null || rules.Ai.MonthlyShock <= 0 || rules.Ai.DebtRatioTarget <= 0 ||
            rules.Ai.MinimumInflation >= rules.Ai.InflationTarget || rules.Ai.InflationTarget >= rules.Ai.MaximumInflation ||
            rules.Ai.ShockPriceShare is < 0 or > 1 ||
            new[] { rules.Ai.Invest, rules.Ai.ReduceDeficit, rules.Ai.LowerInflation }.Any(policy => policy is null ||
                Math.Abs(policy.Growth) > 0.1 || Math.Abs(policy.BalanceRate) > 0.1 || Math.Abs(policy.PricePressure) > 0.1) ||
            rules.Conflict is not { CeasefireDays: > 0, PressureInterval: > 0, NormalPressure: > 0, IntervalPressure: > 0,
                ShortageOffset: >= 0, ShortageMoraleLoss: > 0, MoraleInterval: > 0, IntervalMoraleLoss: > 0, SuppliedResolveLoss: > 0 })
            throw new InvalidDataException("Harbor Recovery balance revision 1 is invalid.");

        return rules;
    }
}

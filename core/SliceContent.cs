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
    int Id, string Title, PolicyCategory Category, string Description, string SectorId,
    double Spending, double DemandGrowth, double CapacityChange, double ImportSupplyChange);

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

        var sectors = scenario.Economy.Sectors.Select(sector => sector.Id).ToHashSet();
        var importSectors = scenario.Trade.Partners.SelectMany(partner => partner.Routes)
            .Where(route => route.ImportSupply > 0).Select(route => route.SectorId).ToHashSet();
        if (content.Policies.Any(policy => policy is null || policy.Id <= 0 ||
                string.IsNullOrWhiteSpace(policy.Title) || string.IsNullOrWhiteSpace(policy.Description) ||
                !Enum.IsDefined(policy.Category) || !sectors.Contains(policy.SectorId) ||
                policy.Spending is < 0 or > 5 || Math.Abs(policy.DemandGrowth) > 0.05 ||
                Math.Abs(policy.CapacityChange) > 0.25 || Math.Abs(policy.ImportSupplyChange) > 0.5 ||
                (policy.ImportSupplyChange != 0 && !importSectors.Contains(policy.SectorId)) ||
                (policy.DemandGrowth == 0 && policy.CapacityChange == 0 && policy.ImportSupplyChange == 0)) ||
            content.Policies.Select(policy => policy.Id).Distinct().Count() != content.Policies.Length ||
            content.Policies.Select(policy => policy.Title).Distinct(StringComparer.OrdinalIgnoreCase).Count() != content.Policies.Length)
            throw new InvalidDataException("Harbor Recovery contains invalid policy definitions.");

        Policies = content.Policies.OrderBy(policy => policy.Id).ToImmutableArray();
        Events = new CampaignEvents(content.Events, scenario.DurationMonths);
    }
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

using System.Text.Json.Serialization;

namespace Sovereign.Core;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record GreenTransitionRules(
    int Version, string Id, string Name, string Description, double UtilityCapacityChange,
    int FirstGridStressMonth, double ExtractionExportMultiplier, double MinimumUtilityCoverage,
    double NonExtractionGrowthTarget)
{
    public const string ScenarioId = "green-transition";
    public const string Utilities = "UTL";
    public const string Extraction = "EXT";
    public static GreenTransitionRules V1 { get; } = Load();

    public Scenario CreateScenario()
    {
        var harbor = Scenario.HarborRecovery;
        var trade = harbor.Trade with
        {
            Partners = harbor.Trade.Partners.Select(partner => partner with
            {
                Routes = partner.Routes.Select(route => route.SectorId == Extraction
                    ? route with { ExportOrders = route.ExportOrders * ExtractionExportMultiplier } : route).ToArray(),
            }).ToArray(),
        };
        var seasons = harbor.SeasonalAdjustments.Where(item => item.SectorId != Utilities || item.Month < FirstGridStressMonth)
            .Concat(Enumerable.Range(FirstGridStressMonth, 13 - FirstGridStressMonth).Select(month =>
                new SeasonalAdjustment(month, Utilities, UtilityCapacityChange, harbor.SeasonalAdjustments.FirstOrDefault(
                    item => item.Month == month && item.SectorId == Utilities)?.DemandChange ?? 0)))
            .OrderBy(item => item.Month).ThenBy(item => item.SectorId, StringComparer.Ordinal).ToArray();

        return harbor with { Id = Id, Name = Name, Trade = trade, SeasonalAdjustments = seasons };
    }

    private static GreenTransitionRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.GreenTransition.V1.json", ScenarioJsonContext.Default.GreenTransitionRules);
        if (rules.Version != 1 || rules.Id != ScenarioId || string.IsNullOrWhiteSpace(rules.Name) ||
            string.IsNullOrWhiteSpace(rules.Description) || !double.IsFinite(rules.UtilityCapacityChange) ||
            rules.UtilityCapacityChange is <= -1 or >= 0 || rules.FirstGridStressMonth is < 2 or > 6 ||
            !double.IsFinite(rules.ExtractionExportMultiplier) || rules.ExtractionExportMultiplier is <= 0 or >= 1 ||
            !double.IsFinite(rules.MinimumUtilityCoverage) || rules.MinimumUtilityCoverage is <= 0 or > 1 ||
            !double.IsFinite(rules.NonExtractionGrowthTarget) || rules.NonExtractionGrowthTarget <= 0)
            throw new InvalidDataException("The Green Transition scenario is invalid.");
        return rules;
    }
}

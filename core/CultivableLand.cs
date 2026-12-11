using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record CultivableLand(
    decimal OpeningArea, decimal ConvertedArea, decimal YieldPerArea, double OutputLimit, bool ConstrainsOutput)
{
    [JsonIgnore]
    public decimal AvailableArea => OpeningArea - ConvertedArea;
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record CultivableLandRules(
    int Version, decimal OpeningArea, decimal ProtectedArea, decimal BaseYield,
    decimal ConversionPerConstructionUnit, int[] HarvestPreservationPolicies)
{
    public static CultivableLandRules V1 { get; } = Load();

    public CultivableLand Allocate(EconomySnapshot previous, PolicyDefinition? program, double seasonalChange, double plannedOutput)
    {
        decimal opening = previous.Land?.AvailableArea ?? OpeningArea;
        double construction = previous.Land is null ? 0 : previous.Sectors.Single(sector => sector.Id == "CON").Output;
        decimal converted = Math.Min(opening - ProtectedArea, Math.Round((decimal)construction * ConversionPerConstructionUnit, 6));
        double preservation = program is not null && HarvestPreservationPolicies.Contains(program.Id) ? program.CapacityChange : 0;
        decimal yieldPerArea = Math.Round(BaseYield * (1 + (decimal)seasonalChange) * (1 + (decimal)preservation), 6);
        double limit = (double)decimal.Round((opening - converted) * yieldPerArea, 6, MidpointRounding.ToZero);
        return new(opening, converted, yieldPerArea, limit, limit < plannedOutput);
    }

    private static CultivableLandRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.CultivableLand.V1.json", ScenarioJsonContext.Default.CultivableLandRules);
        if (rules.Version != 1 || rules.ProtectedArea <= 0 || rules.OpeningArea <= rules.ProtectedArea ||
            rules.BaseYield <= 0 || rules.ConversionPerConstructionUnit <= 0 ||
            rules.HarvestPreservationPolicies is not { Length: > 0 } ||
            rules.HarvestPreservationPolicies.Distinct().Count() != rules.HarvestPreservationPolicies.Length ||
            rules.HarvestPreservationPolicies.Any(id => !SliceContent.V1.Policies.Any(policy =>
                policy.Id == id && policy.SectorId == "AGR" && policy.CapacityChange > 0)))
            throw new InvalidDataException("The cultivable land balance values are invalid.");
        return rules;
    }
}

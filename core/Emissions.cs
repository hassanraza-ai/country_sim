using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record EmissionsReport(double Power, double Manufacturing, double Agriculture)
{
    [JsonIgnore]
    public double Total => Math.Round(Power + Manufacturing + Agriculture, 6);
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record EmissionsRules(int Version, decimal PerFuelUnit, double PerManufacturingUnit, double PerAgricultureUnit)
{
    public static EmissionsRules V1 { get; } = Load();

    public EmissionsReport Account(EconomySnapshot economy) => new(
        (double)Math.Round(economy.Power!.FuelBurned * PerFuelUnit, 6),
        Math.Round(economy.Sectors.Single(sector => sector.Id == "MAN").Output * PerManufacturingUnit, 6),
        Math.Round(economy.Sectors.Single(sector => sector.Id == "AGR").Output * PerAgricultureUnit, 6));

    private static EmissionsRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.Emissions.V1.json", ScenarioJsonContext.Default.EmissionsRules);
        if (rules.Version != 1 || rules.PerFuelUnit <= 0 ||
            !double.IsFinite(rules.PerManufacturingUnit) || rules.PerManufacturingUnit <= 0 ||
            !double.IsFinite(rules.PerAgricultureUnit) || rules.PerAgricultureUnit <= 0)
            throw new InvalidDataException("The emissions balance values are invalid.");
        return rules;
    }
}

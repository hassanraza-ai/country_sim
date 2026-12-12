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

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record EmissionsStandardRules(int Version, decimal PowerEmissionsLimit, PolicyDefinition Program)
{
    public static EmissionsStandardRules V1 { get; } = Load();

    private static EmissionsStandardRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.EmissionsStandard.V1.json", ScenarioJsonContext.Default.EmissionsStandardRules);
        if (rules.Version != 1 || rules.PowerEmissionsLimit <= 0 ||
            rules.Program is not { SectorId: GreenTransitionRules.Utilities, Spending: > 0 } ||
            SliceContent.PolicyValidationError(rules.Program, Scenario.HarborRecovery, requiresSectorEffect: false) is not null ||
            SliceContent.V1.Policies.Append(SolarInvestmentRules.V1.Program).Any(policy =>
                policy.Id == rules.Program.Id || string.Equals(policy.Title, rules.Program.Title, StringComparison.OrdinalIgnoreCase)) ||
            rules.Program.DemandGrowth != 0 || rules.Program.CapacityChange != 0 || rules.Program.ImportSupplyChange != 0)
            throw new InvalidDataException("The thermal emissions standard balance values are invalid.");
        return rules;
    }
}

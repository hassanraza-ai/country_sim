using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record GridStorage(decimal Capacity, decimal Opening, decimal Charged, decimal Loss, decimal Discharged)
{
    [JsonIgnore]
    public decimal Closing => Opening + Charged - Loss - Discharged;
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record GridStorageRules(
    int Version, decimal Capacity, decimal ChargeLimit, decimal DischargeLimit, decimal ChargeEfficiency, PolicyDefinition Program)
{
    public static GridStorageRules V1 { get; } = Load();

    public decimal Charge(decimal opening, decimal wind) =>
        decimal.Round(Math.Min(Math.Min(ChargeLimit, wind), Math.Max(0, Capacity - opening) / ChargeEfficiency),
            6, MidpointRounding.ToZero);

    public decimal Discharge(decimal opening, decimal gap) =>
        decimal.Round(Math.Min(Math.Min(opening, DischargeLimit), Math.Max(0, gap)), 6, MidpointRounding.ToZero);

    private static GridStorageRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.GridStorage.V1.json", ScenarioJsonContext.Default.GridStorageRules);
        if (rules.Version != 1 || rules.Capacity <= 0 || rules.ChargeLimit <= 0 || rules.DischargeLimit <= 0 ||
            rules.DischargeLimit > rules.Capacity || rules.ChargeEfficiency is <= 0 or > 1 ||
            rules.Program is not { SectorId: GreenTransitionRules.Utilities, Spending: > 0 } ||
            SliceContent.PolicyValidationError(rules.Program, Scenario.HarborRecovery, requiresSectorEffect: false) is not null ||
            SliceContent.V1.Policies.Append(SolarInvestmentRules.V1.Program).Append(EmissionsStandardRules.V1.Program)
                .Any(policy => policy.Id == rules.Program.Id ||
                    string.Equals(policy.Title, rules.Program.Title, StringComparison.OrdinalIgnoreCase)) ||
            rules.Program.DemandGrowth != 0 || rules.Program.CapacityChange != 0 || rules.Program.ImportSupplyChange != 0)
            throw new InvalidDataException("The grid storage balance values are invalid.");
        return rules;
    }
}

using System.Text.Json.Serialization;

namespace Sovereign.Core;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record WaterEfficiencyRules(
    int Version, decimal FundedGain, decimal MonthlyWear, decimal MaximumGain,
    decimal IrrigationGain = 0, PolicyDefinition? IrrigationProgram = null)
{
    public static WaterEfficiencyRules V1 { get; } = Load(1);
    public static WaterEfficiencyRules V2 { get; } = Load(2);

    public decimal NextGain(decimal opening, bool funded, int programId = 0)
    {
        decimal additions = funded ? FundedGain : 0;
        if (IrrigationProgram?.Id == programId)
            additions += IrrigationGain;
        decimal gain = Math.Round(Math.Min(MaximumGain, opening * (1 - MonthlyWear) + additions), 6);
        // A zero balance is omitted from the save, so use the same decimal representation in memory.
        return gain == 0 ? 0 : gain;
    }

    private static WaterEfficiencyRules Load(int version)
    {
        var rules = ScenarioData.Load($"Sovereign.WaterEfficiency.V{version}.json", ScenarioJsonContext.Default.WaterEfficiencyRules);
        if (rules.Version != version || rules.MonthlyWear is <= 0 or >= 1 || rules.FundedGain <= 0 ||
            rules.MaximumGain < rules.FundedGain || rules.MaximumGain >= 1)
            throw new InvalidDataException("The water efficiency balance values are invalid.");

        if (version == 2 &&
            (rules.IrrigationGain <= 0 || rules.IrrigationGain > rules.MaximumGain ||
            rules.IrrigationProgram is not { SectorId: "AGR", Spending: > 0 } program ||
            SliceContent.PolicyValidationError(program, Scenario.HarborRecovery, requiresSectorEffect: false) is not null ||
            program.DemandGrowth != 0 || program.CapacityChange != 0 || program.ImportSupplyChange != 0))
            throw new InvalidDataException("The drip irrigation program is invalid.");
        return rules;
    }
}

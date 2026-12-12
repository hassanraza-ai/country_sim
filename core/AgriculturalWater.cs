using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record AgriculturalWater(
    decimal OpeningStock, decimal Recharge, decimal Spill, decimal Used, decimal WaterPerUnit, double OutputLimit, bool ConstrainsOutput,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] RechargeAnomaly? Anomaly = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] decimal ConservationNextMonth = 0)
{
    [JsonIgnore]
    public decimal ClosingStock => OpeningStock + Recharge - Spill - Used;
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record AgriculturalWaterRules(
    int Version, decimal OpeningStock, decimal StorageCapacity, decimal[] MonthlyRecharge, decimal WaterPerOutput,
    int ConservationPolicyId, decimal ConservationGain)
{
    public static AgriculturalWaterRules V1 { get; } = Load();

    public AgriculturalWater Allocate(AgriculturalWater? previous, int month, int policyId, double plannedOutput,
        decimal rechargeMultiplier, WaterEfficiencyRules? efficiency)
    {
        decimal opening = previous?.ClosingStock ?? OpeningStock;
        decimal seasonal = MonthlyRecharge[month - 1];
        decimal recharge = seasonal * rechargeMultiplier;
        var anomaly = rechargeMultiplier == 1 ? null : new RechargeAnomaly(seasonal, rechargeMultiplier);
        decimal spill = Math.Max(0, opening + recharge - StorageCapacity);
        decimal storedGain = previous?.ConservationNextMonth ?? 0;
        decimal currentGain = Gain(policyId);
        decimal waterPerUnit = WaterPerOutput * (1 - currentGain);
        if (storedGain > 0)
            waterPerUnit *= 1 - storedGain;
        decimal nextGain = efficiency?.NextGain(storedGain, funded: currentGain > 0, programId: policyId) ?? 0;
        decimal outputLimit = decimal.Round((opening + recharge - spill) / waterPerUnit, 6, MidpointRounding.ToZero);
        return new(opening, recharge, spill, 0, waterPerUnit, (double)outputLimit, (double)outputLimit < plannedOutput, anomaly, nextGain);
    }

    public decimal Gain(int policyId) => policyId == ConservationPolicyId ? ConservationGain : 0;

    private static AgriculturalWaterRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.AgriculturalWater.V1.json", ScenarioJsonContext.Default.AgriculturalWaterRules);
        if (rules.Version != 1 || rules.OpeningStock <= 0 || rules.StorageCapacity < rules.OpeningStock ||
            rules.MonthlyRecharge is not { Length: 12 } || rules.MonthlyRecharge.Any(value => value <= 0) ||
            rules.WaterPerOutput <= 0 || rules.ConservationGain is <= 0 or >= 1 ||
            !SliceContent.V1.Policies.Any(program => program.Id == rules.ConservationPolicyId))
            throw new InvalidDataException("The agricultural water balance values are invalid.");
        return rules;
    }
}

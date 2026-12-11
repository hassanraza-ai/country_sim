using System.Text.Json.Serialization;

namespace Sovereign.Core;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record WaterEfficiencyRules(int Version, decimal FundedGain, decimal MonthlyWear, decimal MaximumGain)
{
    public static WaterEfficiencyRules V1 { get; } = Load();

    public decimal NextGain(decimal opening, bool funded)
    {
        decimal gain = Math.Round(Math.Min(MaximumGain, opening * (1 - MonthlyWear) + (funded ? FundedGain : 0)), 6);
        // A zero balance is omitted from the save, so use the same decimal representation in memory.
        return gain == 0 ? 0 : gain;
    }

    private static WaterEfficiencyRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.WaterEfficiency.V1.json", ScenarioJsonContext.Default.WaterEfficiencyRules);
        if (rules.Version != 1 || rules.MonthlyWear is <= 0 or >= 1 || rules.FundedGain <= 0 ||
            rules.MaximumGain < rules.FundedGain || rules.MaximumGain >= 1)
            throw new InvalidDataException("The water efficiency balance values are invalid.");
        return rules;
    }
}

using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record RechargeAnomaly(decimal SeasonalRecharge, decimal Multiplier);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record DrySpellRules(int Version, int FirstMonth, decimal[] RechargeMultipliers)
{
    public static DrySpellRules V1 { get; } = Load();

    public decimal RechargeMultiplier(int month)
    {
        int index = month - FirstMonth;
        return index >= 0 && index < RechargeMultipliers.Length ? RechargeMultipliers[index] : 1;
    }

    private static DrySpellRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.DrySpell.V1.json", ScenarioJsonContext.Default.DrySpellRules);
        if (rules.Version != 1 || rules.FirstMonth is < 1 or > 12 ||
            rules.RechargeMultipliers is not { Length: >= 2 } ||
            rules.RechargeMultipliers.Length > 13 - rules.FirstMonth ||
            rules.RechargeMultipliers[0] is <= 0 or >= 1 || rules.RechargeMultipliers[^1] <= 1 ||
            rules.RechargeMultipliers.Any(multiplier => multiplier is <= 0 or > 2))
            throw new InvalidDataException("The dry spell balance values are invalid.");
        return rules;
    }
}

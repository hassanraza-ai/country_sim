using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record DebtInterestQuote(
    double OpeningDebtRatio, double PremiumThreshold, double AnnualBaseRate, double AnnualRiskPremium)
{
    [JsonIgnore]
    public double AnnualRate => AnnualBaseRate + AnnualRiskPremium;
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record DebtPricingRules(int Version, double PremiumThreshold, double PremiumSlope, double MaximumPremium)
{
    public static DebtPricingRules V1 { get; } = Load();

    public DebtInterestQuote Quote(double debt, double monthlyOutput, double baseRate)
    {
        double ratio = Math.Round(Math.Max(0, debt) / (monthlyOutput * 12), 6);
        double premium = Math.Round(Math.Clamp((ratio - PremiumThreshold) * PremiumSlope, 0, MaximumPremium), 6);
        return new(ratio, PremiumThreshold, baseRate, premium);
    }

    private static DebtPricingRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.DebtPricing.V1.json", ScenarioJsonContext.Default.DebtPricingRules);
        if (rules.Version != 1 || !double.IsFinite(rules.PremiumThreshold) || rules.PremiumThreshold <= 0 ||
            !double.IsFinite(rules.PremiumSlope) || rules.PremiumSlope <= 0 ||
            !double.IsFinite(rules.MaximumPremium) || rules.MaximumPremium is <= 0 or > 0.3)
            throw new InvalidDataException("The debt pricing balance values are invalid.");
        return rules;
    }
}

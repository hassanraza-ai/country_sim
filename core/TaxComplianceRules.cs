using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record IncomeTaxCollection(double Assessed, double Compliance, double Collected)
{
    [JsonIgnore]
    public double Uncollected => Math.Round(Assessed - Collected, 6);
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record TaxComplianceRules(
    int Version, double ApprovalThreshold, double LossPerApprovalPoint, double IncreasePenalty, double MinimumCompliance)
{
    public static TaxComplianceRules V1 { get; } = Load();

    public IncomeTaxCollection Collect(double assessed, double openingApproval, TaxPolicy policy)
    {
        double shortfall = Math.Max(0, ApprovalThreshold - openingApproval);
        double penalty = policy == TaxPolicy.Increase ? IncreasePenalty : 0;
        double compliance = Math.Round(Math.Max(MinimumCompliance, 1 - shortfall * LossPerApprovalPoint - penalty), 6);
        return new(assessed, compliance, Math.Round(assessed * compliance, 6));
    }

    private static TaxComplianceRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.TaxCompliance.V1.json", ScenarioJsonContext.Default.TaxComplianceRules);
        if (rules.Version != 1 || !double.IsFinite(rules.ApprovalThreshold) || rules.ApprovalThreshold is <= 0 or > 100 ||
            !double.IsFinite(rules.LossPerApprovalPoint) || rules.LossPerApprovalPoint is <= 0 or > 0.01 ||
            !double.IsFinite(rules.IncreasePenalty) || rules.IncreasePenalty is <= 0 or >= 1 ||
            !double.IsFinite(rules.MinimumCompliance) || rules.MinimumCompliance is <= 0 or >= 1)
            throw new InvalidDataException("The tax compliance balance values are invalid.");
        return rules;
    }
}

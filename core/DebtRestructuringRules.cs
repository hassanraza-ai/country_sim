using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record DebtFinancing(double BorrowingLimit, double DebtBeforeRestructuring, double WriteDown, double ApprovalLoss);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record DebtRestructuringRules(int Version, double LimitRatio, double TargetRatio, double ApprovalLoss)
{
    public static DebtRestructuringRules V1 { get; } = Load();

    public DebtFinancing Settle(double openingMonthlyOutput, double debtBeforeRestructuring)
    {
        double annualizedOutput = openingMonthlyOutput * 12;
        double limit = Math.Round(annualizedOutput * LimitRatio, 6);
        if (debtBeforeRestructuring <= limit)
            return new(limit, debtBeforeRestructuring, 0, 0);

        double target = Math.Round(annualizedOutput * TargetRatio, 6);
        return new(limit, debtBeforeRestructuring, Math.Round(debtBeforeRestructuring - target, 6), ApprovalLoss);
    }

    private static DebtRestructuringRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.DebtRestructuring.V1.json", ScenarioJsonContext.Default.DebtRestructuringRules);
        if (rules.Version != 1 || !double.IsFinite(rules.LimitRatio) || rules.LimitRatio is <= 0 or > 1 ||
            !double.IsFinite(rules.TargetRatio) || rules.TargetRatio <= 0 || rules.TargetRatio >= rules.LimitRatio ||
            rules.TargetRatio <= DebtPricingRules.V1.PremiumThreshold ||
            !double.IsFinite(rules.ApprovalLoss) || rules.ApprovalLoss is <= 0 or > 100)
            throw new InvalidDataException("The debt restructuring balance values are invalid.");
        return rules;
    }
}

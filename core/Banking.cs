using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record BankingReport(
    double Deposits, double Loans, double DepositChange, double LoanChange, double CreditRestricted, double DemandEffect)
{
    [JsonIgnore]
    public double LoanToDepositRatio => Loans / Deposits;
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record BankingRules(
    int Version, double OpeningDeposits, double OpeningLoans, double MonthlyGrowth,
    double DepositRateSensitivity, double LoanRateSensitivity, double MaximumLoanToDepositRatio, double CreditDemandSensitivity)
{
    public static BankingRules V1 { get; } = Load();

    public BankingReport Settle(BankingReport? previous, double rate, double neutralRate)
    {
        double deposits = previous?.Deposits ?? OpeningDeposits;
        double loans = previous?.Loans ?? OpeningLoans;
        double rateGap = rate - neutralRate;
        double closingDeposits = Math.Round(deposits * (1 + MonthlyGrowth + rateGap * DepositRateSensitivity), 6);
        double desiredLoans = Math.Round(loans * (1 + MonthlyGrowth - rateGap * LoanRateSensitivity), 6);
        double lendingLimit = Math.Floor(closingDeposits * MaximumLoanToDepositRatio * 1_000_000) / 1_000_000;
        double closingLoans = Math.Min(desiredLoans, lendingLimit);
        double restricted = Math.Round(desiredLoans - closingLoans, 6);
        double demandEffect = Math.Round(-restricted / loans * CreditDemandSensitivity, 6);
        return new(closingDeposits, closingLoans, Math.Round(closingDeposits - deposits, 6),
            Math.Round(closingLoans - loans, 6), restricted, demandEffect);
    }

    private static BankingRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.Banking.V1.json", ScenarioJsonContext.Default.BankingRules);
        if (rules.Version != 1 || !Within(rules.OpeningDeposits, 1_000) || !Within(rules.OpeningLoans, rules.OpeningDeposits) ||
            !Within(rules.MonthlyGrowth, 0.05) || !Within(rules.DepositRateSensitivity, 1) ||
            !Within(rules.LoanRateSensitivity, 1) || !Within(rules.MaximumLoanToDepositRatio, 1) ||
            rules.OpeningLoans / rules.OpeningDeposits >= rules.MaximumLoanToDepositRatio ||
            !Within(rules.CreditDemandSensitivity, 1))
            throw new InvalidDataException("The banking balance values are invalid.");
        return rules;
    }

    private static bool Within(double value, double max) => double.IsFinite(value) && value > 0 && value <= max;
}

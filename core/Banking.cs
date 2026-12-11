using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record BankingReport(
    double Deposits, double Loans, double DepositChange, double LoanChange, double CreditRestricted, double DemandEffect,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] BankCapitalReport? Capital = null)
{
    [JsonIgnore]
    public double LoanToDepositRatio => Loans / Deposits;
}

public sealed record BankCapitalReport(double Equity, double RetainedEarnings, double LoanLosses, double MinimumRatio,
    bool ConstrainsLending);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record BankCapitalRules(int Version, double OpeningEquity, double MinimumRatio,
    double RetainedEarningsRate, double UnemploymentThreshold, double UnemploymentLossSensitivity, double RateLossSensitivity)
{
    public static BankCapitalRules V1 { get; } = Load();

    public BankCapitalReport Settle(BankCapitalReport? previous, double loans, double unemployment, double rateGap)
    {
        double equity = previous?.Equity ?? OpeningEquity;
        double earnings = Math.Round(loans * RetainedEarningsRate, 6);
        double lossRate = Math.Max(0, unemployment - UnemploymentThreshold) * UnemploymentLossSensitivity +
            Math.Max(0, rateGap) * RateLossSensitivity;
        double losses = Math.Round(loans * Math.Min(1, lossRate), 6);
        return new(Math.Round(Math.Max(0, equity + earnings - losses), 6), earnings, losses, MinimumRatio, false);
    }

    private static BankCapitalRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.BankCapital.V1.json", ScenarioJsonContext.Default.BankCapitalRules);
        if (rules.Version != 1 || !Within(rules.OpeningEquity, 100) || !Within(rules.MinimumRatio, 0.5) ||
            rules.OpeningEquity < BankingRules.V1.OpeningLoans * rules.MinimumRatio || !Within(rules.RetainedEarningsRate, 0.05) ||
            !Within(rules.UnemploymentThreshold, 0.5) || !Within(rules.UnemploymentLossSensitivity, 1) ||
            !Within(rules.RateLossSensitivity, 1))
            throw new InvalidDataException("The bank capital values are invalid.");
        return rules;
    }

    private static bool Within(double value, double maximum) => double.IsFinite(value) && value > 0 && value <= maximum;
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record BankingRules(
    int Version, double OpeningDeposits, double OpeningLoans, double MonthlyGrowth,
    double DepositRateSensitivity, double LoanRateSensitivity, double MaximumLoanToDepositRatio, double CreditDemandSensitivity)
{
    public static BankingRules V1 { get; } = Load();

    public BankingReport Settle(BankingReport? previous, double rate, double neutralRate,
        BankCapitalRules? capitalRules = null, double unemployment = 0)
    {
        double deposits = previous?.Deposits ?? OpeningDeposits;
        double loans = previous?.Loans ?? OpeningLoans;
        double rateGap = rate - neutralRate;
        var capital = capitalRules?.Settle(previous?.Capital, loans, unemployment, rateGap);
        double closingDeposits = Math.Round(deposits * (1 + MonthlyGrowth + rateGap * DepositRateSensitivity), 6);
        double desiredLoans = Math.Round((loans - (capital?.LoanLosses ?? 0)) *
            (1 + MonthlyGrowth - rateGap * LoanRateSensitivity), 6);
        double fundingLimit = closingDeposits * MaximumLoanToDepositRatio;
        double capitalLimit = capital is null ? double.PositiveInfinity : capital.Equity / capital.MinimumRatio;
        double lendingLimit = Math.Floor(Math.Min(fundingLimit, capitalLimit) * 1_000_000) / 1_000_000;
        double closingLoans = Math.Min(desiredLoans, lendingLimit);
        double restricted = Math.Round(desiredLoans - closingLoans, 6);
        double demandEffect = loans > 0 ? Math.Round(-restricted / loans * CreditDemandSensitivity, 6) : 0;
        if (capital is not null)
            capital = capital with { ConstrainsLending = capitalLimit < fundingLimit && restricted > 0 };
        return new(closingDeposits, closingLoans, Math.Round(closingDeposits - deposits, 6),
            Math.Round(closingLoans - loans, 6), restricted, demandEffect, capital);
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

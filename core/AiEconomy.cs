namespace Sovereign.Core;

public enum AiEconomicPolicy
{
    MaintainBudget,
    Invest,
    ReduceDeficit,
    LowerInflation,
}

public sealed record AiEconomySnapshot(
    double MonthlyOutput, double PublicDebt, double MonthlyInflation, AiEconomicPolicy Policy);

public sealed record ForeignEconomicPolicy(
    AiEconomicPolicy Policy, double InflationTarget, double DebtToMonthlyOutputTarget,
    double Growth, double BalanceRate, double PricePressure, AiPolicyPriority Priority);

internal static class AiEconomy
{
    public static CountrySnapshot Advance(CountrySnapshot country, double shock, AiBalance rules, AiPolicyProfile profile)
    {
        if (country.AiEconomy is not { } previous)
            return country;

        var (inflationTarget, debtRatioTarget) = profile.Thresholds(rules);
        var policy = previous.MonthlyInflation >= inflationTarget
            ? AiEconomicPolicy.LowerInflation
            : previous.PublicDebt >= previous.MonthlyOutput * debtRatioTarget
                ? AiEconomicPolicy.ReduceDeficit
                : AiEconomicPolicy.Invest;

        var (growth, balanceRate, pricePressure) = Effect(policy, rules);
        double output = Round(previous.MonthlyOutput * (1 + growth + shock));
        double debt = Round(Math.Max(0, previous.PublicDebt - output * balanceRate));
        double inflation = Round(Math.Clamp(previous.MonthlyInflation + pricePressure + shock * rules.ShockPriceShare,
            rules.MinimumInflation, rules.MaximumInflation));

        return country with { AiEconomy = new AiEconomySnapshot(output, debt, inflation, policy) };
    }

    public static ForeignEconomicPolicy Explain(AiEconomySnapshot economy, AiBalance rules, AiPolicyProfile profile)
    {
        var (growth, balanceRate, pricePressure) = Effect(economy.Policy, rules);
        var (inflation, debtRatio) = profile.Thresholds(rules);
        return new(economy.Policy, inflation, debtRatio, growth, balanceRate, pricePressure, profile.Priority);
    }

    private static AiPolicyBalance Effect(AiEconomicPolicy policy, AiBalance rules) => policy switch
    {
        AiEconomicPolicy.LowerInflation => rules.LowerInflation,
        AiEconomicPolicy.ReduceDeficit => rules.ReduceDeficit,
        AiEconomicPolicy.Invest => rules.Invest,
        _ => new(0, 0, 0),
    };

    private static double Round(double value) => Math.Round(value, 6, MidpointRounding.ToEven);
}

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

internal static class AiEconomy
{
    public static CountrySnapshot Advance(CountrySnapshot country, double shock, AiBalance rules)
    {
        if (country.AiEconomy is not { } previous)
            return country;

        var policy = previous.MonthlyInflation >= rules.InflationTarget
            ? AiEconomicPolicy.LowerInflation
            : previous.PublicDebt >= previous.MonthlyOutput * rules.DebtRatioTarget
                ? AiEconomicPolicy.ReduceDeficit
                : AiEconomicPolicy.Invest;

        (double growth, double balanceRate, double pricePressure) = policy switch
        {
            AiEconomicPolicy.LowerInflation => rules.LowerInflation,
            AiEconomicPolicy.ReduceDeficit => rules.ReduceDeficit,
            _ => rules.Invest,
        };
        double output = Round(previous.MonthlyOutput * (1 + growth + shock));
        double debt = Round(Math.Max(0, previous.PublicDebt - output * balanceRate));
        double inflation = Round(Math.Clamp(previous.MonthlyInflation + pricePressure + shock * rules.ShockPriceShare,
            rules.MinimumInflation, rules.MaximumInflation));

        return country with { AiEconomy = new AiEconomySnapshot(output, debt, inflation, policy) };
    }

    private static double Round(double value) => Math.Round(value, 6, MidpointRounding.ToEven);
}

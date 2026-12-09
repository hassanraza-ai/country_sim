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
    public static CountrySnapshot Advance(CountrySnapshot country, double shock)
    {
        if (country.AiEconomy is not { } previous)
            return country;

        var policy = previous.MonthlyInflation >= 0.006
            ? AiEconomicPolicy.LowerInflation
            : previous.PublicDebt >= previous.MonthlyOutput * 1.2
                ? AiEconomicPolicy.ReduceDeficit
                : AiEconomicPolicy.Invest;

        (double growth, double balanceRate, double pricePressure) = policy switch
        {
            AiEconomicPolicy.LowerInflation => (-0.002, -0.002, -0.0018),
            AiEconomicPolicy.ReduceDeficit => (0, 0.016, -0.0006),
            _ => (0.005, -0.008, 0.0007),
        };
        double output = Round(previous.MonthlyOutput * (1 + growth + shock));
        double debt = Round(Math.Max(0, previous.PublicDebt - output * balanceRate));
        double inflation = Round(Math.Clamp(previous.MonthlyInflation + pricePressure + shock / 4, -0.005, 0.015));

        return country with { AiEconomy = new AiEconomySnapshot(output, debt, inflation, policy) };
    }

    private static double Round(double value) => Math.Round(value, 6, MidpointRounding.ToEven);
}

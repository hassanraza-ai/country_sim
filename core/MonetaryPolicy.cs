using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum MonetaryStance { Maintain, Ease, Neutral, Tighten }

public sealed record MonetaryReport(double OpeningRate, double AnnouncedRate, double DemandEffect, double NextMonthDemandEffect);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record MonetaryRules(int Version, double NeutralRate, double RateStep, double DemandSensitivity)
{
    public static MonetaryRules V1 { get; } = Load();

    public MonetaryReport Forecast(MonetaryReport? previous, MonetaryStance stance)
    {
        double openingRate = previous?.AnnouncedRate ?? NeutralRate;
        double announcedRate = stance switch
        {
            MonetaryStance.Maintain => openingRate,
            MonetaryStance.Ease => Math.Round(NeutralRate - RateStep, 6),
            MonetaryStance.Neutral => NeutralRate,
            MonetaryStance.Tighten => Math.Round(NeutralRate + RateStep, 6),
            _ => throw new ArgumentOutOfRangeException(nameof(stance)),
        };
        return new(openingRate, announcedRate, GrowthEffect(openingRate), GrowthEffect(announcedRate));
    }

    private double GrowthEffect(double rate) => Math.Round((NeutralRate - rate) * DemandSensitivity, 6);

    private static MonetaryRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.Monetary.V1.json", ScenarioJsonContext.Default.MonetaryRules);
        if (rules.Version != 1 || !double.IsFinite(rules.NeutralRate) || rules.NeutralRate is <= 0 or > 0.15 ||
            !double.IsFinite(rules.RateStep) || rules.RateStep <= 0 || rules.RateStep > rules.NeutralRate ||
            !double.IsFinite(rules.DemandSensitivity) || rules.DemandSensitivity is <= 0 or > 1)
            throw new InvalidDataException("The monetary policy balance values are invalid.");
        return rules;
    }
}

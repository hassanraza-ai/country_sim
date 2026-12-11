using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record WageReport(double NominalIndex, double RealIndex, double RealGrowth);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record WageRules(
    int Version, double InflationPassThrough, double HiringResponse, double MaximumIncrease, double MaximumCut,
    double HouseholdDemandResponse)
{
    public static WageRules V1 { get; } = Load();

    public double SettleNominalWage(SectorDefinition sector, SectorSnapshot previous, double settledInflation)
    {
        double hiringPressure = previous.JobsThousands / sector.OpeningJobsThousands - 1;
        double change = Math.Clamp(settledInflation * InflationPassThrough + hiringPressure * HiringResponse,
            -MaximumCut, MaximumIncrease);
        return Math.Round((previous.NominalWageIndex ?? 100) * (1 + change), 6);
    }

    public double DemandFromWages(WageReport? previous) =>
        Math.Round((previous?.RealGrowth ?? 0) * HouseholdDemandResponse, 6);

    private static WageRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.Wages.V1.json", ScenarioJsonContext.Default.WageRules);
        if (rules.Version != 1 || !Within(rules.InflationPassThrough, 1) || !Within(rules.HiringResponse, 0.2) ||
            !Within(rules.MaximumIncrease, 0.1) || !Within(rules.MaximumCut, rules.MaximumIncrease) ||
            !Within(rules.HouseholdDemandResponse, 1))
            throw new InvalidDataException("The wage balance values are invalid.");
        return rules;
    }

    private static bool Within(double value, double max) => double.IsFinite(value) && value > 0 && value <= max;
}

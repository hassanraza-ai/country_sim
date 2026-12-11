using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record LaborParticipation(double WorkingAgeThousands, double ParticipationRate, double LaborForceThousands);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record LaborRules(int Version, double OpeningParticipation, double MinimumParticipation,
    double MaximumParticipation, double UnemploymentResponse, double RealWageResponse, double ReturnToWorkBoost)
{
    public static LaborRules V1 { get; } = Load();

    public LaborParticipation Settle(EconomyDefinition definition, EconomySnapshot previous, PolicyDefinition? program)
    {
        double workingAge = Math.Round(definition.LaborForceThousands / OpeningParticipation, 6);
        double openingUnemployment = 1 - definition.Sectors.Sum(sector => sector.OpeningJobsThousands) / definition.LaborForceThousands;
        double unemploymentEffect = (openingUnemployment - previous.UnemploymentRate) * UnemploymentResponse;
        double wageEffect = (previous.Wages?.RealGrowth ?? 0) * RealWageResponse;
        double programEffect = program?.Id == 14 ? ReturnToWorkBoost : 0;
        double rate = Math.Round(Math.Clamp(OpeningParticipation + unemploymentEffect + wageEffect + programEffect,
            MinimumParticipation, MaximumParticipation), 6);
        return new(workingAge, rate, Math.Round(workingAge * rate, 6));
    }

    private static LaborRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.Labor.V1.json", ScenarioJsonContext.Default.LaborRules);
        if (rules.Version != 1 || !Within(rules.OpeningParticipation, 1) ||
            !Within(rules.MinimumParticipation, rules.OpeningParticipation) ||
            !Within(rules.MaximumParticipation, 1) || rules.MaximumParticipation <= rules.OpeningParticipation ||
            !Within(rules.UnemploymentResponse, 1) || !Within(rules.RealWageResponse, 1) ||
            !Within(rules.ReturnToWorkBoost, rules.MaximumParticipation - rules.OpeningParticipation))
            throw new InvalidDataException("The labor participation balance values are invalid.");
        return rules;
    }

    private static bool Within(double value, double maximum) => double.IsFinite(value) && value > 0 && value <= maximum;
}

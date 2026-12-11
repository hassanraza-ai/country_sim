using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record SectorSkills(double QualifiedThousands, double NextMonthQualifiedThousands, double OutputLimit, bool ConstrainsOutput);

internal sealed record SectorTraining(string SectorId, int PolicyId, double OpeningShare, double TrainingShare);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record SkillRules(int Version, double Attrition, double MaximumShare, SectorTraining[] Tracks)
{
    public static SkillRules V1 { get; } = Load();

    public SectorSkills? Forecast(SectorDefinition definition, SectorSnapshot previous, int policyId, double plannedOutput)
    {
        var track = Tracks.FirstOrDefault(item => item.SectorId == definition.Id);
        if (track is null)
            return null;

        double basePool = definition.OpeningJobsThousands * track.OpeningShare;
        double opening = previous.Skills?.NextMonthQualifiedThousands ?? basePool;
        double graduates = policyId == track.PolicyId ? definition.OpeningJobsThousands * track.TrainingShare : 0;
        double carryover = Math.Max(0, opening - basePool) * (1 - Attrition);
        double next = Math.Round(Math.Min(definition.OpeningJobsThousands * MaximumShare, basePool + carryover + graduates), 6);
        double cap = opening / definition.JobsPerUnit;
        return new(opening, next, cap, cap < plannedOutput);
    }

    private static SkillRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.Skills.V1.json", ScenarioJsonContext.Default.SkillRules);
        if (rules.Version != 1 || !double.IsFinite(rules.Attrition) || rules.Attrition is <= 0 or >= 1 ||
            !double.IsFinite(rules.MaximumShare) || rules.MaximumShare is <= 1 or > 2 ||
            rules.Tracks is not { Length: > 0 } ||
            rules.Tracks.Any(track => track is null || !double.IsFinite(track.OpeningShare) ||
                !double.IsFinite(track.TrainingShare) || track.OpeningShare <= 0 || track.OpeningShare >= rules.MaximumShare ||
                track.TrainingShare <= 0 || track.TrainingShare > rules.MaximumShare - track.OpeningShare ||
                !SliceContent.V1.Policies.Any(program => program.Id == track.PolicyId && program.SectorId == track.SectorId)) ||
            rules.Tracks.Select(track => track.SectorId).Distinct(StringComparer.Ordinal).Count() != rules.Tracks.Length)
            throw new InvalidDataException("The skills balance values are invalid.");
        return rules;
    }
}

using System.Text.Json.Serialization;

namespace Sovereign.Core;

internal sealed record CapacityProject(int PolicyId, double CapacityGain);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record CapacityInvestment(int Version, double Depreciation, double MaximumBonus, CapacityProject[] Projects)
{
    public static CapacityInvestment V1 { get; } = Load(1);
    public static CapacityInvestment V2 { get; } = Load(2);

    public double BonusNextMonth(double openingBonus, int policyId)
    {
        double gain = Projects.FirstOrDefault(project => project.PolicyId == policyId)?.CapacityGain ?? 0;
        return Math.Round(Math.Min(MaximumBonus, openingBonus * (1 - Depreciation) + gain), 6);
    }

    private static CapacityInvestment Load(int version)
    {
        var rules = ScenarioData.Load($"Sovereign.CapacityInvestment.V{version}.json", ScenarioJsonContext.Default.CapacityInvestment);
        if (rules.Version != version || !double.IsFinite(rules.Depreciation) || rules.Depreciation is <= 0 or >= 1 ||
            !double.IsFinite(rules.MaximumBonus) || rules.MaximumBonus is <= 0 or > 0.5 ||
            rules.Projects is not { Length: > 0 } ||
            rules.Projects.Any(project => project is null || !double.IsFinite(project.CapacityGain) ||
                project.CapacityGain <= 0 || project.CapacityGain > rules.MaximumBonus ||
                !SliceContent.V1.Policies.Any(policy => policy.Id == project.PolicyId && policy.CapacityChange > 0)) ||
            rules.Projects.Select(project => project.PolicyId).Distinct().Count() != rules.Projects.Length)
            throw new InvalidDataException("The capacity investment balance values are invalid.");
        return rules;
    }
}

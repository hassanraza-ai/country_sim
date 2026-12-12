using System.Text.Json.Serialization;

namespace Sovereign.Core;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record SolarInvestmentRules(int Version, decimal CapacityPerProject, decimal MaximumBonus, PolicyDefinition Program)
{
    public static SolarInvestmentRules V1 { get; } = Load();

    public decimal NextBonus(decimal openingBonus, int programId) =>
        programId == Program.Id ? Math.Min(MaximumBonus, openingBonus + CapacityPerProject) : openingBonus;

    private static SolarInvestmentRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.SolarInvestment.V1.json", ScenarioJsonContext.Default.SolarInvestmentRules);
        if (rules.Version != 1 || rules.CapacityPerProject <= 0 || rules.MaximumBonus < rules.CapacityPerProject ||
            rules.Program is not { Id: > 0, SectorId: GreenTransitionRules.Utilities, Spending: > 0 } ||
            !double.IsFinite(rules.Program.Spending) || !Enum.IsDefined(rules.Program.Category) ||
            string.IsNullOrWhiteSpace(rules.Program.Title) || string.IsNullOrWhiteSpace(rules.Program.Description) ||
            SliceContent.V1.Policies.Any(policy => policy.Id == rules.Program.Id || policy.Title == rules.Program.Title) ||
            rules.Program.DemandGrowth != 0 || rules.Program.CapacityChange != 0 || rules.Program.ImportSupplyChange != 0)
            throw new InvalidDataException("The solar investment balance values are invalid.");
        return rules;
    }
}

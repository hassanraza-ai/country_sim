using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record HouseholdWageIncome(string Group, double OpeningWageFund, double NominalWageFund, double RealWageFund)
{
    public double? RealIncomeIndex => OpeningWageFund == 0 ? null : RealWageFund / OpeningWageFund * 100;
}

internal sealed record WageAllocation(string SectorId, string GroupId, int Percent);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record HouseholdWageRules(int Version, WageAllocation[] Allocations)
{
    public static HouseholdWageRules V1 { get; } = Load();

    public ImmutableArray<HouseholdWageIncome> Describe(Scenario scenario, EconomySnapshot economy)
    {
        var sectors = economy.Sectors.Select((sector, index) => new
        {
            sector.Id,
            Opening = scenario.Economy.Sectors[index].OpeningJobsThousands,
            Settled = sector.JobsThousands * (sector.NominalWageIndex ?? 100) / 100,
        }).ToDictionary(sector => sector.Id, StringComparer.Ordinal);
        var allocations = Allocations.ToLookup(item => item.GroupId, StringComparer.Ordinal);

        return scenario.Politics.Groups.Select(group =>
        {
            double opening = 0, settled = 0;
            foreach (var allocation in allocations[group.Id])
            {
                var sector = sectors[allocation.SectorId];
                double share = allocation.Percent / 100.0;
                opening += sector.Opening * share;
                settled += sector.Settled * share;
            }
            return new HouseholdWageIncome(group.Name, opening, settled, settled / economy.ConsumerPriceIndex * 100);
        }).ToImmutableArray();
    }

    private static HouseholdWageRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.HouseholdWages.V1.json", ScenarioJsonContext.Default.HouseholdWageRules);
        var scenario = Scenario.HarborRecovery;
        var sectorIds = scenario.Economy.Sectors.Select(sector => sector.Id).ToHashSet(StringComparer.Ordinal);
        var groupIds = scenario.Politics.Groups.Select(group => group.Id).ToHashSet(StringComparer.Ordinal);
        if (rules.Version != 1 || rules.Allocations is not { Length: > 0 } ||
            rules.Allocations.Any(item => item is null || !sectorIds.Contains(item.SectorId) ||
                !groupIds.Contains(item.GroupId) || item.Percent is <= 0 or > 100) ||
            rules.Allocations.DistinctBy(item => (item.SectorId, item.GroupId)).Count() != rules.Allocations.Length ||
            sectorIds.Any(id => rules.Allocations.Where(item => item.SectorId == id).Sum(item => item.Percent) != 100))
            throw new InvalidDataException("The household wage shares must allocate each sector’s full wage fund.");
        return rules;
    }
}

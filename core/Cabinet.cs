using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum MinisterPortfolio { Finance, Industry, PublicServices }

public readonly record struct MinisterialOrders(int Finance = 0, int Industry = 0, int PublicServices = 0)
{
    public int TaskFor(MinisterPortfolio portfolio) => portfolio switch
    {
        MinisterPortfolio.Finance => Finance,
        MinisterPortfolio.Industry => Industry,
        MinisterPortfolio.PublicServices => PublicServices,
        _ => throw new ArgumentOutOfRangeException(nameof(portfolio)),
    };

    public MinisterialOrders Assign(MinisterPortfolio portfolio, int taskId) => portfolio switch
    {
        MinisterPortfolio.Finance => this with { Finance = taskId },
        MinisterPortfolio.Industry => this with { Industry = taskId },
        MinisterPortfolio.PublicServices => this with { PublicServices = taskId },
        _ => throw new ArgumentOutOfRangeException(nameof(portfolio)),
    };
}

public sealed record MinisterDefinition(MinisterPortfolio Portfolio, string Name, int Competence);

public sealed record MinisterialTaskDefinition(
    int Id, MinisterPortfolio Portfolio, string Title, string Description, GovernanceCost Cost,
    double Spending = 0, double Savings = 0, string? SectorId = null, double DemandGrowth = 0, double CapacityChange = 0);

public readonly record struct MinisterialTaskResult(
    MinisterialTaskDefinition Task, double NetSpending, double DemandGrowth, double CapacityChange);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record CabinetRules(
    int Version, ImmutableArray<MinisterDefinition> Ministers, ImmutableArray<MinisterialTaskDefinition> Tasks)
{
    public static CabinetRules V1 { get; } = Load();

    public ImmutableArray<MinisterialTaskResult> Forecast(MinisterialOrders orders)
    {
        if (orders == default)
            return [];

        var results = ImmutableArray.CreateBuilder<MinisterialTaskResult>();
        foreach (var minister in Ministers)
        {
            int id = orders.TaskFor(minister.Portfolio);
            if (id == 0)
                continue;

            var task = Tasks.FirstOrDefault(item => item.Id == id && item.Portfolio == minister.Portfolio)
                ?? throw new ArgumentException("Choose a task from the minister's portfolio.", nameof(orders));
            double competence = minister.Competence / 100.0;
            results.Add(new(task, Round(task.Spending - task.Savings * competence),
                Round(task.DemandGrowth * competence), Round(task.CapacityChange * competence)));
        }
        return results.ToImmutable();
    }

    private static CabinetRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.HarborRecovery.Cabinet.V1.json", ScenarioJsonContext.Default.CabinetRules);
        var economy = Scenario.HarborRecovery.Economy;
        if (rules.Version != 1 || rules.Ministers.IsDefaultOrEmpty || rules.Tasks.IsDefaultOrEmpty ||
            rules.Ministers.Any(minister => minister is null || string.IsNullOrWhiteSpace(minister.Name) ||
                minister.Competence is < 1 or > 100) ||
            !rules.Ministers.Select(minister => minister.Portfolio).SequenceEqual(Enum.GetValues<MinisterPortfolio>()) ||
            rules.Tasks.Any(task => task is null || task.Id <= 0 || !Enum.IsDefined(task.Portfolio) ||
                string.IsNullOrWhiteSpace(task.Title) || string.IsNullOrWhiteSpace(task.Description) ||
                task.Cost.PoliticalCapital < 0 || task.Cost.PoliticalCapital > GovernanceRules.V1.PoliticalCapitalCap ||
                task.Cost.AdministrativeCapacity <= 0 || task.Cost.AdministrativeCapacity > GovernanceRules.V1.AdministrativeCapacity ||
                !ValidAmount(task.Spending, 10) || !ValidAmount(task.Savings, 1) ||
                !ValidAmount(task.DemandGrowth, 0.15) || !ValidAmount(task.CapacityChange, 0.15) ||
                (task.SectorId is null ? task.DemandGrowth != 0 || task.CapacityChange != 0 :
                    !economy.Sectors.Any(sector => sector.Id == task.SectorId))) ||
            rules.Tasks.Select(task => task.Id).Distinct().Count() != rules.Tasks.Length ||
            rules.Ministers.Any(minister => !rules.Tasks.Any(task => task.Portfolio == minister.Portfolio)))
            throw new InvalidDataException("The Harbor Recovery cabinet data is invalid.");
        return rules;
    }

    private static bool ValidAmount(double amount, double maximum) =>
        double.IsFinite(amount) && amount >= 0 && amount <= maximum;

    private static double Round(double value) => Math.Round(value, 6, MidpointRounding.ToEven);
}

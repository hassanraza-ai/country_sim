using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class GridReinforcementTests
{
    [Fact]
    public void GridMaintenanceRaisesForecastCapacityAndCarriesHigherDemandIntoTheNextTurn()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var untreated = new Campaign(2025, options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var crews = campaign.Policies.Single(policy => policy.Title == "Grid maintenance crews");
        var funded = baseline with { PolicyId = crews.Id };

        var routine = campaign.ForecastTrade(baseline);
        var reinforced = campaign.ForecastTrade(funded);
        var routineSupply = UtilitySupply.Account(routine.Economy, routine.Trade);
        var reinforcedSupply = UtilitySupply.Account(reinforced.Economy, reinforced.Trade);
        Assert.True(reinforced.Economy.Power!.GridCapacity > routine.Economy.Power!.GridCapacity);
        Assert.True(reinforcedSupply.Demand > routineSupply.Demand);
        Assert.Equal(reinforcedSupply.Demand,
            reinforcedSupply.Domestic + reinforcedSupply.Imports + reinforcedSupply.Unmet, 6);

        campaign.EndMonth(funded);
        untreated.EndMonth(baseline);
        var next = campaign.ForecastTrade(baseline);
        var untreatedNext = untreated.ForecastTrade(baseline);
        Assert.True(UtilitySupply.Account(next.Economy, next.Trade).Demand >
            UtilitySupply.Account(untreatedNext.Economy, untreatedNext.Trade).Demand);
    }

    [Fact]
    public void ScheduledGridMaintenanceAddsCapacityFromTheNextTurnAndSurvivesReopening()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var previous = new Campaign(2025, Campaign.ReserveNewsRulesVersion, options: options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var crews = campaign.Policies.Single(policy => policy.Title == "Grid maintenance crews");
        Assert.Equal(0.045, campaign.PreviewCapacityInvestment(crews));
        Assert.Equal(0, previous.PreviewCapacityInvestment(crews));

        var february = campaign.World.Calendar.Month.AddMonths(1);
        campaign.ScheduleProgram(february, crews.Id);
        previous.ScheduleProgram(february, crews.Id);
        foreach (var scenario in new[] { campaign, previous })
        {
            scenario.EndMonth(baseline);
            Assert.Equal(0, Grid(scenario).NextCapacityBonus);
            scenario.EndMonth(baseline);
        }

        Assert.Equal(Grid(previous).Capacity, Grid(campaign).Capacity);
        Assert.Equal(0.045, Grid(campaign).NextCapacityBonus);
        Assert.Equal(0, Grid(previous).NextCapacityBonus);
        var saved = CampaignSave.Write(campaign, baseline);
        var resumed = CampaignSave.Read(saved).Campaign;
        Assert.Equal(saved, CampaignSave.Write(resumed, baseline));
        resumed.EndMonth(baseline);
        previous.EndMonth(baseline);
        Assert.Equal(1.045, Grid(resumed).Capacity / Grid(previous).Capacity, 6);
        Assert.Equal(0.04275, Grid(resumed).NextCapacityBonus, 6);

        static SectorSnapshot Grid(Campaign current) =>
            current.EconomySnapshot!.Sectors.Single(sector => sector.Id == "UTL");
    }
}

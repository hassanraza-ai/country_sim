using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class CabinetTests
{
    [Fact]
    public void CabinetTasksUseTheSharedBudgetAndApplyTheirForecastEffects()
    {
        var campaign = new Campaign(2025);
        var baseline = new Campaign(2025);
        var orders = new MinisterialOrders(Finance: 1, Industry: 4, PublicServices: 5);
        var decision = new CampaignDecision(TaxPolicy.Baseline, Ministers: orders);

        Assert.Equal(3, campaign.Ministers.Length);
        Assert.Equal(6, campaign.MinisterialTasks.Length);
        var tasks = campaign.PreviewMinisterialTasks(orders);
        Assert.Equal(-0.30, tasks[0].NetSpending, 6);
        Assert.Equal(0.06, tasks[1].CapacityChange, 6);
        Assert.Equal(0.0595, tasks[2].CapacityChange, 6);
        Assert.Equal(new GovernanceCost(4, 7), campaign.PreviewGovernance(decision)!.Ministers);
        var spending = campaign.PreviewSpending(decision);
        Assert.Equal(0.39, spending.Ministerial, 6);

        var report = campaign.EndMonth(decision).LastReport!;
        baseline.EndMonth(TaxPolicy.Baseline);
        Assert.Equal(orders, report.Ministers);
        Assert.Equal(spending.Total, report.Spending);
        Assert.Equal(spending.Ministerial, report.MinisterialSpending);
        Assert.Equal(7, campaign.World.Governance!.LastCapacityUsed);
        Assert.Equal(BaselineCapacity("UTL") * 1.06, Capacity("UTL"), 6);
        Assert.Equal(BaselineCapacity("PUB") * 1.0595, Capacity("PUB"), 6);
        var contributions = campaign.MetricHistory[^1].Find(MetricId.Spending)!.Contributors;
        Assert.Equal(spending.Ministerial, Assert.Single(contributions, item => item.Name == "Ministerial actions").Amount);

        campaign.EndMonth(TaxPolicy.Baseline);
        baseline.EndMonth(TaxPolicy.Baseline);
        Assert.Equal(BaselineCapacity("UTL"), Capacity("UTL"));
        Assert.Equal(BaselineCapacity("PUB"), Capacity("PUB"));

        double Capacity(string sector) => campaign.EconomySnapshot!.Sectors.Single(item => item.Id == sector).Capacity;
        double BaselineCapacity(string sector) => baseline.EconomySnapshot!.Sectors.Single(item => item.Id == sector).Capacity;
    }

    [Fact]
    public void InvalidPortfoliosAndOvercommitmentLeaveTheTurnIntact()
    {
        var campaign = new Campaign(2025);
        var invalid = new CampaignDecision(TaxPolicy.Baseline, Ministers: new MinisterialOrders(Finance: 3));
        var before = campaign.World;
        Assert.Throws<ArgumentException>(() => campaign.PreviewSpending(invalid));
        Assert.Throws<ArgumentException>(() => CampaignSave.Write(campaign, invalid));
        Assert.Throws<ArgumentException>(() => campaign.EndMonth(invalid));

        var overcommitted = new CampaignDecision(TaxPolicy.Baseline, PolicyId: 1,
            Ministers: new MinisterialOrders(Finance: 1, Industry: 4));
        var preview = campaign.PreviewGovernance(overcommitted)!;
        Assert.Equal(9, preview.Total.AdministrativeCapacity);
        Assert.Equal(preview.BlockedReason, Assert.Throws<GovernanceBudgetException>(() => campaign.PreviewSpending(overcommitted)).Message);
        Assert.Equal(preview.BlockedReason, Assert.Throws<GovernanceBudgetException>(() => CampaignSave.Write(campaign, overcommitted)).Message);
        Assert.Equal(preview.BlockedReason, Assert.Throws<GovernanceBudgetException>(() => campaign.EndMonth(overcommitted)).Message);
        Assert.Same(before, campaign.World);
    }

    [Fact]
    public void PendingTasksAndSettledEffectsSurviveSavingAndReplay()
    {
        var campaign = new Campaign(2025);
        var decision = new CampaignDecision(TaxPolicy.Baseline, Ministers: new MinisterialOrders(Industry: 3, PublicServices: 6));
        var file = CampaignSave.Write(campaign, decision);
        var loaded = CampaignSave.Read(file);
        Assert.Equal(Campaign.CurrentRulesVersion, file[4]);
        Assert.Equal(decision, loaded.PendingDecision);
        Assert.Equal(file, CampaignSave.Write(loaded.Campaign, loaded.PendingDecision));

        var report = campaign.EndMonth(decision).LastReport;
        Assert.Equal(report, loaded.Campaign.EndMonth(loaded.PendingDecision).LastReport);
        var baseline = new Campaign(2025);
        baseline.EndMonth(TaxPolicy.Baseline);
        Assert.All(new[] { "MAN", "CON" }, sector =>
            Assert.True(campaign.EconomySnapshot!.Sectors.Single(item => item.Id == sector).Demand >
                baseline.EconomySnapshot!.Sectors.Single(item => item.Id == sector).Demand));

        var resumed = CampaignSave.Read(CampaignSave.Write(loaded.Campaign, TaxPolicy.Baseline)).Campaign;
        Assert.Equal(report, resumed.Snapshot.LastReport);
        Assert.Equal(campaign.EconomySnapshot!.Sectors.ToArray(), resumed.EconomySnapshot!.Sectors.ToArray());
    }

    [Fact]
    public void VersionSixteenSavesRetainTheirOriginalTurnRules()
    {
        var campaign = new Campaign(2025, Campaign.ProgramScheduleRulesVersion);
        campaign.EndMonth(TaxPolicy.Baseline);
        var file = CampaignSave.Write(campaign, TaxPolicy.Baseline);
        var restored = CampaignSave.Read(file).Campaign;
        Assert.Equal(16, file[4]);
        Assert.Empty(restored.Ministers);
        Assert.Equal(file, CampaignSave.Write(restored, TaxPolicy.Baseline));
        Assert.Throws<ArgumentException>(() =>
            restored.EndMonth(new CampaignDecision(TaxPolicy.Baseline, Ministers: new MinisterialOrders(Finance: 1))));
    }
}

using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class CampaignScenarioTests
{
    [Fact]
    public void TheDebtTrapUsesItsOwnBudgetAndFiscalObjectives()
    {
        var options = new CampaignOptions(CampaignLength.Short, Scenario: CampaignScenario.DebtTrap);
        var campaign = new Campaign(2025, options);
        var harbor = new Campaign(2025);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        Assert.Equal("debt-trap", campaign.World.ScenarioId);
        Assert.Equal("The Debt Trap", campaign.Snapshot.Scenario);
        Assert.Equal(164, campaign.Snapshot.PublicDebt);
        Assert.Equal(21.1, campaign.PreviewSpending(baseline).Operating);
        Assert.Equal(120, harbor.Snapshot.PublicDebt);
        Assert.Equal(20, harbor.PreviewSpending(baseline).Operating);
        Assert.Equal(2, Assert.Single(campaign.Objectives, item => item.Id == CampaignObjectiveId.BalancedMonths).Target);
        Assert.Equal(164, Assert.Single(campaign.Objectives, item => item.Id == CampaignObjectiveId.NoBorrowing).Target);

        var settled = campaign.EndMonth(baseline).LastReport!;
        Assert.Equal(0.656, settled.DebtService);
        Assert.Equal(21.756, settled.Spending);
        var file = CampaignSave.Write(campaign, baseline);
        var loaded = CampaignSave.Read(file);
        Assert.Equal(Campaign.CurrentRulesVersion, file[4]);
        Assert.Equal(options, loaded.Campaign.Options);
        Assert.Equal(campaign.Objectives.ToArray(), loaded.Campaign.Objectives.ToArray());
        Assert.Equal(file, CampaignSave.Write(loaded.Campaign, loaded.PendingDecision));
        Assert.Equal(campaign.EndMonth(baseline), loaded.Campaign.EndMonth(loaded.PendingDecision));
    }

    [Fact]
    public void TheDebtTrapForecastsInterestAndRetainsInterestFreeOlderSaves()
    {
        var options = new CampaignOptions(CampaignLength.Short, Scenario: CampaignScenario.DebtTrap);
        var current = new Campaign(2025, options);
        var earlier = new Campaign(2025, Campaign.GreenTransitionRulesVersion, options: options);
        var draft = new CampaignDecision(TaxPolicy.Increase);
        var forecast = current.ForecastBudget(draft);
        Assert.Equal(0.656, forecast.Spending.DebtService);
        Assert.Equal(forecast.Revenue - forecast.Spending.Operating, forecast.PrimaryBalance, 6);
        var earlierForecast = earlier.ForecastBudget(draft);
        Assert.Equal(0, earlierForecast.Spending.DebtService);
        Assert.Equal(earlierForecast.Balance, earlierForecast.PrimaryBalance);
        var settled = current.EndMonth(draft);
        var report = settled.LastReport!;
        Assert.Equal(report.Revenue - forecast.Spending.Operating, report.PrimaryBalance, 6);
        Assert.Equal(164 - report.BudgetBalance, settled.PublicDebt, 6);
        double expected = Math.Round(settled.PublicDebt * 0.048 / 12, 6);
        Assert.Equal(expected, current.ForecastBudget(draft).Spending.DebtService);
        Assert.Contains(current.MetricHistory[^1].Find(MetricId.Spending)!.Contributors,
            entry => entry.Name == "Debt service" && entry.Amount == 0.656);

        var legacySave = CampaignSave.Read(CampaignSave.Write(earlier, draft));
        var legacyReport = legacySave.Campaign.EndMonth(legacySave.PendingDecision).LastReport!;
        Assert.Equal(0, legacyReport.DebtService);
        Assert.Equal(legacyReport.BudgetBalance, legacyReport.PrimaryBalance);
    }

    [Fact]
    public void GreenTransitionAppliesGridStressAndRecoversItsGoalsAfterHandover()
    {
        var options = new CampaignOptions(CampaignLength.Short, Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var harbor = new Campaign(2025);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        Assert.Equal("green-transition", campaign.World.ScenarioId);
        Assert.Throws<ArgumentException>(() => new Campaign(2025, Campaign.ForeignPriorityRulesVersion, options: options));

        for (int month = 0; month < 3; month++)
        {
            campaign.AdvanceMonth(baseline);
            harbor.AdvanceMonth(baseline);
        }
        Assert.Equal(0.88,
            campaign.EconomySnapshot!.Sectors.Single(sector => sector.Id == "UTL").Capacity /
            harbor.EconomySnapshot!.Sectors.Single(sector => sector.Id == "UTL").Capacity, 6);
        var before = Assert.Single(campaign.Objectives, item => item.Id == CampaignObjectiveId.UtilityCoverage);
        Assert.Equal(CampaignObjectiveStatus.InProgress, before.Status);
        var grid = campaign.MetricHistory[^1].Find(MetricId.DomesticUtilityCoverage)!;
        Assert.Equal(before.Value, grid.Value);
        Assert.Equal(MetricConfidence.Reconciled, grid.Provenance.Confidence);
        Assert.Contains(grid.Contributors, contributor => contributor.Name == "Domestic utility output" && contributor.Amount < 0);
        Assert.Equal(MetricConfidence.Reconciled, campaign.MetricHistory[^1].Find(MetricId.NonExtractionOutputGrowth)!.Provenance.Confidence);

        var pending = new CampaignDecision(TaxPolicy.Baseline, PolicyId: 5);
        var save = CampaignSave.Read(CampaignSave.Write(campaign, pending));
        Assert.Equal(options, save.Campaign.Options);
        Assert.Equal(grid.Value, save.Campaign.MetricHistory[^1].Find(MetricId.DomesticUtilityCoverage)!.Value);
        Assert.Equal(pending, save.PendingDecision);
        campaign.AdvanceMonth(pending);
        save.Campaign.AdvanceMonth(save.PendingDecision);
        var after = Assert.Single(campaign.Objectives, item => item.Id == CampaignObjectiveId.UtilityCoverage);
        Assert.True(after.Value > before.Value);
        while (!campaign.Snapshot.IsComplete)
        {
            campaign.AdvanceMonth(baseline);
            save.Campaign.AdvanceMonth(baseline);
        }
        foreach (var result in new[] { campaign, save.Campaign })
            result.CompleteGovernment(result.GovernmentOptions[0].ChosenPartner);
        Assert.Equal(campaign.LegacyReport!.Score, save.Campaign.LegacyReport!.Score);
        Assert.Equal(campaign.Objectives.ToArray(), save.Campaign.Objectives.ToArray());
        Assert.Equal(CampaignSave.Write(campaign, baseline), CampaignSave.Write(save.Campaign, baseline));
    }

    [Fact]
    public void VersionTwentyOneContinuesToLoadHarborRecovery()
    {
        var original = new Campaign(2025, Campaign.CampaignObjectiveRulesVersion);
        var file = CampaignSave.Write(original, TaxPolicy.Baseline);
        var loaded = CampaignSave.Read(file);
        Assert.Equal(21, file[4]);
        Assert.Equal(CampaignScenario.HarborRecovery, loaded.Campaign.Options.Scenario);
        Assert.Equal(original.Objectives.ToArray(), loaded.Campaign.Objectives.ToArray());
        Assert.Equal(file, CampaignSave.Write(loaded.Campaign, TaxPolicy.Baseline));
    }
}

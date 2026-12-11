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
        Assert.Equal(21.1, settled.Spending);
        var file = CampaignSave.Write(campaign, baseline);
        var loaded = CampaignSave.Read(file);
        Assert.Equal(Campaign.CurrentRulesVersion, file[4]);
        Assert.Equal(options, loaded.Campaign.Options);
        Assert.Equal(campaign.Objectives.ToArray(), loaded.Campaign.Objectives.ToArray());
        Assert.Equal(file, CampaignSave.Write(loaded.Campaign, loaded.PendingDecision));
        Assert.Equal(campaign.EndMonth(baseline), loaded.Campaign.EndMonth(loaded.PendingDecision));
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

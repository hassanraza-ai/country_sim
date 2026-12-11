using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class GovernanceTests
{
    [Fact]
    public void CrossScreenOrdersShareTheSameBudgetForPreviewSaveAndResolution()
    {
        var campaign = new Campaign(2025);
        var decision = new CampaignDecision(TaxPolicy.Baseline, Conflict: ConflictOrder.Resupply, PolicyId: 1,
            Diplomacy: new DiplomaticOrder(new CountryId(2), DiplomaticAction.Summit));
        Assert.Equal(new GovernanceCost(5, 6), campaign.PreviewGovernance(decision)!.Total);

        for (int turn = 0; turn < 3; turn++)
            campaign.EndMonth(TaxPolicy.Baseline);

        var before = campaign.World;
        var preview = campaign.PreviewGovernance(decision)!;
        Assert.Equal(new GovernanceCost(3, 4), preview.Program);
        Assert.Equal(new GovernanceCost(2, 2), preview.Diplomacy);
        Assert.Equal(new GovernanceCost(0, 3), preview.Supplies);
        Assert.Equal(new GovernanceCost(5, 9), preview.Total);
        Assert.Contains("Administrative capacity", preview.BlockedReason!);
        Assert.Equal(preview.BlockedReason, Assert.Throws<GovernanceBudgetException>(() => campaign.PreviewSpending(decision)).Message);
        Assert.Equal(preview.BlockedReason, Assert.Throws<GovernanceBudgetException>(() => CampaignSave.Write(campaign, decision)).Message);
        Assert.Equal(preview.BlockedReason, Assert.Throws<GovernanceBudgetException>(() => campaign.EndMonth(decision)).Message);
        Assert.Same(before, campaign.World);

        var affordable = decision with { Diplomacy = null };
        var checkpoint = CampaignSave.Write(campaign, affordable);
        var loaded = CampaignSave.Read(checkpoint);
        Assert.Equal(Campaign.CurrentRulesVersion, checkpoint[4]);
        Assert.Equal(affordable, loaded.PendingDecision);
        Assert.Equal(checkpoint, CampaignSave.Write(loaded.Campaign, loaded.PendingDecision));
        campaign.EndMonth(affordable);
        loaded.Campaign.EndMonth(loaded.PendingDecision);
        var settled = campaign.World.Governance!;
        Assert.Equal(3, settled.LastCapitalSpent);
        Assert.Equal(7, settled.LastCapacityUsed);
        Assert.Equal(preview.PoliticalCapital - settled.LastCapitalSpent + settled.LastCapitalRecovered, settled.PoliticalCapital);
        var next = new CampaignDecision(TaxPolicy.Baseline);
        Assert.Equal(7, campaign.PreviewGovernance(next)!.AdministrativeCapacity);
        Assert.Equal(default, campaign.PreviewGovernance(next)!.Total);
        var result = CampaignSave.Write(campaign, next);
        Assert.Equal(result, CampaignSave.Write(loaded.Campaign, next));
        Assert.Equal(settled, CampaignSave.Read(result).Campaign.World.Governance);
    }

    [Fact]
    public void PoliticalCapitalCarriesForwardAndCanRunShortBeforeCapacity()
    {
        var campaign = new Campaign(2025);
        var decision = new CampaignDecision(TaxPolicy.Baseline, PolicyId: 1,
            Diplomacy: new DiplomaticOrder(new CountryId(2), DiplomaticAction.Aid));
        campaign.EndMonth(decision);
        campaign.EndMonth(decision);

        var preview = campaign.PreviewGovernance(decision)!;
        Assert.True(preview.PoliticalCapital < preview.Total.PoliticalCapital);
        Assert.True(preview.Total.AdministrativeCapacity <= preview.AdministrativeCapacity);
        Assert.Contains("Political capital", Assert.Throws<GovernanceBudgetException>(() => campaign.EndMonth(decision)).Message);

        campaign.EndMonth(TaxPolicy.Baseline);
        Assert.Null(campaign.PreviewGovernance(decision with { Diplomacy = null })!.BlockedReason);
    }

    [Fact]
    public void RecoveryUsesApprovalAndStopsAtTheReserveCap()
    {
        var rules = GovernanceRules.V1;
        var preview = rules.Preview(rules.Open(), null, null, ConflictOrder.Hold);
        Assert.Equal(new GovernanceSnapshot(10, 0, 2, 0), rules.Settle(preview, 40));
        Assert.Equal(new GovernanceSnapshot(13, 0, 5, 0), rules.Settle(preview, 100));
        Assert.Equal(new GovernanceSnapshot(30, 0, 1, 0), rules.Settle(preview with { PoliticalCapital = 29 }, 100));
    }

    [Fact]
    public void EarlierSavesKeepTheirOriginalDecisionRules()
    {
        var campaign = new Campaign(2025, Campaign.SeasonalDemandRulesVersion);
        for (int turn = 0; turn < 3; turn++)
            campaign.EndMonth(TaxPolicy.Baseline);

        var decision = new CampaignDecision(TaxPolicy.Baseline, Conflict: ConflictOrder.Resupply, PolicyId: 1,
            Diplomacy: new DiplomaticOrder(new CountryId(2), DiplomaticAction.Summit));
        var saved = CampaignSave.Read(CampaignSave.Write(campaign, decision));
        Assert.Null(saved.Campaign.PreviewGovernance(saved.PendingDecision));
        Assert.Equal(1, saved.Campaign.EndMonth(saved.PendingDecision).LastReport!.PolicyId);
        Assert.Null(saved.Campaign.World.Governance);
        Assert.Equal(14, CampaignSave.Write(saved.Campaign, TaxPolicy.Baseline)[4]);
    }
}

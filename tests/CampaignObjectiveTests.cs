using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class CampaignObjectiveTests
{
    [Fact]
    public void ObjectivesFollowSettledAccountsAndTheConfirmedGovernment()
    {
        var campaign = new Campaign(2025, new CampaignOptions(CampaignLength.Short));
        Assert.Equal(3, campaign.Objectives.Length);
        Assert.All(campaign.Objectives, objective => Assert.Equal(CampaignObjectiveStatus.InProgress, objective.Status));
        for (int month = 0; month < 6; month++)
            campaign.EndMonth(TaxPolicy.Increase);

        Assert.Null(campaign.Outcome);
        Assert.Equal(CampaignObjectiveStatus.InProgress,
            Assert.Single(campaign.Objectives, item => item.Id == CampaignObjectiveId.FormGovernment).Status);
        double growth = 100 * (campaign.Snapshot.MonthlyOutput / campaign.MetricHistory[0].Find(MetricId.MonthlyOutput)!.Value - 1);
        Assert.Equal(growth, Assert.Single(campaign.Objectives, item => item.Id == CampaignObjectiveId.OutputGrowth).Value, 5);
        int balanced = campaign.MetricHistory.Count(month => month.Find(MetricId.BudgetBalance) is { Value: >= 0 });
        Assert.Equal(balanced, Assert.Single(campaign.Objectives, item => item.Id == CampaignObjectiveId.BalancedMonths).Value);

        var government = campaign.GovernmentOptions[0];
        campaign.CompleteGovernment(government.ChosenPartner);
        var outcome = campaign.Outcome!;
        Assert.Equal(government, outcome.Government);
        Assert.DoesNotContain(outcome.Objectives, item => item.Status == CampaignObjectiveStatus.InProgress);
        var previous = CampaignSave.Read(CampaignSave.Write(campaign, TaxPolicy.Baseline)).Campaign;
        Assert.Equal(outcome.Objectives.ToArray(), previous.Outcome!.Objectives.ToArray());
        Assert.Equal(outcome.Government, previous.Outcome.Government);
    }

    [Fact]
    public void NoBorrowingReportsAMissedTargetWhenClosingDebtRises()
    {
        var options = new CampaignOptions(CampaignLength.Short, Challenge: CampaignChallenge.NoBorrowing);
        var campaign = new Campaign(2025, options);
        var startingDebt = campaign.Snapshot.PublicDebt;
        var opening = Assert.Single(campaign.Objectives, item => item.Id == CampaignObjectiveId.NoBorrowing);
        Assert.Equal(startingDebt, opening.Target);
        Assert.Equal(CampaignObjectiveStatus.Met, opening.Status);
        for (int month = 0; month < 6; month++)
            campaign.EndMonth(TaxPolicy.Relief);

        var file = CampaignSave.Write(campaign, TaxPolicy.Baseline);
        Assert.Equal(Campaign.CurrentRulesVersion, file[4]);
        var loaded = CampaignSave.Read(file).Campaign;
        Assert.Equal(options, loaded.Options);
        var closing = Assert.Single(loaded.Objectives, item => item.Id == CampaignObjectiveId.NoBorrowing);
        Assert.Equal(loaded.Snapshot.PublicDebt, closing.Value);
        Assert.True(closing.Value > closing.Target);
        Assert.Equal(CampaignObjectiveStatus.Missed, closing.Status);
    }

    [Fact]
    public void AVersionTwentyShortCampaignKeepsItsOptionsAndLayout()
    {
        var earlier = new Campaign(2025, Campaign.CampaignSetupRulesVersion,
            options: new CampaignOptions(CampaignLength.Short, CampaignDifficulty.Easy));
        earlier.EndMonth(TaxPolicy.Baseline);
        byte[] file = CampaignSave.Write(earlier, TaxPolicy.Baseline);
        var loaded = CampaignSave.Read(file).Campaign;
        Assert.Equal(20, file[4]);
        Assert.Equal(earlier.Options, loaded.Options);
        Assert.Empty(loaded.Objectives);
        Assert.Equal(file, CampaignSave.Write(loaded, TaxPolicy.Baseline));
    }
}

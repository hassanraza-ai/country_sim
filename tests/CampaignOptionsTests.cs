using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class CampaignOptionsTests
{
    [Fact]
    public void AShortCampaignMovesTheElectionAndEndsAfterSixTurns()
    {
        var options = new CampaignOptions(CampaignLength.Short, CampaignDifficulty.Hard);
        var campaign = new Campaign(2025, options);
        Assert.Equal(6, campaign.Snapshot.DurationMonths);
        Assert.Equal(5, campaign.World.Governance!.PoliticalCapital);
        for (int month = 0; month < 5; month++)
        {
            Assert.Equal(month >= 3, campaign.CanCampaign);
            campaign.EndMonth(TaxPolicy.Baseline);
        }
        var pending = new CampaignDecision(TaxPolicy.Relief, Outreach: CampaignAction.JobsRally);
        var file = CampaignSave.Write(campaign, pending);
        var loaded = CampaignSave.Read(file);
        Assert.Equal(Campaign.CurrentRulesVersion, file[4]);
        Assert.Equal(options, loaded.Campaign.Options);
        Assert.Equal(file, CampaignSave.Write(loaded.Campaign, loaded.PendingDecision));
        campaign.EndMonth(pending);
        loaded.Campaign.EndMonth(loaded.PendingDecision);
        Assert.Equal(new DateOnly(2025, 6, 1), campaign.Snapshot.LastReport!.Month);
        Assert.True(campaign.Snapshot.IsComplete);
        Assert.NotNull(campaign.PoliticsSnapshot!.Election);
        Assert.Equal(CampaignSave.Write(campaign, TaxPolicy.Baseline), CampaignSave.Write(loaded.Campaign, TaxPolicy.Baseline));
    }

    [Theory]
    [InlineData(CampaignDifficulty.Easy, 20, 0.7)]
    [InlineData(CampaignDifficulty.Normal, 8, 1)]
    [InlineData(CampaignDifficulty.Hard, 5, 1.3)]
    public void PresetsSetTheDisclosedReserveAndVolatility(CampaignDifficulty difficulty, int reserve, double volatility)
    {
        var normal = new Campaign(2025);
        var campaign = new Campaign(2025, new CampaignOptions(Difficulty: difficulty));
        Assert.Equal(12, campaign.Snapshot.DurationMonths);
        Assert.Equal(reserve, campaign.World.Governance!.PoliticalCapital);
        double reference = normal.EndMonth(TaxPolicy.Baseline).LastReport!.DemandShock;
        Assert.Equal(reference * volatility, campaign.EndMonth(TaxPolicy.Baseline).LastReport!.DemandShock, 5);
    }

    [Fact]
    public void VersionNineteenSavesRetainTheFullNormalCampaign()
    {
        var earlier = new Campaign(2025, Campaign.ConflictScheduleRulesVersion);
        earlier.EndMonth(TaxPolicy.Baseline);
        var file = CampaignSave.Write(earlier, TaxPolicy.Baseline);
        var loaded = CampaignSave.Read(file);
        Assert.Equal(19, file[4]);
        Assert.Equal(default(CampaignOptions), loaded.Campaign.Options);
        Assert.Equal(12, loaded.Campaign.Snapshot.DurationMonths);
        Assert.Equal(file, CampaignSave.Write(loaded.Campaign, loaded.PendingDecision));
    }
}

using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class CampaignLegacyTests
{
    [Fact]
    public void SixExplainedDimensionsAndTheFinalScoreSurviveReload()
    {
        var campaign = new Campaign(2025, new CampaignOptions(CampaignLength.Short, CampaignDifficulty.Hard));
        Assert.Null(campaign.LegacyReport);
        for (int month = 0; month < 6; month++)
            campaign.EndMonth(TaxPolicy.Baseline);
        Assert.Null(campaign.LegacyReport);

        campaign.CompleteGovernment(campaign.GovernmentOptions[0].ChosenPartner);
        var report = campaign.LegacyReport!;
        Assert.Equal(Enum.GetValues<LegacyDimension>(), report.Dimensions.Select(item => item.Dimension));
        Assert.All(report.Dimensions, dimension =>
        {
            Assert.Equal(100, dimension.Contributors.Sum(item => item.Maximum));
            Assert.All(dimension.Contributors, item => Assert.InRange(item.Points, 0, item.Maximum));
            Assert.Equal(dimension.Score, dimension.Contributors.Sum(item => item.Points), 2);
        });
        Assert.Equal(1.05, report.DifficultyMultiplier);
        Assert.Equal(Math.Clamp(report.BaseScore * report.DifficultyMultiplier + report.ObjectiveBonus, 0, 100), report.Score, 2);
        var loaded = CampaignSave.Read(CampaignSave.Write(campaign, TaxPolicy.Baseline)).Campaign.LegacyReport!;
        Assert.Equal(report.Score, loaded.Score);
        Assert.Equal(report.Grade, loaded.Grade);
        Assert.Equal(report.Dimensions.SelectMany(item => item.Contributors), loaded.Dimensions.SelectMany(item => item.Contributors));
    }

    [Fact]
    public void CulturalExchangeAddsTheExpectedCultureContribution()
    {
        var campaign = new Campaign(2025, new CampaignOptions(CampaignLength.Short));
        var exchange = new DiplomaticOrder(new CountryId(2), DiplomaticAction.CulturalExchange);
        campaign.EndMonth(new CampaignDecision(TaxPolicy.Baseline, Diplomacy: exchange));
        for (int month = 1; month < 6; month++)
            campaign.EndMonth(TaxPolicy.Baseline);
        campaign.CompleteGovernment(campaign.GovernmentOptions[0].ChosenPartner);
        var culture = Assert.Single(campaign.LegacyReport!.Dimensions, item => item.Dimension == LegacyDimension.Culture);
        Assert.Equal(16.67, culture.Score, 2);
        Assert.Contains(culture.Contributors, item => item.Name == "Completed cultural exchanges" && item.Points == 16.67);
    }
}

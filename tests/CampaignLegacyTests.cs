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

    [Theory]
    [InlineData(CampaignLength.Short)]
    [InlineData(CampaignLength.Full)]
    public void GreenTransitionScoresSettledEmissionsAndReservoirAcrossTheCampaign(CampaignLength length)
    {
        var campaign = new Campaign(2025, new CampaignOptions(length, Scenario: CampaignScenario.GreenTransition));
        Finish(campaign);
        var settled = campaign.MetricHistory.Where(month => !month.IsOpening).ToArray();
        double intensity = settled.Average(month => month.Find(MetricId.EmissionsPerHundredOutputUnits)!.Value);
        double reservoir = settled.Average(month => month.Find(MetricId.AgriculturalReservoir)!.Value);
        var sustainability = Sustainability(campaign);

        Assert.Equal(new[] { 45d, 15d, 25d, 15d }, sustainability.Contributors.Select(item => item.Maximum));
        Assert.Equal("Low emissions per 100 output units", sustainability.Contributors[2].Name);
        Assert.Equal(Math.Round(Math.Clamp(1 - intensity / 4, 0, 1) * 25, 2), sustainability.Contributors[2].Points);
        Assert.Equal("Agricultural reservoir buffer", sustainability.Contributors[3].Name);
        Assert.Equal(Math.Round(reservoir / 1.5 * 15, 2), sustainability.Contributors[3].Points);

        byte[] save = CampaignSave.Write(campaign, TaxPolicy.Baseline);
        var loaded = CampaignSave.Read(save).Campaign;
        Assert.Equal(Campaign.EnvironmentalLegacyRulesVersion, save[4]);
        Assert.Equal(sustainability.Contributors.ToArray(), Sustainability(loaded).Contributors.ToArray());
        Assert.Equal(campaign.LegacyReport!.Score, loaded.LegacyReport!.Score);
    }

    [Theory]
    [InlineData(CampaignScenario.HarborRecovery, Campaign.EnvironmentalLegacyRulesVersion)]
    [InlineData(CampaignScenario.DebtTrap, Campaign.EnvironmentalLegacyRulesVersion)]
    [InlineData(CampaignScenario.GreenTransition, Campaign.IrrigationRulesVersion)]
    public void OtherScenariosAndOlderGreenTransitionSavesRetainTheirFiscalScore(CampaignScenario scenario, byte version)
    {
        var campaign = new Campaign(2025, version, options: new CampaignOptions(CampaignLength.Short, Scenario: scenario));
        Finish(campaign);
        var loaded = CampaignSave.Read(CampaignSave.Write(campaign, TaxPolicy.Baseline)).Campaign;

        Assert.Equal(version, loaded.RulesVersion);
        Assert.Equal(new[] { 75d, 25d }, Sustainability(loaded).Contributors.Select(item => item.Maximum));
        Assert.Equal(Sustainability(campaign).Contributors.ToArray(), Sustainability(loaded).Contributors.ToArray());
    }

    private static LegacyDimensionScore Sustainability(Campaign campaign) =>
        Assert.Single(campaign.LegacyReport!.Dimensions, item => item.Dimension == LegacyDimension.Sustainability);

    private static void Finish(Campaign campaign)
    {
        while (!campaign.Snapshot.IsComplete)
            campaign.EndMonth(TaxPolicy.Baseline);
        campaign.CompleteGovernment(campaign.GovernmentOptions[0].ChosenPartner);
    }
}

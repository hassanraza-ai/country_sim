using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class IrrigationInvestmentTests
{
    [Fact]
    public void IrrigationImprovesLaterWaterForecastsAndSurvivesReload()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var previous = new Campaign(2025, Campaign.GridReinforcementRulesVersion, options: options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var grants = campaign.Policies.Single(policy => policy.Title == "Drip irrigation grants");
        Assert.DoesNotContain(previous.Policies, policy => policy.Id == grants.Id);
        Assert.DoesNotContain(new Campaign(2025).Policies, policy => policy.Id == grants.Id);
        Assert.Equal(0.055m, campaign.PreviewIrrigationInvestment(grants.Id));

        campaign.EndMonth(baseline with { PolicyId = grants.Id });
        previous.EndMonth(baseline);
        Assert.Equal(previous.EconomySnapshot!.Water!.Used, campaign.EconomySnapshot!.Water!.Used);
        Assert.Equal(0.055m, campaign.EconomySnapshot.Water.ConservationNextMonth);
        var saved = CampaignSave.Write(campaign, baseline);
        var resumed = CampaignSave.Read(saved).Campaign;
        Assert.Equal(saved, CampaignSave.Write(resumed, baseline));

        var nextMonth = resumed.ForecastTrade(baseline).Economy.Water!;
        Assert.Equal(0.04725m, nextMonth.WaterPerUnit);
        Assert.Equal(0.0495m, nextMonth.ConservationNextMonth);
        var outlook = resumed.ForecastDrought();
        Assert.Equal(campaign.ForecastDrought().ToArray(), outlook.ToArray());
        Assert.True(outlook[0].DryClosingStock > previous.ForecastDrought()[0].DryClosingStock);
    }
}

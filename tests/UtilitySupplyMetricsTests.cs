using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class UtilitySupplyMetricsTests
{
    [Fact]
    public void ReportsUnservedDemandAndFuelSuppliersFromSettledTrade()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, Campaign.ReserveNewsRulesVersion, options: options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        bool hasSuppliers = false;
        bool hasShortage = false;
        while (!campaign.World.Calendar.IsComplete)
        {
            int month = campaign.World.Calendar.Month.Month;
            campaign.EndMonth(baseline with { PolicyId = month is 9 or 10 or 11 ? 42 : 0 });
            var economy = campaign.EconomySnapshot!;
            var utilities = economy.Sectors.Single(sector => sector.Id == "UTL");
            var imports = campaign.TradeSnapshot!.Flows.Where(flow => flow.SectorId == "UTL").Sum(flow => flow.MarketImportQuantity);
            var history = campaign.MetricHistory[^1];
            var unmet = history.Find(MetricId.UnmetUtilityDemand)!;
            var fuel = history.Find(MetricId.PowerFuelImports)!;
            Assert.Equal(Math.Max(0, utilities.Demand - utilities.MarketOutput - imports), unmet.Value, 6);
            Assert.Equal((double)economy.Power!.ImportedFuel, fuel.Value);
            Assert.Equal(unmet.Value, unmet.Contributors.Sum(item => item.Amount), 6);
            Assert.Equal(fuel.Value, fuel.Contributors.Sum(item => item.Amount), 6);
            hasShortage |= unmet.Value > 0;
            hasSuppliers |= fuel.Contributors.Length > 0;
        }
        Assert.True(hasShortage);

        // A prior wind-and-thermal campaign reaches shortages on its baseline path.
        var older = new Campaign(2025, Campaign.EnvironmentalNewsRulesVersion, options: options);
        while (!older.World.Calendar.IsComplete)
        {
            older.EndMonth(baseline);
            var fuel = older.MetricHistory[^1].Find(MetricId.PowerFuelImports)!;
            hasSuppliers |= fuel.Contributors.Any(item => item.Amount > 0);
            Assert.Equal(fuel.Value, fuel.Contributors.Sum(item => item.Amount), 6);
        }
        Assert.True(hasSuppliers);
        var reopened = CampaignSave.Read(CampaignSave.Write(campaign, baseline)).Campaign;
        Assert.Equal(campaign.MetricHistory.Select(month => month.Find(MetricId.UnmetUtilityDemand)?.Value).ToArray(),
            reopened.MetricHistory.Select(month => month.Find(MetricId.UnmetUtilityDemand)?.Value).ToArray());
    }
}

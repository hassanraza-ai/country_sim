using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class TradeTests
{
    [Fact]
    public void DomesticProductionAndBilateralTradeReconcile()
    {
        var campaign = new Campaign(2025);
        for (int month = 0; month < 12; month++)
        {
            var snapshot = campaign.EndMonth(TaxPolicy.Relief);
            var trade = Assert.IsType<TradeSnapshot>(campaign.TradeSnapshot);
            var sectors = campaign.EconomySnapshot!.Sectors;
            double unmet = 0;

            foreach (var sector in sectors)
            {
                var flows = trade.Flows.Where(flow => flow.SectorId == sector.Id).ToArray();
                double exports = flows.Sum(flow => flow.ExportQuantity);
                double imports = flows.Sum(flow => flow.ImportQuantity);
                Assert.InRange(exports, 0, Math.Max(0, sector.Output - sector.Demand) + 0.000002);
                Assert.InRange(imports, 0, Math.Max(0, sector.Demand - sector.Output) + 0.000002);
                unmet += Math.Max(0, sector.Demand - sector.Output - imports);
            }

            Assert.InRange(Math.Abs(unmet - trade.UnmetDomesticDemand), 0, 0.000005);
            Assert.Equal(trade.Flows.Sum(flow => flow.ExportValue), trade.Exports, 6);
            Assert.Equal(trade.Flows.Sum(flow => flow.ImportValue), trade.Imports, 6);
            Assert.Equal(trade.Flows.Sum(flow => flow.TariffRevenue), snapshot.LastReport!.TariffRevenue, 6);
        }
    }

    [Fact]
    public void LowerTariffsIncreaseAvailableImportsWhenSuppliersAreLimited()
    {
        var reduced = new Campaign(2025);
        var raised = new Campaign(2025);
        for (int month = 0; month < 12; month++)
        {
            reduced.EndMonth(new CampaignDecision(TaxPolicy.Relief, TariffPolicy.Reduced));
            raised.EndMonth(new CampaignDecision(TaxPolicy.Relief, TariffPolicy.Raised));
        }

        var reducedTrade = reduced.TradeSnapshot!;
        var raisedTrade = raised.TradeSnapshot!;
        Assert.True(reducedTrade.Imports > raisedTrade.Imports);
        Assert.True(reducedTrade.UnmetDomesticDemand < raisedTrade.UnmetDomesticDemand);
        Assert.True(reducedTrade.TariffRevenue < raisedTrade.TariffRevenue);
    }

    [Fact]
    public void TradeForecastUsesTheBudgetDecisionAndPreservesTheOpeningWorld()
    {
        var campaign = new Campaign(2025);
        var opening = campaign.World;
        var reduced = new CampaignDecision(TaxPolicy.Relief, TariffPolicy.Reduced);
        var raised = reduced with { Tariff = TariffPolicy.Raised };
        for (int turn = 0; turn < 6; turn++)
            campaign.EndMonth(reduced);
        var current = campaign.World;
        var lowDuty = campaign.ForecastTrade(reduced);
        var highDuty = campaign.ForecastTrade(raised);
        Assert.Same(current, campaign.World);
        Assert.NotSame(opening, campaign.World);
        Assert.Equal(campaign.ForecastBudget(reduced).ImportDuties, lowDuty.Trade.TariffRevenue);
        Assert.True(lowDuty.Trade.Imports > highDuty.Trade.Imports);
        Assert.True(lowDuty.Trade.UnmetDomesticDemand < highDuty.Trade.UnmetDomesticDemand);
        Assert.True(lowDuty.Economy.TotalDemand > 0);
    }

    [Fact]
    public void SaveRestoresTradeRoutesAndThePendingTariff()
    {
        var campaign = new Campaign(2025);
        campaign.EndMonth(new CampaignDecision(TaxPolicy.Relief, TariffPolicy.Raised));
        campaign.EndMonth(new CampaignDecision(TaxPolicy.Baseline, TariffPolicy.Reduced));

        var pending = new CampaignDecision(TaxPolicy.Increase, TariffPolicy.Raised);
        var loaded = CampaignSave.Read(CampaignSave.Write(campaign, pending));
        Assert.Equal(pending, loaded.PendingDecision);
        Assert.Equal(campaign.TradeSnapshot!.Flows.ToArray(), loaded.Campaign.TradeSnapshot!.Flows.ToArray());
        Assert.Equal(campaign.EndMonth(pending), loaded.Campaign.EndMonth(loaded.PendingDecision));
        Assert.Equal(campaign.TradeSnapshot!.Flows.ToArray(), loaded.Campaign.TradeSnapshot!.Flows.ToArray());
    }
}

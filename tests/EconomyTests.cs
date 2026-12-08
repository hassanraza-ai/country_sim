using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class EconomyTests
{
    [Fact]
    public void OutputAndEmploymentReconcileAcrossEightSectors()
    {
        var campaign = new Campaign(2025);

        for (int month = 0; month < 12; month++)
        {
            var snapshot = campaign.EndMonth(TaxPolicy.Relief);
            var economy = Assert.IsType<EconomySnapshot>(campaign.EconomySnapshot);
            Assert.Equal(8, economy.Sectors.Length);
            Assert.Equal(snapshot.MonthlyOutput, economy.Sectors.Sum(sector => sector.Output), 6);
            Assert.Equal(economy.EmploymentThousands, economy.Sectors.Sum(sector => sector.JobsThousands), 6);
            Assert.InRange(economy.UnemploymentRate, 0.035, 1);
            Assert.All(economy.Sectors, sector =>
            {
                double exports = campaign.TradeSnapshot!.Flows.Where(flow => flow.SectorId == sector.Id).Sum(flow => flow.ExportQuantity);
                Assert.InRange(sector.Output, 0, Math.Min(sector.Capacity, sector.Demand + exports) + 0.000002);
                Assert.True(sector.PriceIndex > 0);
            });
        }

        Assert.True(campaign.TradeSnapshot!.UnmetDomesticDemand > 0);
    }

    [Fact]
    public void TighterSupplyRaisesUtilityPrices()
    {
        var campaign = new Campaign(2025);
        for (int month = 0; month < 12; month++)
            campaign.EndMonth(TaxPolicy.Relief);

        var economy = campaign.EconomySnapshot!;
        var utilities = Assert.Single(economy.Sectors, sector => sector.Id == "UTL");
        var extraction = Assert.Single(economy.Sectors, sector => sector.Id == "EXT");

        Assert.True(utilities.Output < utilities.Demand);
        Assert.True(utilities.PriceIndex > extraction.PriceIndex);
        Assert.True(economy.ConsumerPriceIndex > 100);
    }

    [Fact]
    public void ResumingReproducesSectorJobsAndPrices()
    {
        var campaign = new Campaign(2025);
        for (int month = 0; month < 6; month++)
            campaign.EndMonth(TaxPolicy.Relief);

        var resumed = CampaignSave.Read(CampaignSave.Write(campaign, TaxPolicy.Increase)).Campaign;
        Assert.Equal(campaign.EconomySnapshot!.Sectors.ToArray(), resumed.EconomySnapshot!.Sectors.ToArray());
        campaign.EndMonth(TaxPolicy.Increase);
        resumed.EndMonth(TaxPolicy.Increase);
        Assert.Equal(campaign.EconomySnapshot!.Sectors.ToArray(), resumed.EconomySnapshot!.Sectors.ToArray());
        Assert.Equal(campaign.EconomySnapshot!.ConsumerPriceIndex, resumed.EconomySnapshot!.ConsumerPriceIndex);
    }
}

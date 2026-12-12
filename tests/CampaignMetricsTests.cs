using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class CampaignMetricsTests
{
    [Fact]
    public void TwelveMonthlyReadingsReconcileWithTheirContributors()
    {
        var campaign = new Campaign(2025);
        var opening = Assert.Single(campaign.MetricHistory);
        Assert.True(opening.IsOpening);
        Assert.Equal(6, opening.Readings.Length);
        Assert.Null(opening.Find(MetricId.Revenue));
        Assert.Null(opening.Find(MetricId.Inflation));
        Assert.All(opening.Readings, reading =>
        {
            Assert.Equal(MetricOrigin.OpeningScenario, reading.Provenance.Origin);
            Assert.Equal(MetricConfidence.AuthoredBaseline, reading.Provenance.Confidence);
        });

        for (int turn = 0; turn < 12; turn++)
        {
            var economyBefore = campaign.EconomySnapshot!;
            campaign.AdvanceMonth(new CampaignDecision((TaxPolicy)(turn % 3), (TariffPolicy)(turn % 3),
                turn == 3 ? ConflictOrder.Resupply : ConflictOrder.Hold));
            var after = campaign.World.PlayerCountry.Systems!;
            var metrics = campaign.MetricHistory[^1];
            Assert.Equal(new DateOnly(2025, turn + 1, 1), metrics.Month);
            Assert.False(metrics.IsOpening);
            Assert.Equal(10, metrics.Readings.Length);
            Assert.Null(metrics.Find(MetricId.DomesticUtilityCoverage));
            Assert.Null(metrics.Find(MetricId.NonExtractionOutputGrowth));
            Assert.Equal(after.MonthlyOutput, metrics.Find(MetricId.MonthlyOutput)!.Value);
            Assert.Equal(after.Economy!.EmploymentThousands, metrics.Find(MetricId.Employment)!.Value);
            Assert.Equal(after.Economy.UnemploymentRate * 100, metrics.Find(MetricId.Unemployment)!.Value);
            Assert.Equal(after.Economy.ConsumerPriceIndex, metrics.Find(MetricId.ConsumerPrices)!.Value);
            Assert.Equal(after.Economy.MonthlyInflation * 100, metrics.Find(MetricId.Inflation)!.Value);
            Assert.Equal(after.Politics!.NationalApproval, metrics.Find(MetricId.Approval)!.Value);
            Assert.Equal(after.LastReport!.Revenue, metrics.Find(MetricId.Revenue)!.Value);
            Assert.Equal(after.LastReport.Spending, metrics.Find(MetricId.Spending)!.Value);
            Assert.Equal(after.LastReport.BudgetBalance, metrics.Find(MetricId.BudgetBalance)!.Value);
            Assert.Equal(after.PublicDebt, metrics.Find(MetricId.PublicDebt)!.Value);
            Assert.Equal(MetricOwner.Economy, metrics.Find(MetricId.MonthlyOutput)!.Provenance.Owner);
            Assert.Equal(MetricOwner.Politics, metrics.Find(MetricId.Approval)!.Provenance.Owner);
            Assert.Equal(MetricOwner.Treasury, metrics.Find(MetricId.BudgetBalance)!.Provenance.Owner);

            int lastMonth = campaign.MetricHistory.Length - 2;
            foreach (var reading in metrics.Readings)
            {
                Assert.Equal(campaign.MetricHistory[lastMonth].Find(reading.Id)?.Value, reading.PreviousValue);
                double explained = reading.ExplainsLevel ? reading.Value : reading.Value - (reading.PreviousValue ?? 0);
                Assert.NotEmpty(reading.Contributors);
                Assert.Equal(metrics.Month, reading.Provenance.Month);
                Assert.Equal(campaign.RulesVersion, reading.Provenance.RulesVersion);
                Assert.Equal(MetricOrigin.SettledTurn, reading.Provenance.Origin);
                Assert.Equal(MetricConfidence.Reconciled, reading.Provenance.Confidence);
                Assert.InRange(Math.Abs(explained - reading.Contributors.Sum(item => item.Amount)), 0, 0.0002);
            }

            var output = metrics.Find(MetricId.MonthlyOutput)!;
            Assert.Equal(after.Economy.Sectors[0].Output - economyBefore.Sectors[0].Output, output.Contributors[0].Amount);
            Assert.Equal(after.LastReport.TaxDemandEffect * 100, metrics.DemandDrivers.Single(item => item.Name == "Income tax policy").Amount);
        }

        Assert.Equal(13, campaign.MetricHistory.Length);
    }

    [Fact]
    public void EmissionsIntensityUsesSettledPopulationAndOutputAndSurvivesReplay()
    {
        var campaign = new Campaign(2025, Campaign.EmissionsRulesVersion,
            options: new CampaignOptions(Scenario: CampaignScenario.GreenTransition));
        var decision = new CampaignDecision(TaxPolicy.Baseline);
        var previous = campaign.MetricHistory[0];
        Assert.Null(previous.Find(MetricId.EmissionsPerMillionResidents));
        Assert.Null(previous.Find(MetricId.EmissionsPerHundredOutputUnits));

        for (int turn = 0; turn < 3; turn++)
        {
            var country = campaign.AdvanceMonth(decision).PlayerCountry;
            var settled = campaign.MetricHistory[^1];
            double emissions = country.Systems!.Economy!.Emissions!.Total;
            AssertIntensity(MetricId.EmissionsPerMillionResidents, country.Population / 1_000_000d);
            AssertIntensity(MetricId.EmissionsPerHundredOutputUnits, country.Systems.MonthlyOutput / 100);

            void AssertIntensity(MetricId id, double denominator)
            {
                var reading = settled.Find(id)!;
                Assert.Equal(emissions / denominator, reading.Value, 6);
                Assert.Equal(previous.Find(id)?.Value, reading.PreviousValue);
                Assert.Equal(MetricOwner.Environment, reading.Provenance.Owner);
                Assert.Equal(MetricConfidence.Reconciled, reading.Provenance.Confidence);
                Assert.True(reading.ExplainsLevel);
                var sources = settled.Find(MetricId.MonthlyEmissions)!.Contributors;
                Assert.Equal(sources.Select(source => source with { Amount = source.Amount / denominator }),
                    reading.Contributors);
            }

            previous = settled;
        }

        byte[] file = CampaignSave.Write(campaign, decision);
        var restored = CampaignSave.Read(file);
        Assert.Equal(file, CampaignSave.Write(restored.Campaign, restored.PendingDecision));
        foreach (var id in new[] { MetricId.EmissionsPerMillionResidents, MetricId.EmissionsPerHundredOutputUnits })
        {
            Assert.Equal(campaign.MetricHistory.Select(month => month.Find(id)?.Value),
                restored.Campaign.MetricHistory.Select(month => month.Find(id)?.Value));
        }
    }

    [Fact]
    public void SavesRebuildHistoryIncludingAnEventResponseAndItsDelayedEffect()
    {
        var campaign = new Campaign(2025);
        campaign.AdvanceMonth(new CampaignDecision(TaxPolicy.Relief, TariffPolicy.Raised));
        var selectedEvent = Assert.Single(campaign.World.Events!.Inbox);
        campaign.AdvanceMonth(new CampaignDecision(TaxPolicy.Increase, TariffPolicy.Reduced,
            Event: new EventResponse(selectedEvent.InstanceId, 1)));
        campaign.AdvanceMonth(new CampaignDecision(TaxPolicy.Baseline));
        var pending = new CampaignDecision(TaxPolicy.Relief, TariffPolicy.Raised, ConflictOrder.Resupply);
        byte[] file = CampaignSave.Write(campaign, pending);
        var restored = CampaignSave.Read(file);

        Assert.Equal(file, CampaignSave.Write(restored.Campaign, restored.PendingDecision));
        Assert.Equal(4, restored.Campaign.MetricHistory.Length);
        for (int index = 0; index < campaign.MetricHistory.Length; index++)
        {
            var expected = campaign.MetricHistory[index];
            var actual = restored.Campaign.MetricHistory[index];
            Assert.Equal(expected.Month, actual.Month);
            Assert.Equal(expected.IsOpening, actual.IsOpening);
            Assert.Equal(expected.DemandDrivers.ToArray(), actual.DemandDrivers.ToArray());
            Assert.Equal(expected.Readings.Length, actual.Readings.Length);
            for (int metric = 0; metric < expected.Readings.Length; metric++)
            {
                var reading = expected.Readings[metric];
                Assert.Equal(reading.Contributors.ToArray(), actual.Readings[metric].Contributors.ToArray());
                Assert.Equal(reading, actual.Readings[metric] with { Contributors = reading.Contributors });
            }
        }
    }
}

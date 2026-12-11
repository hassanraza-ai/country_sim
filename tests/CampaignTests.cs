using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class CampaignTests
{
    [Fact]
    public void BudgetForecastUsesQueuedEffectsWithoutDrawingOrApplyingTheDemandShock()
    {
        var campaign = new Campaign(2025);
        var decision = new CampaignDecision(TaxPolicy.Increase, TariffPolicy.Raised, PolicyId: 1,
            Ministers: new MinisterialOrders(Finance: 1));
        byte[] saved = CampaignSave.Write(campaign, decision);
        var forecast = campaign.ForecastBudget(decision);
        Assert.Equal(forecast, new Campaign(2001).ForecastBudget(decision));
        Assert.Equal(forecast.Revenue, forecast.IncomeTax + forecast.ImportDuties, 6);
        Assert.Equal(forecast.Balance, forecast.Revenue - forecast.Spending.Total, 6);
        Assert.Equal(forecast.PublicDebt, campaign.Snapshot.PublicDebt - forecast.Balance, 6);
        Assert.Equal(forecast.Spending, campaign.PreviewSpending(decision));
        Assert.True(forecast.IncomeTax > campaign.ForecastBudget(decision with { Tax = TaxPolicy.Relief }).IncomeTax);
        Assert.Equal(saved, CampaignSave.Write(campaign, decision));

        var report = campaign.EndMonth(decision).LastReport!;
        Assert.NotEqual(0, report.DemandShock);
        Assert.Equal(forecast.Spending.Total, report.Spending);
        Assert.Equal(forecast.Spending.Program, report.PolicySpending);
        Assert.Equal(forecast.Spending.Ministerial, report.MinisterialSpending);
    }

    [Fact]
    public void CampaignResolvesExactlyTwelveMonths()
    {
        var campaign = new Campaign(2025);
        Assert.Equal(new DateOnly(2025, 1, 1), campaign.Snapshot.Month);
        Assert.Null(campaign.Snapshot.LastReport);

        for (int month = 1; month <= 12; month++)
        {
            Assert.False(campaign.Snapshot.IsComplete);
            var next = campaign.EndMonth(TaxPolicy.Baseline);
            Assert.Equal(month, next.MonthsResolved);
            Assert.Equal(new DateOnly(2025, month, 1), next.LastReport!.Month);
        }

        var completed = campaign.Snapshot;
        Assert.True(completed.IsComplete);
        Assert.Equal(new DateOnly(2026, 1, 1), completed.Month);
        Assert.Throws<InvalidOperationException>(() => campaign.EndMonth(TaxPolicy.Baseline));
        Assert.Same(completed, campaign.Snapshot);
    }

    [Fact]
    public void TaxReliefTradesRevenueForDemandUnderTheSameShock()
    {
        var relief = new Campaign(2025).EndMonth(TaxPolicy.Relief);
        var increase = new Campaign(2025).EndMonth(TaxPolicy.Increase);

        Assert.Equal(relief.LastReport!.DemandShock, increase.LastReport!.DemandShock);
        Assert.True(relief.MonthlyOutput > increase.MonthlyOutput);
        Assert.True(relief.LastReport.Revenue < increase.LastReport.Revenue);
        Assert.True(relief.PublicDebt > increase.PublicDebt);
    }

    [Fact]
    public void MonthlyReportAccountsForTheChangeInDebt()
    {
        var campaign = new Campaign(2025);
        var before = campaign.Snapshot;
        var after = campaign.EndMonth(TaxPolicy.Baseline);
        var report = after.LastReport!;

        Assert.Equal(report.Revenue - report.Spending, report.BudgetBalance, 6);
        Assert.Equal(before.PublicDebt - report.BudgetBalance, after.PublicDebt, 6);
        Assert.Equal(Math.Round(after.MonthlyOutput * report.TaxRate, 6) + report.TariffRevenue, report.Revenue, 6);
        Assert.Equal(0, before.MonthsResolved);
    }

    [Fact]
    public void SameSeedAndPoliciesReplayTheFullCampaign()
    {
        var first = new Campaign(2025);
        var replay = new Campaign(2025);
        var otherSeed = new Campaign(2026);

        for (int turn = 0; turn < 12; turn++)
        {
            var policy = (TaxPolicy)(turn % 3);
            Assert.Equal(first.EndMonth(policy), replay.EndMonth(policy));
        }

        Assert.NotEqual(new Campaign(2025).EndMonth(TaxPolicy.Baseline).LastReport!.DemandShock,
            otherSeed.EndMonth(TaxPolicy.Baseline).LastReport!.DemandShock);
    }

    [Fact]
    public void InvalidPolicyLeavesTheCampaignUnchanged()
    {
        var campaign = new Campaign(2025);
        var before = campaign.Snapshot;

        Assert.Throws<ArgumentOutOfRangeException>(() => campaign.EndMonth((TaxPolicy)99));
        Assert.Same(before, campaign.Snapshot);
    }

    [Fact]
    public void OutdatedDecisionsAreRejectedByPreviewSaveAndResolution()
    {
        var campaign = new Campaign(2025);
        var stale = new CampaignDecision(TaxPolicy.Baseline, Event: new EventResponse(999, 1));
        byte[] before = CampaignSave.Write(campaign, TaxPolicy.Baseline);

        Assert.Throws<ArgumentException>(() => campaign.PreviewSpending(stale));
        Assert.Throws<ArgumentException>(() => CampaignSave.Write(campaign, stale));
        Assert.Throws<ArgumentException>(() => campaign.EndMonth(stale));
        Assert.Equal(before, CampaignSave.Write(campaign, TaxPolicy.Baseline));
    }

    [Fact]
    public void SpendingPreviewMatchesTheSettledMonthWithoutChangingTheCampaign()
    {
        var campaign = new Campaign(2025);
        campaign.EndMonth(TaxPolicy.Baseline);
        var port = campaign.World.Events!.Inbox.Single(item => item.DefinitionId == 1);
        var decision = new CampaignDecision(TaxPolicy.Relief, Event: new EventResponse(port.InstanceId, 1),
            PolicyId: 1, Diplomacy: new DiplomaticOrder(new CountryId(2), DiplomaticAction.StateVisit));
        byte[] before = CampaignSave.Write(campaign, decision);
        var preview = campaign.PreviewSpending(decision);

        Assert.True(preview.Events > 0);
        Assert.True(preview.Program > 0);
        Assert.True(preview.Diplomacy > 0);
        Assert.Equal(before, CampaignSave.Write(campaign, decision));

        var report = campaign.EndMonth(decision).LastReport!;
        Assert.Equal(preview.Total, report.Spending);
        Assert.Equal(preview.Events, report.EventSpending);
        Assert.Equal(preview.Program, report.PolicySpending);
        Assert.Equal(preview.Diplomacy, report.DiplomaticSpending);

        campaign.EndMonth(TaxPolicy.Baseline);
        var resupply = new CampaignDecision(TaxPolicy.Baseline, Conflict: ConflictOrder.Resupply);
        preview = campaign.PreviewSpending(resupply);
        report = campaign.EndMonth(resupply).LastReport!;
        Assert.Equal(1.5, preview.Supplies);
        Assert.Equal(preview.Supplies, report.ConflictSpending);
        Assert.Equal(preview.Total, report.Spending);
    }

    [Theory]
    [InlineData(2024, 2, 29)]
    [InlineData(2025, 2, 28)]
    [InlineData(2025, 4, 30)]
    [InlineData(2025, 12, 31)]
    public void MonthlyCalendarKeepsTheSameCampaignEndAcrossTurns(int year, int month, int days)
    {
        var start = new DateOnly(year, month, 1);
        var opening = new CalendarSnapshot(start, 0, 2);
        Assert.Equal(new DateOnly(year, month, days), opening.LastDayOfMonth);

        var next = opening.Advance();
        Assert.Equal(start.AddMonths(1), next.Month);
        Assert.Equal(1, next.MonthsRemaining);
        Assert.Equal(opening.MonthAfterCampaign, next.MonthAfterCampaign);
        var complete = next.Advance();
        Assert.True(complete.IsComplete);
        Assert.Equal(complete.Month, complete.MonthAfterCampaign);
        Assert.Throws<InvalidOperationException>(() => complete.Advance());
    }
}

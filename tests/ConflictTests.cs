using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class ConflictTests
{
    [Fact]
    public void TheDisputeResolvesEachCalendarDayAndReportsActualLosses()
    {
        var campaign = AtDispute();
        var before = Theater(campaign);
        Assert.Equal(ConflictPhase.Pending, before.Phase);

        campaign.AdvanceMonth(new CampaignDecision(TaxPolicy.Baseline));
        var after = Theater(campaign);
        var report = Assert.IsType<ConflictReport>(after.LastReport);
        Assert.Equal(6, after.Units.Length);
        Assert.Equal(ConflictPhase.Active, after.Phase);
        Assert.Equal(30, report.DaysResolved);
        Assert.Equal(30, after.DaysElapsed);
        Assert.Equal(120, report.SupplyNeeded);
        Assert.Equal(104, report.SupplyDelivered);
        Assert.Equal(40, report.PressureLoss);
        Assert.Equal(16, report.ShortageLoss);
        Assert.Equal(report.PressureLoss + report.ShortageLoss,
            before.Units.Sum(unit => unit.Readiness) - after.Units.Sum(unit => unit.Readiness));
        Assert.True(after.Morale < before.Morale);
    }

    [Fact]
    public void ResupplyAvoidsShortageLossAndIsChargedToTheBudget()
    {
        var campaign = AtDispute();
        var before = campaign.Snapshot;
        campaign.AdvanceMonth(new CampaignDecision(TaxPolicy.Baseline, Conflict: ConflictOrder.Resupply));

        var theater = Theater(campaign);
        var report = theater.LastReport!;
        Assert.Equal(report.SupplyNeeded, report.SupplyDelivered);
        Assert.Equal(0, report.ShortageLoss);
        Assert.Equal(1.5, report.Cost);
        Assert.Equal(1.5, campaign.Snapshot.LastReport!.ConflictSpending);
        Assert.Equal(21.5, campaign.Snapshot.LastReport.Spending);
        Assert.Equal(before.PublicDebt - campaign.Snapshot.LastReport.BudgetBalance, campaign.Snapshot.PublicDebt, 6);
    }

    [Fact]
    public void SavedPendingCeasefireEndsTheDisputeWithoutAnotherDayOfLosses()
    {
        var campaign = AtDispute();
        campaign.AdvanceMonth(new CampaignDecision(TaxPolicy.Baseline));
        var before = Theater(campaign);
        var offer = new CampaignDecision(TaxPolicy.Baseline, Conflict: ConflictOrder.SeekCeasefire);
        var saved = CampaignSave.Read(CampaignSave.Write(campaign, offer));
        Assert.Equal(offer, saved.PendingDecision);
        Assert.Equal(before.Units.ToArray(), Theater(saved.Campaign).Units.ToArray());

        saved.Campaign.AdvanceMonth(saved.PendingDecision);
        var after = Theater(saved.Campaign);
        Assert.Equal(ConflictPhase.Settled, after.Phase);
        Assert.Equal(SettlementTerms.MutualWithdrawal, after.Settlement);
        Assert.Equal(before.DaysElapsed, after.DaysElapsed);
        Assert.Equal(before.Units.ToArray(), after.Units.ToArray());
        campaign.AdvanceMonth(offer);
        Assert.Equal(CampaignSave.Write(campaign, offer), CampaignSave.Write(saved.Campaign, offer));
    }

    [Fact]
    public void DisputeHasABoundedDurationWithoutPlayerNegotiation()
    {
        var campaign = AtDispute();
        for (int month = 0; month < 3; month++)
            campaign.AdvanceMonth(new CampaignDecision(TaxPolicy.Baseline, Conflict: ConflictOrder.Resupply));

        var theater = Theater(campaign);
        Assert.Equal(75, theater.DaysElapsed);
        Assert.Equal(ConflictPhase.Settled, theater.Phase);
        Assert.Equal(SettlementTerms.MonitoredTruce, theater.Settlement);
        campaign.AdvanceMonth(new CampaignDecision(TaxPolicy.Baseline));
        Assert.Same(theater, Theater(campaign));
        Assert.Equal(0, campaign.Snapshot.LastReport!.ConflictSpending);
    }

    private static Campaign AtDispute()
    {
        var campaign = new Campaign(2025);
        for (int month = 0; month < 3; month++)
            campaign.EndMonth(TaxPolicy.Baseline);
        return campaign;
    }

    private static ConflictSnapshot Theater(Campaign campaign) => campaign.World.PlayerCountry.Systems!.Conflict!;
}

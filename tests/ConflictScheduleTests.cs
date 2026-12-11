using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class ConflictScheduleTests
{
    private static readonly CampaignDecision Baseline = new(TaxPolicy.Baseline);

    [Fact]
    public void ABookedCeasefireResolvesOnItsDayAndSurvivesReplay()
    {
        var campaign = new Campaign(2025);
        var date = new DateOnly(2025, 4, 15);
        campaign.ScheduleConflictOrder(date, ConflictOrder.SeekCeasefire);
        var opening = CampaignSave.Read(CampaignSave.Write(campaign, Baseline));
        Assert.Equal(new ScheduledConflictOrder(date, ConflictOrder.SeekCeasefire),
            opening.Campaign.ConflictOrderBookedFor(date));
        for (int month = 0; month < 3; month++)
        {
            Assert.Equal(default(GovernanceCost), campaign.PreviewGovernance(Baseline)!.Supplies);
            campaign.EndMonth(Baseline);
            opening.Campaign.EndMonth(opening.PendingDecision);
        }

        Assert.Equal(new GovernanceCost(1, 1), campaign.PreviewGovernance(Baseline)!.Supplies);
        var saved = CampaignSave.Write(campaign, Baseline);
        var due = CampaignSave.Read(saved);
        Assert.Equal(Campaign.CurrentRulesVersion, saved[4]);
        Assert.Equal(saved, CampaignSave.Write(opening.Campaign, Baseline));
        campaign.EndMonth(Baseline);
        due.Campaign.EndMonth(due.PendingDecision);
        var theater = Theater(campaign);
        Assert.Equal(14, theater.LastReport!.DaysResolved);
        Assert.Equal(SettlementTerms.MutualWithdrawal, theater.Settlement);
        Assert.Equal(new ScheduledConflictResult(new(date, ConflictOrder.SeekCeasefire), true), theater.LastReport.ScheduledOrder);
        Assert.Empty(campaign.World.ConflictSchedule);
        byte[] settled = CampaignSave.Write(campaign, Baseline);
        Assert.Equal(settled, CampaignSave.Write(due.Campaign, Baseline));
        campaign.EndMonth(Baseline);
        var may = CampaignSave.Read(CampaignSave.Write(campaign, Baseline));
        Assert.Equal(theater.LastReport, Theater(may.Campaign).LastReport);
    }

    [Fact]
    public void LateResupplyOnlyAffectsTheRemainingDays()
    {
        var campaign = new Campaign(2025);
        campaign.ScheduleConflictOrder(new(2025, 4, 20), ConflictOrder.Resupply);
        for (int month = 0; month < 3; month++)
            campaign.EndMonth(Baseline);

        var costs = campaign.PreviewSpending(Baseline);
        Assert.Equal(1.5, costs.Supplies);
        Assert.Equal(new GovernanceCost(0, 3), campaign.PreviewGovernance(Baseline)!.Supplies);
        var overBudget = Baseline with { PolicyId = 1, Ministers = new(Finance: 1) };
        Assert.Throws<GovernanceBudgetException>(() => campaign.EndMonth(overBudget));
        Assert.Equal(new DateOnly(2025, 4, 1), campaign.World.Calendar.Month);
        Assert.Equal(costs.Total, campaign.EndMonth(Baseline).LastReport!.Spending);
        Assert.InRange(Theater(campaign).LastReport!.SupplyDelivered, 105, 119);
        Assert.True(Theater(campaign).LastReport!.ScheduledOrder!.Applied);
    }

    [Fact]
    public void APactSkipsTheDatedOrderAndClearsFutureBookings()
    {
        var campaign = new Campaign(2025);
        var eastmark = new CountryId(3);
        var aid = new DiplomaticOrder(eastmark, DiplomaticAction.Aid);
        var pact = new DiplomaticOrder(eastmark, DiplomaticAction.Summit, AgreementKind.NonAggression);
        campaign.ScheduleConflictOrder(new(2025, 4, 20), ConflictOrder.Resupply);
        campaign.ScheduleConflictOrder(new(2025, 5, 10), ConflictOrder.SeekCeasefire);
        campaign.EndMonth(Baseline with { Diplomacy = aid });
        campaign.EndMonth(Baseline with { Diplomacy = aid });
        Assert.Null(campaign.PreviewDiplomacy(pact).RefusalReason);
        campaign.EndMonth(Baseline with { Diplomacy = pact });

        Assert.Equal(default(GovernanceCost), campaign.PreviewGovernance(Baseline)!.Supplies);
        Assert.False(campaign.PreviewScheduledConflictOrder(ConflictOrder.Hold)!.Applied);
        Assert.Equal(0, campaign.PreviewSpending(Baseline).Supplies);
        campaign.EndMonth(Baseline);
        Assert.Equal(SettlementTerms.MonitoredTruce, Theater(campaign).Settlement);
        Assert.False(Theater(campaign).LastReport!.ScheduledOrder!.Applied);
        Assert.Empty(campaign.World.ConflictSchedule);
        Assert.Empty(campaign.ConflictBookingDates());
    }

    [Fact]
    public void ABookingCanBeReplacedCancelledOrOverridden()
    {
        var campaign = new Campaign(2025);
        Assert.Throws<ArgumentOutOfRangeException>(() => campaign.ScheduleConflictOrder(new(2025, 3, 31), ConflictOrder.Resupply));
        Assert.Throws<ArgumentOutOfRangeException>(() => campaign.ScheduleConflictOrder(new(2025, 7, 1), ConflictOrder.Resupply));
        Assert.Throws<ArgumentOutOfRangeException>(() => campaign.ScheduleConflictOrder(new(2025, 4, 2), ConflictOrder.Hold));
        campaign.ScheduleConflictOrder(new(2025, 4, 14), ConflictOrder.Resupply);
        campaign.ScheduleConflictOrder(new(2025, 4, 15), ConflictOrder.SeekCeasefire);
        Assert.Equal(new DateOnly(2025, 4, 15), Assert.Single(campaign.World.ConflictSchedule).Date);
        campaign.CancelScheduledConflictOrder(new(2025, 4, 1));
        Assert.Empty(campaign.World.ConflictSchedule);
        campaign.ScheduleConflictOrder(new(2025, 4, 15), ConflictOrder.SeekCeasefire);
        for (int month = 0; month < 3; month++)
            campaign.EndMonth(Baseline);
        campaign.EndMonth(Baseline with { Conflict = ConflictOrder.Resupply });
        Assert.Null(Theater(campaign).LastReport!.ScheduledOrder);
        Assert.Equal(30, Theater(campaign).LastReport!.DaysResolved);
        Assert.Empty(campaign.World.ConflictSchedule);
    }

    [Fact]
    public void VersionEighteenSavesKeepImmediateOrders()
    {
        var campaign = new Campaign(2025, Campaign.DiplomaticScheduleRulesVersion);
        for (int month = 0; month < 3; month++)
            campaign.EndMonth(Baseline);
        var immediate = Baseline with { Conflict = ConflictOrder.Resupply };
        var file = CampaignSave.Write(campaign, immediate);
        var loaded = CampaignSave.Read(file);
        Assert.Equal(18, file[4]);
        Assert.Empty(loaded.Campaign.ConflictBookingDates());
        Assert.Equal(file, CampaignSave.Write(loaded.Campaign, loaded.PendingDecision));
        loaded.Campaign.EndMonth(loaded.PendingDecision);
        Assert.Equal(120, Theater(loaded.Campaign).LastReport!.SupplyDelivered);
    }

    private static ConflictSnapshot Theater(Campaign campaign) => campaign.World.PlayerCountry.Systems!.Conflict!;
}

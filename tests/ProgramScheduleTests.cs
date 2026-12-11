using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class ProgramScheduleTests
{
    private static readonly CampaignDecision NoExtraOrders = new(TaxPolicy.Baseline);

    [Fact]
    public void ScheduledProgramAppliesOnItsDueMonthAndSurvivesReload()
    {
        var campaign = new Campaign(2025);
        var february = new DateOnly(2025, 2, 1);
        campaign.ScheduleProgram(february, 1);
        Assert.Null(campaign.ProgramDue);
        Assert.Equal(0, campaign.PreviewSpending(NoExtraOrders).Program);

        var saved = CampaignSave.Read(CampaignSave.Write(campaign, NoExtraOrders));
        Assert.Equal(0, saved.Campaign.EndMonth(saved.PendingDecision).LastReport!.PolicyId);
        Assert.Equal(1, saved.Campaign.ProgramDue!.Id);
        Assert.Equal(new GovernanceCost(3, 4), saved.Campaign.PreviewGovernance(NoExtraOrders)!.Program);
        Assert.Equal(0.41, saved.Campaign.PreviewSpending(NoExtraOrders).Program);

        var beforeTurn = CampaignSave.Read(CampaignSave.Write(saved.Campaign, NoExtraOrders));
        var report = beforeTurn.Campaign.EndMonth(beforeTurn.PendingDecision).LastReport!;
        Assert.Equal(1, report.PolicyId);
        Assert.Equal(0.41, report.PolicySpending);
        Assert.Equal(4, beforeTurn.Campaign.World.Governance!.LastCapacityUsed);
        Assert.Empty(beforeTurn.Campaign.World.ProgramSchedule);
        var settled = CampaignSave.Read(CampaignSave.Write(beforeTurn.Campaign, NoExtraOrders));
        Assert.Equal(report, settled.Campaign.Snapshot.LastReport);
    }

    [Fact]
    public void BookingsCanBeReplacedCancelledOrOverridden()
    {
        var campaign = new Campaign(2025);
        var february = new DateOnly(2025, 2, 1);
        var march = february.AddMonths(1);
        campaign.ScheduleProgram(march, 1);
        campaign.ScheduleProgram(february, 2);
        campaign.ScheduleProgram(february, 3);
        Assert.Equal<ScheduledProgram>([new(february, 3), new(march, 1)], campaign.World.ProgramSchedule);
        campaign.EndMonth(NoExtraOrders);
        Assert.Equal(4, campaign.EndMonth(NoExtraOrders with { PolicyId = 4 }).LastReport!.PolicyId);

        Assert.Equal(1, campaign.ProgramDue!.Id);
        campaign.CancelScheduledProgram(march);
        Assert.Null(campaign.ProgramDue);
        Assert.Equal(0, campaign.EndMonth(NoExtraOrders).LastReport!.PolicyId);
    }

    [Fact]
    public void ABookingThatBecomesUnaffordableStillAllowsASaveAndRevision()
    {
        var campaign = new Campaign(2025);
        var march = new DateOnly(2025, 3, 1);
        campaign.ScheduleProgram(march, 1);
        var expensive = NoExtraOrders with
        {
            PolicyId = 1,
            Diplomacy = new DiplomaticOrder(new CountryId(2), DiplomaticAction.Aid),
        };
        campaign.EndMonth(expensive);
        campaign.EndMonth(expensive);

        var checkpoint = CampaignSave.Read(CampaignSave.Write(campaign, NoExtraOrders));
        Assert.Equal(1, checkpoint.Campaign.ProgramDue!.Id);
        Assert.Throws<GovernanceBudgetException>(() => checkpoint.Campaign.EndMonth(checkpoint.PendingDecision));
        Assert.Equal(march, checkpoint.Campaign.World.Calendar.Month);
        checkpoint.Campaign.CancelScheduledProgram(march);
        Assert.Equal(0, checkpoint.Campaign.EndMonth(checkpoint.PendingDecision).LastReport!.PolicyId);
    }

    [Fact]
    public void BookingChecksCalendarAndPreservesOlderSaveRules()
    {
        var campaign = new Campaign(2025);
        var openingMonth = campaign.World.Calendar.Month;
        Assert.Throws<ArgumentOutOfRangeException>(() => campaign.ScheduleProgram(openingMonth, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => campaign.ScheduleProgram(openingMonth.AddMonths(1).AddDays(1), 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => campaign.ScheduleProgram(campaign.World.Calendar.MonthAfterCampaign, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => campaign.ScheduleProgram(openingMonth.AddMonths(1), 0));
        Assert.Empty(campaign.World.ProgramSchedule);

        var earlier = new Campaign(2025, Campaign.GovernanceRulesVersion);
        var file = CampaignSave.Write(earlier, NoExtraOrders);
        var loaded = CampaignSave.Read(file).Campaign;
        Assert.Equal(15, file[4]);
        Assert.False(loaded.SupportsProgramSchedule);
        Assert.Null(loaded.ProgramDue);
        Assert.Equal(file, CampaignSave.Write(loaded, NoExtraOrders));
    }
}

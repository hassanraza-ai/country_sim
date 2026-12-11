using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class DiplomaticScheduleTests
{
    private static readonly CountryId Northshore = new(2);
    private static readonly CampaignDecision Baseline = new(TaxPolicy.Baseline);
    private static readonly DateOnly February = new(2025, 2, 1);

    [Fact]
    public void ABookingUsesTheDueMonthsBudgetsAndReplaysAsAnExecutedOrder()
    {
        var campaign = new Campaign(2025);
        var order = new DiplomaticOrder(Northshore, DiplomaticAction.StateVisit);
        campaign.ScheduleDiplomacy(February, order);

        Assert.Null(campaign.DiplomaticOrderDue);
        Assert.Equal(0, campaign.PreviewSpending(Baseline).Diplomacy);
        var checkpoint = CampaignSave.Write(campaign, Baseline);
        var loaded = CampaignSave.Read(checkpoint);
        Assert.Equal(Campaign.CurrentRulesVersion, checkpoint[4]);
        Assert.Equal(new ScheduledDiplomaticOrder(February, order), loaded.Campaign.GetScheduledDiplomacy(February));

        campaign.EndMonth(Baseline);
        loaded.Campaign.EndMonth(loaded.PendingDecision);
        Assert.Equal(order, campaign.DiplomaticOrderDue);
        Assert.Equal(new GovernanceCost(1, 1), campaign.PreviewGovernance(Baseline)!.Diplomacy);
        var preview = campaign.PreviewSpending(Baseline);
        Assert.Equal(0.18, preview.Diplomacy);
        Assert.Equal(preview.Total, campaign.EndMonth(Baseline).LastReport!.Spending);
        loaded.Campaign.EndMonth(loaded.PendingDecision);
        Assert.Equal(order, campaign.World.Diplomacy!.LastDispatch!.Order);
        Assert.Equal(February, campaign.World.Diplomacy.LastDispatch.Month);
        Assert.Empty(campaign.World.DiplomaticSchedule);
        var settled = CampaignSave.Write(campaign, Baseline);
        Assert.Equal(settled, CampaignSave.Write(loaded.Campaign, Baseline));
        Assert.Equal(campaign.World.Diplomacy.LastDispatch, CampaignSave.Read(settled).Campaign.World.Diplomacy!.LastDispatch);
    }

    [Fact]
    public void BookedTreatiesUseTheRelationsInForceOnTheirDueDate()
    {
        var campaign = new Campaign(2025);
        var treaty = new DiplomaticOrder(Northshore, DiplomaticAction.Summit, AgreementKind.Trade);
        Assert.NotNull(campaign.PreviewDiplomacy(treaty).RefusalReason);
        Assert.Null(campaign.DiplomacyBookingBlockedReason(February, treaty));
        campaign.ScheduleDiplomacy(February, treaty);
        campaign.EndMonth(Baseline with { Diplomacy = new(Northshore, DiplomaticAction.StateVisit) });

        Assert.Null(campaign.PreviewDiplomacy(treaty).RefusalReason);
        campaign.EndMonth(Baseline);
        var agreement = Assert.Single(campaign.World.Diplomacy!.Agreements);
        Assert.Equal(AgreementKind.Trade, agreement.Kind);
        Assert.Equal(February.AddMonths(1), agreement.Starts);
    }

    [Fact]
    public void InvalidatedOrdersSurviveACheckpointAndCanBeReplacedOrCancelled()
    {
        var campaign = new Campaign(2025);
        var sanction = new DiplomaticOrder(Northshore, DiplomaticAction.Sanctions);
        var visit = new DiplomaticOrder(Northshore, DiplomaticAction.StateVisit);
        campaign.ScheduleDiplomacy(February, visit);
        campaign.ScheduleDiplomacy(February, sanction);
        Assert.Equal(sanction, Assert.Single(campaign.World.DiplomaticSchedule).Order);
        campaign.EndMonth(Baseline with { Diplomacy = sanction });

        var file = CampaignSave.Write(campaign, Baseline);
        var loaded = CampaignSave.Read(file).Campaign;
        var before = loaded.World;
        Assert.Equal(sanction, loaded.DiplomaticOrderDue);
        Assert.Contains("Sanctions are already in force", Assert.Throws<ScheduledDiplomacyException>(
            () => loaded.PreviewSpending(Baseline)).Message);
        Assert.Throws<ScheduledDiplomacyException>(() => loaded.EndMonth(Baseline));
        Assert.Same(before, loaded.World);

        loaded.EndMonth(Baseline with { Diplomacy = visit });
        Assert.Equal(visit, loaded.World.Diplomacy!.LastDispatch!.Order);
        Assert.Empty(loaded.World.DiplomaticSchedule);
        campaign.CancelScheduledDiplomacy(February);
        Assert.Null(campaign.DiplomaticOrderDue);
        Assert.Equal(0, campaign.EndMonth(Baseline).LastReport!.DiplomaticSpending);
    }

    [Fact]
    public void ABookingSharesCapacityAndHonorsCalendarLimits()
    {
        var campaign = new Campaign(2025);
        var summit = new DiplomaticOrder(Northshore, DiplomaticAction.Summit);
        Assert.Throws<ArgumentException>(() => campaign.ScheduleDiplomacy(campaign.World.Calendar.Month, summit));
        Assert.Throws<ArgumentException>(() => campaign.ScheduleDiplomacy(new(2025, 12, 1),
            summit with { Agreement = AgreementKind.Trade }));
        Assert.Throws<ArgumentException>(() => campaign.ScheduleDiplomacy(February,
            summit with { Agreement = AgreementKind.NonAggression }));

        campaign.ScheduleDiplomacy(new(2025, 4, 1), summit);
        for (int turn = 0; turn < 3; turn++)
            campaign.EndMonth(Baseline);

        var overloaded = Baseline with { PolicyId = 1, Conflict = ConflictOrder.Resupply };
        Assert.Equal(9, campaign.PreviewGovernance(overloaded)!.Total.AdministrativeCapacity);
        Assert.Throws<GovernanceBudgetException>(() => CampaignSave.Write(campaign, overloaded));
        Assert.Throws<GovernanceBudgetException>(() => campaign.EndMonth(overloaded));
    }

    [Fact]
    public void VersionSeventeenSavesKeepTheirPreviousDiplomacyRules()
    {
        var earlier = new Campaign(2025, Campaign.CabinetRulesVersion);
        var visit = new DiplomaticOrder(Northshore, DiplomaticAction.StateVisit);
        earlier.EndMonth(Baseline with { Diplomacy = visit });
        var file = CampaignSave.Write(earlier, Baseline);
        var loaded = CampaignSave.Read(file).Campaign;
        Assert.Equal(17, file[4]);
        Assert.False(loaded.SupportsDiplomaticSchedule);
        Assert.Throws<ArgumentException>(() => loaded.ScheduleDiplomacy(February.AddMonths(1), visit));
        Assert.Equal(file, CampaignSave.Write(loaded, Baseline));
    }
}

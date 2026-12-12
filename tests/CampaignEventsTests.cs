using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class CampaignEventsTests
{
    [Fact]
    public void HeraldReportsBatteryReleasesAndRestoresTheEdition()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var prior = new Campaign(2025, Campaign.GrainReserveRulesVersion, options: options);
        int charging = campaign.Policies.Single(program => program.Title == "Charge grid batteries").Id;
        int standard = campaign.Policies.Single(program => program.Title == "Thermal emissions standard").Id;

        for (int month = 1; month <= 9; month++)
        {
            int program = month is 7 or 8 ? charging : month == 9 ? standard : 0;
            var decision = new CampaignDecision(TaxPolicy.Baseline, PolicyId: program);
            campaign.EndMonth(decision);
            prior.EndMonth(decision);
        }

        Assert.True(campaign.EconomySnapshot!.Power!.Storage!.Discharged > 0);
        var article = Assert.Single(campaign.World.Events!.Newspaper[^1].Entries,
            entry => entry.Headline == "Grid batteries cover part of the power shortfall");
        Assert.Contains("Stored wind supplied", article.Detail);
        Assert.DoesNotContain(prior.World.Events!.Newspaper[^1].Entries, entry => entry.Headline == article.Headline);
        var saved = CampaignSave.Read(CampaignSave.Write(campaign, TaxPolicy.Baseline)).Campaign;
        Assert.Contains(article, saved.World.Events!.Newspaper[^1].Entries);
    }

    [Fact]
    public void HeraldReportsSettledDroughtAndRecovery()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var updated = new Campaign(2025, options);
        var previous = new Campaign(2025, Campaign.FuelPriorityRulesVersion, options: options);
        for (int month = 1; month <= 9; month++)
        {
            updated.EndMonth(TaxPolicy.Baseline);
            previous.EndMonth(TaxPolicy.Baseline);
        }

        var editions = updated.World.Events!.Newspaper;
        var summer = Assert.Single(editions[6].Entries, entry => entry.Headline == "Dry spell limits farm output");
        Assert.Contains("Reservoir recharge", summer.Detail);
        Assert.Contains("food demand", summer.Detail);
        var autumn = Assert.Single(editions[8].Entries, entry => entry.Headline == "Rainfall recovery lifts reservoir recharge");
        Assert.Equal(NewsKind.Economy, autumn.Kind);
        Assert.DoesNotContain(previous.World.Events!.Newspaper[6].Entries, entry => entry.Headline == summer.Headline);

        var save = CampaignSave.Read(CampaignSave.Write(updated, TaxPolicy.Baseline));
        Assert.Contains(autumn, save.Campaign.World.Events!.Newspaper[^1].Entries);
    }

    [Fact]
    public void ResolvesSpecificChoiceAndAppliesScheduledEffectAfterLoad()
    {
        var campaign = new Campaign(2025);
        campaign.EndMonth(TaxPolicy.Baseline);

        var opening = campaign.World.Events!;
        var queued = Assert.Single(opening.Inbox);
        var response = new CampaignDecision(TaxPolicy.Baseline, Event: new EventResponse(queued.InstanceId, 1));
        var queuedSave = CampaignSave.Read(CampaignSave.Write(campaign, response));
        Assert.Equal(response, queuedSave.PendingDecision);
        Assert.Contains(opening.Newspaper[0].Entries, entry => entry.Headline == "Export orders return to Port Lydora");

        campaign.AdvanceMonth(response);
        Assert.Equal(0.8, campaign.Snapshot.LastReport!.EventSpending);
        Assert.Equal(0, campaign.Snapshot.LastReport.EventDemandEffect);
        Assert.DoesNotContain(campaign.World.Events!.Inbox, item => item.InstanceId == queued.InstanceId);
        Assert.Single(opening.Inbox);
        Assert.Equal(new DateOnly(2025, 3, 1), Assert.Single(campaign.World.Events.ScheduledEffects).Due);

        var restored = CampaignSave.Read(CampaignSave.Write(campaign, TaxPolicy.Baseline)).Campaign;
        var march = campaign.EndMonth(TaxPolicy.Baseline);
        Assert.Equal(march, restored.EndMonth(TaxPolicy.Baseline));
        Assert.Equal(0.006, march.LastReport!.EventDemandEffect);
        Assert.Contains(restored.World.Events!.Newspaper[^1].Entries, entry => entry.Headline == "Port clears delayed shipments");
        Assert.Empty(restored.World.Events.ScheduledEffects);
        Assert.Equal(0, restored.EndMonth(TaxPolicy.Baseline).LastReport!.EventDemandEffect);
    }

    [Fact]
    public void InboxPersistsUntilAChoiceAndCooldownSuppressesRepeatTriggers()
    {
        var campaign = new Campaign(2025);
        campaign.EndMonth(TaxPolicy.Baseline);
        var port = Assert.Single(campaign.World.Events!.Inbox);
        campaign.EndMonth(TaxPolicy.Baseline);
        Assert.Contains(port, campaign.World.Events!.Inbox);

        campaign.AdvanceMonth(new CampaignDecision(TaxPolicy.Baseline, Event: new EventResponse(port.InstanceId, 2)));
        Assert.Equal(-0.002, campaign.Snapshot.LastReport!.EventDemandEffect);
        Assert.Equal(new DateOnly(2027, 3, 1), Assert.Single(campaign.World.Events!.Cooldowns).AvailableFrom);
        while (!campaign.Snapshot.IsComplete)
        {
            campaign.EndMonth(TaxPolicy.Baseline);
            Assert.DoesNotContain(campaign.World.Events!.Inbox, item => item.DefinitionId == port.DefinitionId);
        }
    }

    [Fact]
    public void InvalidChoiceDoesNotPublishAnyPartOfTheTurn()
    {
        var campaign = new Campaign(2025);
        campaign.EndMonth(TaxPolicy.Baseline);
        var before = campaign.World;
        var port = Assert.Single(before.Events!.Inbox);
        var invalid = new CampaignDecision(TaxPolicy.Baseline, Event: new EventResponse(port.InstanceId, 99));
        Assert.Throws<ArgumentException>(() => campaign.AdvanceMonth(invalid));
        Assert.Throws<ArgumentException>(() => CampaignSave.Write(campaign, invalid));
        Assert.Same(before, campaign.World);
    }

    [Fact]
    public void EventStateAndNewspaperAreDeterministic()
    {
        var campaign = new Campaign(2025);
        var repeat = new Campaign(2025);
        for (int month = 0; month < 12; month++)
        {
            campaign.EndMonth(TaxPolicy.Relief);
            repeat.EndMonth(TaxPolicy.Relief);
        }

        Assert.Equal(CampaignSave.Write(campaign, TaxPolicy.Baseline), CampaignSave.Write(repeat, TaxPolicy.Baseline));
        Assert.Contains(campaign.World.Events!.Inbox, item => item.DefinitionId == 3);
    }

    [Fact]
    public void FollowUpValidationAccountsForTimeSpentInEarlierBranches()
    {
        EventDefinition[] chain =
        [
            Event(1, EventTrigger.ScheduledBriefing, 1, 3, 2),
            Event(2, EventTrigger.FollowUp, 3, 2, 3),
            Event(3, EventTrigger.FollowUp, 4, 0, 0),
        ];
        var error = Assert.Throws<InvalidDataException>(() => new CampaignEvents(chain, duration: 8));
        Assert.Contains("from event 2 to 3 on turn 8", error.Message);
        Assert.Equal(3, new CampaignEvents(chain, duration: 9).Definitions.Length);

        static EventDefinition Event(int id, EventTrigger trigger, int earliest, int delay, int followUp) => new(
            id, $"Briefing {id}", "Monthly message", trigger, earliest, 0, 12,
            [new(1, "Respond", [new(delay, 0, 0, "Response reported", followUp)]),
             new(2, "Wait", [new(0, 0, 0, "Decision postponed")])]);
    }

}

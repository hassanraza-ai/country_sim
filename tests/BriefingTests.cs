using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class BriefingTests
{
    [Fact]
    public void BriefingContentIncludesTenPlayableCrisesAndACompleteGuide()
    {
        var campaign = new Campaign(2025);
        var pack = Assert.IsType<HarborBriefings>(campaign.Briefings);
        Assert.Equal(40, campaign.EventDefinitions.Length);
        Assert.Equal(10, pack.Characters.Length);
        Assert.Equal(20, pack.Hints.Length);
        Assert.Equal(59, pack.Glossary.Length);
        foreach (var term in new[] { "Debt risk premium", "Primary balance", "Tax compliance", "Core inflation",
                     "Industrial inventories", "Real wages", "Policy rate", "Bank deposits", "Lending limit" })
            Assert.Contains(pack.Glossary, entry => entry.Term == term);
        Assert.Equal(10, pack.Crises.Length);
        Assert.All(pack.Crises, crisis =>
        {
            Assert.Equal(crisis.Event, campaign.GetEventDefinition(crisis.Event.Id));
            Assert.Equal(2, crisis.Event.Options.Length);
            Assert.Equal(2, crisis.Event.Options.Select(option =>
                (option.Effects.Sum(effect => effect.Spending), option.Effects.Sum(effect => effect.DemandGrowth))).Distinct().Count());
            Assert.False(string.IsNullOrWhiteSpace(pack.Character(crisis.CharacterId).Biography));
        });
        Assert.Equal("Start with the monthly accounts", pack.AdviceFor(campaign.World)[0].Title);
    }

    [Fact]
    public void DirectorPacesUrgentDecisionsAndRestoresAnActiveCrisis()
    {
        var campaign = new Campaign(2025);
        var raised = new List<DateOnly>();
        int? previous = null;
        while (!campaign.Snapshot.IsComplete)
        {
            var active = campaign.World.Events!.Inbox.Where(item => item.DefinitionId > 30).ToArray();
            Assert.True(active.Length <= 1);
            var pending = active.FirstOrDefault();
            if (pending is not null && pending.InstanceId != previous)
            {
                raised.Add(pending.RaisedIn);
                previous = pending.InstanceId;
                var order = new CampaignDecision(TaxPolicy.Relief, Event: new EventResponse(pending.InstanceId, 1));
                byte[] file = CampaignSave.Write(campaign, order);
                var restored = CampaignSave.Read(file);
                Assert.Equal(order, restored.PendingDecision);
                Assert.Equal(pending.RaisedIn, restored.Campaign.World.Events!.LastCrisisMonth);
                Assert.Equal(file, CampaignSave.Write(restored.Campaign, restored.PendingDecision));
                campaign = restored.Campaign;
                campaign.EndMonth(restored.PendingDecision);
                var response = campaign.World.Events!.Newspaper[^1].Entries;
                Assert.Contains(response, item => item.Kind == NewsKind.Response && item.CharacterId is not null);
            }
            else
            {
                var ordinary = campaign.World.Events!.Inbox.FirstOrDefault();
                EventResponse? response = ordinary is null ? null : new EventResponse(ordinary.InstanceId, 2);
                campaign.EndMonth(new CampaignDecision(TaxPolicy.Relief, Event: response));
            }
        }

        Assert.True(raised.Count >= 2);
        for (int index = 1; index < raised.Count; index++)
            Assert.True(raised[index] >= raised[index - 1].AddMonths(campaign.Briefings!.MinimumCrisisGap));
        Assert.Equal(12, campaign.World.Events!.Newspaper.Length);
        Assert.Contains(campaign.World.Events.Newspaper.SelectMany(edition => edition.Entries), item => item.Kind == NewsKind.Crisis);
        Assert.Contains(campaign.World.Events.Newspaper[^1].Entries, item => item.Kind == NewsKind.Election);
        var selected = campaign.GovernmentOptions[0];
        campaign.CompleteGovernment(selected.ChosenPartner);
        var story = Assert.Single(campaign.World.Events!.Newspaper[^1].Entries, item => item.Kind == NewsKind.Handover);
        Assert.Contains(selected.LeadParty, campaign.Briefings!.FormatNews(story));
    }

    [Fact]
    public void UnresolvedCrisisStaysInInboxWithoutPilingOn()
    {
        var campaign = new Campaign(2025);
        while (!campaign.Snapshot.IsComplete)
            campaign.EndMonth(TaxPolicy.Relief);

        var crisis = Assert.Single(campaign.World.Events!.Inbox, item => item.DefinitionId > 30);
        Assert.Equal(crisis.RaisedIn, campaign.World.Events.LastCrisisMonth);
        Assert.Single(campaign.World.Events.Newspaper.SelectMany(edition => edition.Entries),
            item => item.Kind == NewsKind.Crisis);
    }
}

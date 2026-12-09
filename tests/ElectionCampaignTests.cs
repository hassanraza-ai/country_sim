using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class ElectionCampaignTests
{
    [Fact]
    public void OutreachUsesLimitedCreditsAndChangesTheCertifiedVote()
    {
        var campaign = new Campaign(2025);
        var noOutreach = new Campaign(2025);
        var rally = new CampaignDecision(TaxPolicy.Baseline, Outreach: CampaignAction.JobsRally);
        Assert.False(campaign.CanCampaign);
        Assert.Throws<ArgumentException>(() => campaign.EndMonth(rally));
        Assert.Throws<ArgumentException>(() => CampaignSave.Write(campaign, rally));
        Assert.Throws<InvalidOperationException>(() => campaign.CompleteGovernment(0));
        for (int month = 0; month < 9; month++)
        {
            campaign.EndMonth(TaxPolicy.Baseline);
            noOutreach.EndMonth(TaxPolicy.Baseline);
        }

        Assert.True(campaign.CanCampaign);
        Assert.Equal(5, campaign.CampaignCredits);
        Assert.Equal(3, campaign.CampaignActions.Length);
        var restored = CampaignSave.Read(CampaignSave.Write(campaign, rally));
        Assert.Equal(rally, restored.PendingDecision);
        campaign = restored.Campaign;
        campaign.EndMonth(restored.PendingDecision);
        Assert.Equal(3, campaign.CampaignCredits);
        campaign.EndMonth(new CampaignDecision(TaxPolicy.Baseline, Outreach: CampaignAction.ServicesPledge));
        Assert.Equal(0, campaign.CampaignCredits);
        var before = campaign.World;
        Assert.Throws<ArgumentException>(() => campaign.EndMonth(rally));
        Assert.Same(before, campaign.World);
        campaign.EndMonth(TaxPolicy.Baseline);
        for (int month = 0; month < 3; month++)
            noOutreach.EndMonth(TaxPolicy.Baseline);

        var result = campaign.PoliticsSnapshot!.Election!;
        var control = noOutreach.PoliticsSnapshot!.Election!;
        Assert.Equal(noOutreach.PoliticsSnapshot.NationalApproval, campaign.PoliticsSnapshot.NationalApproval);
        Assert.True(result.Parties[0].VoteShare > control.Parties[0].VoteShare);
        Assert.True(result.Parties[0].Seats > control.Parties[0].Seats);
        Assert.Equal(100, result.Parties.Sum(party => party.Seats));
        var reopened = CampaignSave.Read(CampaignSave.Write(campaign, TaxPolicy.Baseline)).Campaign;
        Assert.Equal(0, reopened.CampaignCredits);
        Assert.Equal(result.Parties.ToArray(), reopened.PoliticsSnapshot!.Election!.Parties.ToArray());
        Assert.Null(reopened.World.Government);
    }

    [Fact]
    public void HungParliamentAllowsCoalitionOrOppositionAndPersistsTheHandover()
    {
        var campaign = new Campaign(2025);
        while (!campaign.Snapshot.IsComplete)
            campaign.EndMonth(TaxPolicy.Baseline);

        var election = campaign.PoliticsSnapshot!.Election!;
        Assert.Null(election.Majority);
        var coalitions = campaign.GovernmentOptions.Where(option => option.Outcome == GovernmentOutcome.Coalition).ToArray();
        Assert.Equal(2, coalitions.Length);
        byte[] beforeHandover = CampaignSave.Write(campaign, TaxPolicy.Baseline);
        Assert.Throws<ArgumentOutOfRangeException>(() => campaign.CompleteGovernment(99));
        Assert.Null(campaign.World.Government);

        foreach (var deal in coalitions)
        {
            var forming = CampaignSave.Read(beforeHandover).Campaign;
            Assert.True(deal.Seats >= election.MajoritySeats);
            Assert.Equal(election.Parties[0].Seats + election.Parties[deal.ChosenPartner].Seats, deal.Seats);
            Assert.False(string.IsNullOrWhiteSpace(deal.Commitment));
            Assert.Equal(deal, forming.CompleteGovernment(deal.ChosenPartner).Government);
            Assert.Throws<InvalidOperationException>(() => forming.CompleteGovernment(0));
            var reopened = CampaignSave.Read(CampaignSave.Write(forming, TaxPolicy.Baseline)).Campaign;
            Assert.Equal(deal, reopened.World.Government);
            Assert.Equal(campaign.Snapshot, reopened.Snapshot);
            Assert.Equal(13, reopened.MetricHistory.Length);
        }
        Assert.NotEqual(coalitions[0].Commitment, coalitions[1].Commitment);

        var handover = campaign.CompleteGovernment(0).Government!;
        Assert.Equal(GovernmentOutcome.Opposition, handover.Outcome);
        Assert.NotEqual(election.Parties[0].Name, handover.LeadParty);
        Assert.Equal(election.Parties.Skip(1).Sum(party => party.Seats), handover.Seats);
    }
}

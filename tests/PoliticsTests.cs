using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class PoliticsTests
{
    [Fact]
    public void TaxAndBudgetChangesAffectConstituenciesDifferently()
    {
        var campaign = new Campaign(2025);
        campaign.EndMonth(TaxPolicy.Relief);

        var groups = campaign.PoliticsSnapshot!.Groups;
        Assert.Equal(6, groups.Length);
        var business = Assert.Single(groups, group => group.Id == "FIRM");
        var publicService = Assert.Single(groups, group => group.Id == "PUB");
        Assert.True(business.TaxEffect > 0);
        Assert.True(publicService.TaxEffect < 0);
        Assert.True(publicService.BudgetEffect < business.BudgetEffect);
        Assert.All(groups, group => Assert.InRange(group.Approval, 0, 100));
    }

    [Fact]
    public void ElectionAllocatesEverySeatAndSurvivesSaveAndLoad()
    {
        var campaign = new Campaign(2025);
        for (int month = 0; month < 11; month++)
        {
            campaign.EndMonth(TaxPolicy.Baseline);
            Assert.Null(campaign.PoliticsSnapshot!.Election);
        }

        campaign.EndMonth(TaxPolicy.Relief);
        var politics = campaign.PoliticsSnapshot!;
        var election = Assert.IsType<ElectionResult>(politics.Election);
        Assert.Equal(3, election.Parties.Length);
        Assert.Equal(100, election.Parties.Sum(party => party.Seats));
        Assert.Equal(1, election.Parties.Sum(party => party.VoteShare), 5);
        Assert.Equal(51, election.MajoritySeats);

        var resumed = CampaignSave.Read(CampaignSave.Write(campaign, TaxPolicy.Baseline)).Campaign.PoliticsSnapshot!;
        Assert.Equal(politics.Groups.ToArray(), resumed.Groups.ToArray());
        Assert.Equal(election.Parties.ToArray(), resumed.Election!.Parties.ToArray());
    }

    [Fact]
    public void AFullYearOfChoicesChangesTheFinalVote()
    {
        var relief = new Campaign(2025);
        var increase = new Campaign(2025);
        for (int month = 0; month < 12; month++)
        {
            relief.EndMonth(TaxPolicy.Relief);
            increase.EndMonth(TaxPolicy.Increase);
        }

        double reliefVote = relief.PoliticsSnapshot!.Election!.Parties[0].VoteShare;
        double increaseVote = increase.PoliticsSnapshot!.Election!.Parties[0].VoteShare;
        Assert.True(Math.Abs(reliefVote - increaseVote) > 0.01);
    }
}

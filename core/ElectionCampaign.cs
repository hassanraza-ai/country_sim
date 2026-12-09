using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum CampaignAction
{
    None,
    JobsRally,
    BudgetDebate,
    ServicesPledge,
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record CampaignActionDefinition(
    CampaignAction Id, string Name, string Description, int Cost, ImmutableDictionary<string, double> GroupPoints);

public enum GovernmentOutcome
{
    Majority,
    Coalition,
    Opposition,
    Caretaker,
}

public sealed record GovernmentTransition(
    int ChosenPartner, GovernmentOutcome Outcome, string LeadParty, string? Partner, int Seats, string? Commitment);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record ElectionRules(
    int Version, int CampaignMonths, int Credits, double OppositionPoints,
    ImmutableArray<CampaignActionDefinition> Actions, ImmutableArray<string> PartnerCommitments)
{
    public static ElectionRules V1 { get; } = Load();

    private static ElectionRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.HarborRecovery.Election.V1.json", ScenarioJsonContext.Default.ElectionRules);
        var scenario = Scenario.HarborRecovery;
        var groups = scenario.Politics.Groups.Select(group => group.Id).ToHashSet();
        if (rules.Version != 1 || rules.CampaignMonths is < 1 or > 3 || rules.Credits <= 0 ||
            rules.OppositionPoints is < 0 or > 20 || rules.Actions.IsDefaultOrEmpty ||
            !rules.Actions.Select(action => action.Id).Order().SequenceEqual(Enum.GetValues<CampaignAction>().Skip(1)) ||
            rules.Actions.Any(action => string.IsNullOrWhiteSpace(action.Name) || string.IsNullOrWhiteSpace(action.Description) ||
                action.Cost <= 0 || action.Cost > rules.Credits || action.GroupPoints is null ||
                !groups.SetEquals(action.GroupPoints.Keys) || action.GroupPoints.Values.Any(points => Math.Abs(points) > 10)) ||
            rules.PartnerCommitments.IsDefault || rules.PartnerCommitments.Length != scenario.Politics.Parties.Length - 1 ||
            rules.PartnerCommitments.Any(string.IsNullOrWhiteSpace))
            throw new InvalidDataException("The Harbor Recovery election rules are invalid.");

        return rules;
    }

    public ImmutableArray<GovernmentTransition> Outcomes(ElectionResult election)
    {
        var parties = election.Parties;
        var incumbent = parties[0];
        if (election.Majority is { } majority)
        {
            var outcome = majority == incumbent ? GovernmentOutcome.Majority : GovernmentOutcome.Opposition;
            return [new(0, outcome, majority.Name, null, majority.Seats, null)];
        }

        var offers = ImmutableArray.CreateBuilder<GovernmentTransition>();
        for (int index = 1; index < parties.Length; index++)
        {
            var partner = parties[index];
            int seats = incumbent.Seats + partner.Seats;
            if (partner.Seats > 0 && seats >= election.MajoritySeats)
                offers.Add(new(index, GovernmentOutcome.Coalition, incumbent.Name, partner.Name, seats, PartnerCommitments[index - 1]));
        }

        // Harbor Recovery has two opposition parties. The larger partner receives the premiership.
        var challengers = parties.Skip(1).OrderByDescending(party => party.Seats).ThenByDescending(party => party.VoteShare).ToArray();
        int oppositionSeats = challengers.Sum(party => party.Seats);
        offers.Add(oppositionSeats >= election.MajoritySeats
            ? new(0, GovernmentOutcome.Opposition, challengers[0].Name, challengers[1].Name, oppositionSeats, null)
            : new(0, GovernmentOutcome.Caretaker, incumbent.Name, null, incumbent.Seats, null));
        return offers.ToImmutable();
    }
}

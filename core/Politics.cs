using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

internal sealed record PoliticsDefinition(int LegislatureSeats, string[] Parties, VoterGroupDefinition[] Groups);

internal sealed record VoterGroupDefinition(
    string Id,
    string Name,
    double Weight,
    double OpeningApproval,
    double JobsSensitivity,
    double PriceSensitivity,
    double BudgetSensitivity,
    double TaxSensitivity,
    double ReformAffinity);

public sealed record GroupApproval(
    string Id, string Name, double Approval, double JobsEffect, double PricesEffect, double BudgetEffect, double TaxEffect);

public sealed record PartyResult(string Name, double VoteShare, int Seats);

public sealed record ElectionResult(ImmutableArray<PartyResult> Parties, int MajoritySeats)
{
    [JsonIgnore]
    public PartyResult? Majority => Parties.SingleOrDefault(party => party.Seats >= MajoritySeats);
}

public sealed record PoliticsSnapshot(ImmutableArray<GroupApproval> Groups, double NationalApproval, ElectionResult? Election);

internal static class Politics
{
    public static PoliticsSnapshot Open(PoliticsDefinition definition) => Summarize(
        definition,
        definition.Groups.Select(group => new GroupApproval(group.Id, group.Name, group.OpeningApproval, 0, 0, 0, 0)).ToArray(),
        electionDue: false);

    public static PoliticsSnapshot Resolve(
        Scenario scenario,
        PoliticsSnapshot previous,
        EconomySnapshot before,
        EconomySnapshot after,
        MonthlyReport report,
        bool electionDue)
    {
        var definition = scenario.Politics;
        double jobsChange = (before.UnemploymentRate - after.UnemploymentRate) * 100;
        double expectedInflation = scenario.Economy.MonthlyPriceTrend * scenario.Economy.PriceAdjustmentSpeed;
        double priceChange = (expectedInflation - after.MonthlyInflation) * 100;
        double budgetBalance = report.BudgetBalance / report.Spending;
        double restructuringLoss = report.Financing?.ApprovalLoss ?? 0;
        double taxChange = (scenario.DefaultTaxRate - report.TaxRate) * 100;

        var groups = new GroupApproval[definition.Groups.Length];
        for (int index = 0; index < groups.Length; index++)
        {
            VoterGroupDefinition group = definition.Groups[index];
            double jobs = Round(jobsChange * group.JobsSensitivity);
            double prices = Round(priceChange * group.PriceSensitivity);
            double budget = Round(budgetBalance * group.BudgetSensitivity);
            double tax = Round(taxChange * group.TaxSensitivity);
            double approval = Round(Math.Clamp(previous.Groups[index].Approval + jobs + prices + budget + tax - restructuringLoss, 0, 100));
            groups[index] = new GroupApproval(group.Id, group.Name, approval, jobs, prices, budget, tax);
        }

        return Summarize(definition, groups, electionDue);
    }

    private static PoliticsSnapshot Summarize(
        PoliticsDefinition definition, GroupApproval[] groups, bool electionDue)
    {
        double support = 0;
        double reformSupport = 0;
        double totalWeight = 0;
        for (int index = 0; index < groups.Length; index++)
        {
            var group = definition.Groups[index];
            double incumbentSupport = groups[index].Approval / 100 * group.Weight;
            support += incumbentSupport;
            reformSupport += (group.Weight - incumbentSupport) * group.ReformAffinity;
            totalWeight += group.Weight;
        }

        double nationalApproval = Round(support / totalWeight * 100);
        double[] voteShares = [support / totalWeight, reformSupport / totalWeight, (totalWeight - support - reformSupport) / totalWeight];
        var election = electionDue ? AllocateSeats(definition, voteShares) : null;
        return new PoliticsSnapshot(groups.ToImmutableArray(), nationalApproval, election);
    }

    public static ElectionResult HoldContestedElection(PoliticsDefinition definition, ImmutableArray<GroupApproval> groups,
        ElectionRules rules, IEnumerable<CampaignAction> decisions)
    {
        var actions = decisions.Where(action => action != CampaignAction.None)
            .Select(action => rules.Actions.Single(item => item.Id == action)).ToArray();
        var votes = new double[definition.Parties.Length];
        double electorate = definition.Groups.Sum(group => group.Weight);
        for (int index = 0; index < groups.Length; index++)
        {
            var group = definition.Groups[index];
            double campaignPoints = actions.Sum(action => action.GroupPoints[group.Id]);
            double incumbent = Math.Clamp(groups[index].Approval + campaignPoints - rules.OppositionPoints, 0, 100) / 100;
            double opposition = 1 - incumbent;
            double weight = group.Weight / electorate;
            votes[0] += incumbent * weight;
            votes[1] += opposition * group.ReformAffinity * weight;
            votes[2] += opposition * (1 - group.ReformAffinity) * weight;
        }

        return AllocateSeats(definition, votes);
    }

    private static ElectionResult AllocateSeats(PoliticsDefinition definition, double[] voteShares)
    {
        double[] quotas = voteShares.Select(share => share * definition.LegislatureSeats).ToArray();
        int[] seats = quotas.Select(quota => (int)quota).ToArray();
        int remaining = definition.LegislatureSeats - seats.Sum();

        // Award leftover seats by largest remainder. Party order breaks exact ties.
        foreach (int party in Enumerable.Range(0, seats.Length).OrderByDescending(index => quotas[index] - seats[index]).Take(remaining))
            seats[party]++;

        var parties = new PartyResult[seats.Length];
        for (int index = 0; index < parties.Length; index++)
            parties[index] = new PartyResult(definition.Parties[index], Round(voteShares[index]), seats[index]);

        return new ElectionResult(parties.ToImmutableArray(), definition.LegislatureSeats / 2 + 1);
    }

    private static double Round(double value) => Math.Round(value, 6, MidpointRounding.ToEven);
}

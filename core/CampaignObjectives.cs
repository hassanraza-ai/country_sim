using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum CampaignObjectiveId { OutputGrowth, BalancedMonths, FormGovernment, NoBorrowing, UtilityCoverage, Diversification }

public enum CampaignObjectiveStatus { InProgress, Met, Missed }

public sealed record CampaignObjective(
    CampaignObjectiveId Id, double Value, double Target, CampaignObjectiveStatus Status);

public sealed record CampaignOutcome(ImmutableArray<CampaignObjective> Objectives, GovernmentTransition Government);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record CampaignObjectiveRules(int Version, double OutputGrowthTarget, int BalancedMonthsTarget)
{
    public static CampaignObjectiveRules V1 { get; } = Load();

    public ImmutableArray<CampaignObjective> Evaluate(Campaign campaign)
    {
        var debtTrap = campaign.Options.Scenario == CampaignScenario.DebtTrap ? DebtTrapRules.V1 : null;
        if (campaign.Options.Scenario == CampaignScenario.GreenTransition)
            return EvaluateGreenTransition(campaign);

        var opening = campaign.MetricHistory[0];
        var current = campaign.MetricHistory[^1];
        double growth = (current.Find(MetricId.MonthlyOutput)!.Value / opening.Find(MetricId.MonthlyOutput)!.Value - 1) * 100;
        int balancedMonths = campaign.MetricHistory.Count(month => month.Find(MetricId.BudgetBalance) is { Value: >= 0 });
        bool governs = campaign.World.Government?.Outcome is GovernmentOutcome.Majority or GovernmentOutcome.Coalition;
        var results = ImmutableArray.Create(
            Progress(CampaignObjectiveId.OutputGrowth, Math.Round(growth, 6), debtTrap?.OutputGrowthTarget ?? OutputGrowthTarget,
                campaign.Snapshot.IsComplete),
            Progress(CampaignObjectiveId.BalancedMonths, balancedMonths, debtTrap?.BalancedMonthsTarget ?? BalancedMonthsTarget,
                campaign.Snapshot.IsComplete),
            Progress(CampaignObjectiveId.FormGovernment, governs ? 1 : 0, 1, campaign.World.Government is not null));
        if (debtTrap is not null || campaign.Options.Challenge == CampaignChallenge.NoBorrowing)
        {
            double debt = current.Find(MetricId.PublicDebt)!.Value;
            double ceiling = opening.Find(MetricId.PublicDebt)!.Value;
            var status = debt <= ceiling ? CampaignObjectiveStatus.Met : campaign.Snapshot.IsComplete
                ? CampaignObjectiveStatus.Missed : CampaignObjectiveStatus.InProgress;
            results = results.Add(new(CampaignObjectiveId.NoBorrowing, debt, ceiling, status));
        }
        return results;
    }

    private static ImmutableArray<CampaignObjective> EvaluateGreenTransition(Campaign campaign)
    {
        var rules = GreenTransitionRules.V1;
        var economy = campaign.EconomySnapshot!;
        var utilities = economy.Sectors.Single(sector => sector.Id == GreenTransitionRules.Utilities);
        double domesticCoverage = Math.Min(1, utilities.Output / utilities.Demand);
        var extraction = economy.Sectors.Single(sector => sector.Id == GreenTransitionRules.Extraction);
        double startingOutput = Scenario.HarborRecovery.Economy.Sectors.Where(sector => sector.Id != GreenTransitionRules.Extraction)
            .Sum(sector => sector.OpeningOutput);
        double diversifiedGrowth = ((economy.Output - extraction.Output) / startingOutput - 1) * 100;
        bool governs = campaign.World.Government?.Outcome is GovernmentOutcome.Majority or GovernmentOutcome.Coalition;
        return
        [
            Progress(CampaignObjectiveId.UtilityCoverage, Math.Round(domesticCoverage * 100, 6),
                rules.MinimumUtilityCoverage * 100, campaign.Snapshot.IsComplete),
            Progress(CampaignObjectiveId.Diversification, Math.Round(diversifiedGrowth, 6),
                rules.NonExtractionGrowthTarget, campaign.Snapshot.IsComplete),
            Progress(CampaignObjectiveId.FormGovernment, governs ? 1 : 0, 1, campaign.World.Government is not null),
        ];
    }

    private static CampaignObjective Progress(CampaignObjectiveId id, double value, double target, bool closed) =>
        new(id, value, target, value >= target ? CampaignObjectiveStatus.Met :
            closed ? CampaignObjectiveStatus.Missed : CampaignObjectiveStatus.InProgress);

    private static CampaignObjectiveRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.HarborRecovery.Objectives.V1.json", ScenarioJsonContext.Default.CampaignObjectiveRules);
        if (rules.Version != 1 || !double.IsFinite(rules.OutputGrowthTarget) || rules.OutputGrowthTarget <= 0 ||
            rules.BalancedMonthsTarget is < 1 or > 6)
            throw new InvalidDataException("The Harbor Recovery objectives are invalid.");
        return rules;
    }
}

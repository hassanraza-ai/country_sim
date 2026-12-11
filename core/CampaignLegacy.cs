using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum LegacyDimension { Prosperity, Freedom, Security, Influence, Culture, Sustainability }

public sealed record LegacyContributor(string Name, double Points, double Maximum);

public sealed record LegacyDimensionScore(LegacyDimension Dimension, double Score, ImmutableArray<LegacyContributor> Contributors);

public sealed record CampaignLegacyReport(
    double Score, string Grade, double BaseScore, double DifficultyMultiplier, double ObjectiveBonus,
    ImmutableArray<LegacyDimensionScore> Dimensions);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record CampaignLegacyRules(
    int Version, double OutputGrowthPointsPerPercent, double UnemploymentForZeroPoints,
    double DebtToAnnualOutputForZeroPoints, int CulturalExchangesForFullCredit,
    double EasyMultiplier, double HardMultiplier, double ObjectiveBonus)
{
    public static CampaignLegacyRules V1 { get; } = Load();

    public CampaignLegacyReport Evaluate(Campaign campaign, CampaignOutcome outcome)
    {
        var closing = campaign.MetricHistory[^1];
        var election = campaign.PoliticsSnapshot!.Election!;
        var theater = campaign.World.PlayerCountry.Systems!.Conflict!;
        var diplomacy = campaign.World.Diplomacy!;
        var agreements = diplomacy.Agreements.Where(agreement => agreement.Starts <= closing.Month &&
            (agreement.Expires is null || agreement.Expires > closing.Month)).ToArray();
        double unemployment = closing.Find(MetricId.Unemployment)!.Value;
        double openingOutput = campaign.MetricHistory[0].Find(MetricId.MonthlyOutput)!.Value;
        double outputGrowth = Math.Round((closing.Find(MetricId.MonthlyOutput)!.Value / openingOutput - 1) * 100, 6);
        int balancedMonths = campaign.MetricHistory.Count(month => month.Find(MetricId.BudgetBalance) is { Value: >= 0 });
        double debtRatio = campaign.Snapshot.PublicDebt / (campaign.Snapshot.MonthlyOutput * 12);
        double representedVote = election.Parties.Where(party => party.Seats > 0).Sum(party => party.VoteShare);
        double averageReadiness = theater.Units.Average(unit => unit.Readiness);
        int partnersWithAgreement = diplomacy.Relations.Count(relation =>
            agreements.Any(agreement => agreement.Partner is null || agreement.Partner == relation.Partner));
        int exchanges = campaign.ResolvedDecisions.Count(decision => decision.Diplomacy?.Action == DiplomaticAction.CulturalExchange);
        int culturalPartners = agreements.Count(agreement => agreement.Kind == AgreementKind.Cultural);
        double averageRelation = diplomacy.Relations.Average(relation => relation.Relation);

        var dimensions = ImmutableArray.Create(
            Dimension(LegacyDimension.Prosperity,
                Points("Monthly output growth", 0.5 + outputGrowth * OutputGrowthPointsPerPercent / 50, 50),
                Points("Employment", 1 - unemployment / UnemploymentForZeroPoints, 50)),
            Dimension(LegacyDimension.Freedom,
                Points("Votes represented in the legislature", representedVote, 50),
                Points("Completed civilian handover", 1, 50)),
            Dimension(LegacyDimension.Security,
                Points("West Ridge settlement", theater.Phase == ConflictPhase.Settled ? 1 : 0, 50),
                Points("West Ridge readiness", averageReadiness / 100, 50)),
            Dimension(LegacyDimension.Influence,
                Points("Average bilateral relations", (averageRelation + 100) / 200, 50),
                Points("Partners covered by active agreements", (double)partnersWithAgreement / diplomacy.Relations.Length, 50)),
            Dimension(LegacyDimension.Culture,
                Points("Completed cultural exchanges", (double)exchanges / CulturalExchangesForFullCredit, 50),
                Points("Partners with active cultural agreements", (double)culturalPartners / diplomacy.Relations.Length, 50)),
            Dimension(LegacyDimension.Sustainability,
                Points("Debt relative to annualized output", 1 - debtRatio / DebtToAnnualOutputForZeroPoints, 75),
                Points("Balanced monthly accounts", (double)balancedMonths /
                    campaign.Snapshot.DurationMonths, 25)));

        double multiplier = campaign.Options.Difficulty switch
        {
            CampaignDifficulty.Easy => EasyMultiplier,
            CampaignDifficulty.Hard => HardMultiplier,
            _ => 1,
        };
        double baseScore = Math.Round(dimensions.Average(dimension => dimension.Score), 2);
        double bonus = outcome.Objectives.Count(objective => objective.Status == CampaignObjectiveStatus.Met) * ObjectiveBonus;
        double score = Math.Round(Math.Clamp(baseScore * multiplier + bonus, 0, 100), 2);
        return new(score, Grade(score), baseScore, multiplier, bonus, dimensions);
    }

    private static LegacyDimensionScore Dimension(LegacyDimension dimension, params LegacyContributor[] contributors) =>
        new(dimension, Math.Round(contributors.Sum(contributor => contributor.Points), 2), [.. contributors]);

    private static LegacyContributor Points(string name, double fraction, double maximum) =>
        new(name, Math.Round(Math.Clamp(fraction, 0, 1) * maximum, 2), maximum);

    private static string Grade(double score) => score switch
    {
        >= 95 => "Civilization Changer",
        >= 85 => "Great Power",
        >= 70 => "Prosperous",
        >= 50 => "Stable",
        >= 30 => "Fragile",
        _ => "Failing State",
    };

    private static CampaignLegacyRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.HarborRecovery.Legacy.V1.json", ScenarioJsonContext.Default.CampaignLegacyRules);
        if (rules.Version != 1 || !Positive(rules.OutputGrowthPointsPerPercent) ||
            !Positive(rules.UnemploymentForZeroPoints) || !Positive(rules.DebtToAnnualOutputForZeroPoints) ||
            rules.CulturalExchangesForFullCredit <= 0 || !Positive(rules.EasyMultiplier) || rules.EasyMultiplier > 1 ||
            !double.IsFinite(rules.HardMultiplier) || rules.HardMultiplier < 1 || !Positive(rules.ObjectiveBonus))
            throw new InvalidDataException("The Harbor Recovery legacy rules are invalid.");
        return rules;
    }

    private static bool Positive(double value) => double.IsFinite(value) && value > 0;
}

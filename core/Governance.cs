using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record GovernanceSnapshot(
    int PoliticalCapital, int LastCapitalSpent, int LastCapitalRecovered, int LastCapacityUsed);

public readonly record struct GovernanceCost(int PoliticalCapital, int AdministrativeCapacity)
{
    public static GovernanceCost operator +(GovernanceCost left, GovernanceCost right) => new(
        left.PoliticalCapital + right.PoliticalCapital,
        left.AdministrativeCapacity + right.AdministrativeCapacity);
}

public sealed record GovernancePreview(
    int PoliticalCapital, int PoliticalCapitalCap, int AdministrativeCapacity,
    GovernanceCost Program, GovernanceCost Diplomacy, GovernanceCost Supplies, GovernanceCost Ministers = default)
{
    public GovernanceCost Total => Program + Diplomacy + Supplies + Ministers;

    public string? BlockedReason
    {
        get
        {
            var cost = Total;
            var shortages = new List<string>();
            if (cost.PoliticalCapital > PoliticalCapital)
                shortages.Add($"Political capital needed {cost.PoliticalCapital}, available {PoliticalCapital}.");
            if (cost.AdministrativeCapacity > AdministrativeCapacity)
                shortages.Add($"Administrative capacity needed {cost.AdministrativeCapacity}, available {AdministrativeCapacity}.");
            return shortages.Count == 0 ? null : string.Join(" ", shortages);
        }
    }
}

public sealed class GovernanceBudgetException(string message) : ArgumentException(message)
{
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record GovernanceRules(
    int StartingPoliticalCapital, int PoliticalCapitalCap, int PoliticalCapitalRecovery,
    int MaximumApprovalBonus, int AdministrativeCapacity,
    Dictionary<PolicyCategory, GovernanceCost> Programs, Dictionary<DiplomaticAction, GovernanceCost> Diplomacy,
    Dictionary<ConflictOrder, GovernanceCost> ConflictOrders)
{
    public static GovernanceRules V1 { get; } = Load();

    public GovernanceSnapshot Open(int? startingCapital = null) => new(startingCapital ?? StartingPoliticalCapital, 0, 0, 0);

    public GovernancePreview Preview(GovernanceSnapshot state,
        PolicyDefinition? program, DiplomaticOrder? diplomacy, ConflictOrder conflict, GovernanceCost ministers = default) => new(
        state.PoliticalCapital, PoliticalCapitalCap, AdministrativeCapacity,
        program is null ? default : Programs.GetValueOrDefault(program.Category),
        diplomacy is { } order ? Diplomacy.GetValueOrDefault(order.Action) : default,
        ConflictOrders.GetValueOrDefault(conflict), ministers);

    public GovernanceSnapshot Settle(GovernancePreview preview, double approval)
    {
        var spent = preview.Total;
        int remaining = preview.PoliticalCapital - spent.PoliticalCapital;
        int approvalBonus = (int)Math.Floor(Math.Clamp((approval - 50) / 50, 0, 1) * MaximumApprovalBonus);
        int recovered = Math.Min(PoliticalCapitalCap - remaining, PoliticalCapitalRecovery + approvalBonus);
        return new(remaining + recovered, spent.PoliticalCapital, recovered, spent.AdministrativeCapacity);
    }

    private static GovernanceRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.HarborRecovery.Governance.V1.json", ScenarioJsonContext.Default.GovernanceRules);
        if (rules.PoliticalCapitalCap is <= 0 or > 100 ||
            rules.StartingPoliticalCapital < 0 || rules.StartingPoliticalCapital > rules.PoliticalCapitalCap ||
            rules.PoliticalCapitalRecovery is <= 0 or > 8 || rules.MaximumApprovalBonus is < 0 or > 8 ||
            rules.AdministrativeCapacity is <= 0 or > 100 ||
            !rules.ValidCosts(rules.Programs) || !rules.ValidCosts(rules.Diplomacy) || !rules.ValidCosts(rules.ConflictOrders) ||
            rules.ConflictOrders[ConflictOrder.Hold] != default)
            throw new InvalidDataException("Harbor Recovery governance rules are invalid.");
        return rules;
    }

    private bool ValidCosts<T>(Dictionary<T, GovernanceCost> costs) where T : struct, Enum =>
        costs is not null && costs.Keys.Order().SequenceEqual(Enum.GetValues<T>()) &&
        costs.Values.All(cost => cost.PoliticalCapital >= 0 && cost.PoliticalCapital <= PoliticalCapitalCap &&
            cost.AdministrativeCapacity >= 0 && cost.AdministrativeCapacity <= AdministrativeCapacity);
}

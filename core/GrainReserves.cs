using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record GrainReserve(decimal Capacity, decimal Opening, decimal Stored, decimal Released, decimal Spoiled)
{
    [JsonIgnore]
    public decimal Closing => Opening + Stored - Released - Spoiled;

    [JsonIgnore]
    public double MarketAdjustment => (double)(Released - Stored);
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record GrainReserveRules(
    int Version, decimal Capacity, decimal PurchaseLimit, decimal ReleaseLimit, decimal MonthlyLoss, PolicyDefinition Program)
{
    public static GrainReserveRules V1 { get; } = Load();

    public GrainReserve Settle(GrainReserve? previous, double marketOutput, double demand, bool purchase)
    {
        decimal opening = previous?.Closing ?? 0;
        decimal spoiled = Floor(opening * MonthlyLoss);
        decimal available = opening - spoiled;
        decimal surplus = (decimal)marketOutput - (decimal)demand;
        decimal stored = purchase && surplus > 0 ? Floor(Math.Min(Math.Min(PurchaseLimit, surplus), Capacity - available)) : 0;
        decimal released = surplus < 0 ? Floor(Math.Min(Math.Min(ReleaseLimit, -surplus), available)) : 0;
        return new(Capacity, opening, stored, released, spoiled);
    }

    private static decimal Floor(decimal value) => decimal.Round(value, 6, MidpointRounding.ToZero);

    private static GrainReserveRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.GrainReserve.V1.json", ScenarioJsonContext.Default.GrainReserveRules);
        if (rules.Version != 1 || rules.Capacity <= 0 || rules.PurchaseLimit <= 0 || rules.ReleaseLimit <= 0 ||
            rules.ReleaseLimit > rules.Capacity || rules.MonthlyLoss is <= 0 or >= 1 ||
            rules.Program is not { SectorId: "AGR", Spending: > 0 } ||
            SliceContent.PolicyValidationError(rules.Program, Scenario.HarborRecovery, requiresSectorEffect: false) is not null ||
            SliceContent.V1.Policies.Append(SolarInvestmentRules.V1.Program).Append(EmissionsStandardRules.V1.Program)
                .Append(GridStorageRules.V1.Program).Any(policy => policy.Id == rules.Program.Id ||
                    string.Equals(policy.Title, rules.Program.Title, StringComparison.OrdinalIgnoreCase)) ||
            rules.Program.DemandGrowth != 0 || rules.Program.CapacityChange != 0 || rules.Program.ImportSupplyChange != 0)
            throw new InvalidDataException("The grain reserve balance values are invalid.");
        return rules;
    }
}

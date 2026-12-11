using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record IndustrialInventory(decimal OpeningStock, decimal Used, decimal Added, string? Bottleneck)
{
    [JsonIgnore]
    public decimal ClosingStock => OpeningStock - Used + Added;
}

internal sealed record IndustrialStock(string SectorId, decimal OpeningQuantity, decimal ReserveShare);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record IndustrialInputs(int Version, IndustrialStock[] Stocks, InputRequirement[] Requirements)
{
    public static IndustrialInputs V1 { get; } = Load();

    public (decimal Output, IndustrialInventory Inventory)[] Settle(
        EconomySnapshot previous, double[] plans, double employmentShare)
    {
        var stockBySector = Stocks.ToDictionary(stock => stock.SectorId, StringComparer.Ordinal);
        var sectors = previous.Sectors.Select((sector, index) => new ProductionSector(
            sector.Id, (decimal)(plans[index] * employmentShare),
            sector.Inventory?.ClosingStock ?? stockBySector.GetValueOrDefault(sector.Id)?.OpeningQuantity ?? 0)).ToArray();
        var settled = IntermediateProduction.Settle(sectors, Requirements)
            .ToDictionary(sector => sector.Id, StringComparer.Ordinal);
        return sectors.Select(sector =>
        {
            var result = settled[sector.Id];
            decimal reserved = stockBySector.TryGetValue(sector.Id, out var stock)
                ? decimal.Round(result.Output * stock.ReserveShare, 6, MidpointRounding.ToZero) : 0;
            return (result.Output, new IndustrialInventory(sector.InputStock, result.InputUsed, reserved, result.LimitingInput));
        }).ToArray();
    }

    private static IndustrialInputs Load()
    {
        var rules = ScenarioData.Load("Sovereign.IndustrialInputs.V1.json", ScenarioJsonContext.Default.IndustrialInputs);
        var sectors = Scenario.HarborRecovery.Economy.Sectors.Select(sector => sector.Id).ToHashSet(StringComparer.Ordinal);
        if (rules.Version != 1 || rules.Stocks is not { Length: > 0 } || rules.Requirements is not { Length: > 0 } ||
            rules.Stocks.Any(stock => stock is null || !sectors.Contains(stock.SectorId) || stock.OpeningQuantity <= 0 ||
                stock.ReserveShare is <= 0 or >= 1) ||
            rules.Stocks.Select(stock => stock.SectorId).Distinct(StringComparer.Ordinal).Count() != rules.Stocks.Length ||
            rules.Requirements.Any(input => input is null || input.UnitsPerOutput is <= 0 or > 1 ||
                !rules.Stocks.Any(stock => stock.SectorId == input.SupplierId) || !sectors.Contains(input.ConsumerId) ||
                input.SupplierId == input.ConsumerId) ||
            rules.Requirements.DistinctBy(input => (input.SupplierId, input.ConsumerId)).Count() != rules.Requirements.Length)
            throw new InvalidDataException("The industrial input balance values are invalid.");
        return rules;
    }
}

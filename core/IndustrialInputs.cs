using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record IndustrialInventory(decimal OpeningStock, decimal Used, decimal Added, string? Bottleneck,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] decimal Imported = 0)
{
    [JsonIgnore]
    public decimal ClosingStock => OpeningStock + Imported - Used + Added;
}

internal sealed record IndustrialStock(string SectorId, decimal OpeningQuantity, decimal ReserveShare);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record IndustrialInputs(int Version, IndustrialStock[] Stocks, InputRequirement[] Requirements)
{
    public static IndustrialInputs V1 { get; } = Load();

    public (decimal Output, IndustrialInventory Inventory)[] Settle(
        EconomySnapshot previous, double[] plans, double employmentShare, TradeMonth? trade = null, decimal importsShare = 0,
        decimal fuelImportReserveShare = 0)
    {
        var stockBySector = Stocks.ToDictionary(stock => stock.SectorId, StringComparer.Ordinal);
        var sectors = previous.Sectors.Select((sector, index) => new ProductionSector(
            sector.Id, (decimal)(plans[index] * employmentShare),
            sector.Inventory?.ClosingStock ?? stockBySector.GetValueOrDefault(sector.Id)?.OpeningQuantity ?? 0)).ToArray();
        var imports = new decimal[sectors.Length];
        if (trade is not null && importsShare > 0)
        {
            var planned = sectors.ToDictionary(sector => sector.Id, sector => sector.PlannedOutput, StringComparer.Ordinal);
            var requirements = Requirements.ToLookup(requirement => requirement.SupplierId, StringComparer.Ordinal);
            for (int index = 0; index < sectors.Length; index++)
            {
                var sector = sectors[index];
                decimal required = requirements[sector.Id].Sum(input => planned[input.ConsumerId] * input.UnitsPerOutput);
                decimal stockShare = sector.Id == GreenTransitionRules.Extraction
                    ? importsShare * (1 - fuelImportReserveShare) : importsShare;
                imports[index] = trade.ImportIndustrialStock(sector.Id, required - sector.InputStock, stockShare);
            }
        }
        var settled = IntermediateProduction.Settle(sectors.Select((sector, index) =>
                sector with { InputStock = sector.InputStock + imports[index] }).ToArray(), Requirements)
            .ToDictionary(sector => sector.Id, StringComparer.Ordinal);
        return sectors.Select((sector, index) =>
        {
            var result = settled[sector.Id];
            decimal reserved = stockBySector.TryGetValue(sector.Id, out var stock)
                ? decimal.Round(result.Output * stock.ReserveShare, 6, MidpointRounding.ToZero) : 0;
            return (result.Output, new IndustrialInventory(sector.InputStock, result.InputUsed, reserved, result.LimitingInput, imports[index]));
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

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record IndustrialImportRules(int Version, decimal MaximumShare)
{
    public static IndustrialImportRules V1 { get; } = Load();

    private static IndustrialImportRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.IndustrialImports.V1.json", ScenarioJsonContext.Default.IndustrialImportRules);
        if (rules.Version != 1 || rules.MaximumShare is <= 0 or >= 1)
            throw new InvalidDataException("The industrial import balance values are invalid.");
        return rules;
    }
}

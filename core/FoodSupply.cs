namespace Sovereign.Core;

public sealed record FoodSupply(
    double Demand, double Domestic, double Imports, double Exports, double PriceIndex, double? WagePurchasingPower, GrainReserve? Reserve = null)
{
    public double Served => Domestic + Imports;
    public double Unmet => Math.Max(0, Demand - Served);
    public double ReserveSupply => Math.Min(Domestic, (double)(Reserve?.Released ?? 0));
    public double Coverage => Demand > 0 ? Served / Demand : 1;

    public static FoodSupply Account(EconomySnapshot economy, TradeSnapshot trade)
    {
        var agriculture = economy.Sectors.Single(sector => sector.Id == "AGR");
        double exports = 0, imports = 0;
        foreach (var flow in trade.Flows)
        {
            if (flow.SectorId != agriculture.Id)
                continue;
            exports += flow.ExportQuantity;
            imports += flow.MarketImportQuantity;
        }

        double domestic = Math.Clamp(agriculture.MarketOutput - exports, 0, agriculture.Demand);
        double imported = Math.Clamp(imports, 0, agriculture.Demand - domestic);
        double? purchasingPower = economy.Wages is { } wages
            ? Math.Round(wages.NominalIndex / agriculture.PriceIndex * 100, 6)
            : null;
        return new(agriculture.Demand, domestic, imported, exports, agriculture.PriceIndex, purchasingPower, agriculture.Grain);
    }
}

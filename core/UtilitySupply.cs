namespace Sovereign.Core;

public sealed record UtilitySupply(double Demand, double Domestic, double Imports)
{
    public double Unmet => Math.Round(Math.Max(0, Demand - Domestic - Imports), 6);

    public static UtilitySupply Account(EconomySnapshot economy, TradeSnapshot trade)
    {
        var utility = economy.Sectors.Single(sector => sector.Id == GreenTransitionRules.Utilities);
        double domestic = Math.Clamp(utility.MarketOutput, 0, utility.Demand);
        double imports = trade.Flows.Where(flow => flow.SectorId == utility.Id).Sum(flow => flow.MarketImportQuantity);
        return new(utility.Demand, domestic, Math.Clamp(imports, 0, utility.Demand - domestic));
    }
}

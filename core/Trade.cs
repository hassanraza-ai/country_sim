using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum TariffPolicy
{
    Standard,
    Reduced,
    Raised,
}

internal sealed record TradeDefinition(
    double StandardTariff, double ReducedTariff, double RaisedTariff, double ImportPriceSensitivity,
    TradePartnerDefinition[] Partners)
{
    public double Rate(TariffPolicy policy) => policy switch
    {
        TariffPolicy.Standard => StandardTariff,
        TariffPolicy.Reduced => ReducedTariff,
        TariffPolicy.Raised => RaisedTariff,
        _ => throw new ArgumentOutOfRangeException(nameof(policy)),
    };
}

internal sealed record TradePartnerDefinition(
    int CountryId, double MarketSize, double DistanceKilometers, double FreightMarkup, TradeRouteDefinition[] Routes);

internal sealed record TradeRouteDefinition(string SectorId, double ExportOrders, double ImportSupply, double ForeignPriceIndex);

public sealed record TradeFlow(
    string Partner, string SectorId, double ExportQuantity, double ImportQuantity,
    double ExportValue, double ImportValue, double TariffRevenue, CountryId PartnerId,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] double IntermediateImportQuantity = 0,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] double FuelImportQuantity = 0)
{
    [JsonIgnore]
    public double MarketImportQuantity => ImportQuantity - IntermediateImportQuantity - FuelImportQuantity;
}

public sealed record TradeSnapshot(
    double TariffRate, ImmutableArray<TradeFlow> Flows, double Exports, double Imports,
    double TariffRevenue, double UnmetDomesticDemand)
{
    [JsonIgnore]
    public double Balance => Math.Round(Exports - Imports, 6);
}

public sealed record TradeForecast(TradeSnapshot Trade, EconomySnapshot Economy);

internal sealed class TradeMonth
{
    private sealed record Offer(
        CountrySnapshot Partner, string SectorId, double ExportOrders, double ImportSupply, double ImportPriceIndex, double Tariff);

    private readonly Offer[] offers;
    private readonly List<TradeFlow> flows = [];
    private readonly Dictionary<Offer, double> industrialImports = [];
    private readonly double tariffRate;
    private double unmetDomesticDemand;

    public TradeMonth(TradeDefinition definition, WorldSnapshot world, TariffPolicy policy,
        double distanceScale, PolicyDefinition? program, DiplomacyTurn? diplomacy)
    {
        tariffRate = definition.Rate(policy);
        offers = definition.Partners.SelectMany(partner =>
        {
            double gravity = partner.MarketSize / (1 + partner.DistanceKilometers / distanceScale);
            var country = world.GetCountry(new CountryId(partner.CountryId));
            bool preferential = diplomacy?.HasTradeAgreement(country.Id) == true;
            double tariff = preferential ? tariffRate * diplomacy!.Rules.AgreementTariffMultiplier : tariffRate;
            double exportBonus = preferential ? diplomacy!.Rules.AgreementExportMultiplier : 1;
            double availability = diplomacy?.TradeAvailability(country.Id) ?? 1;
            double freight = diplomacy?.InPortsForum == true ? partner.FreightMarkup * diplomacy.Rules.ForumFreightMultiplier : partner.FreightMarkup;
            return partner.Routes.Select(route => new Offer(
                country, route.SectorId, route.ExportOrders * gravity * exportBonus * availability,
                route.ImportSupply * gravity * availability / (1 + tariff * definition.ImportPriceSensitivity) *
                (route.SectorId == program?.SectorId ? 1 + program.ImportSupplyChange : 1),
                route.ForeignPriceIndex * (1 + freight), tariff));
        }).ToArray();
    }

    public double ExportOrders(string sectorId) => offers.Where(offer => offer.SectorId == sectorId).Sum(offer => offer.ExportOrders);

    public decimal ImportIndustrialStock(string sectorId, decimal shortage, decimal maximumShare, bool forFuel = false)
    {
        if (shortage <= 0)
            return 0;
        var suppliers = offers.Where(offer => offer.SectorId == sectorId && offer.ImportSupply > 0).ToArray();
        decimal AvailableForStock(Offer offer) =>
            Math.Max(0, (decimal)offer.ImportSupply * maximumShare - (decimal)industrialImports.GetValueOrDefault(offer));
        decimal available = suppliers.Sum(AvailableForStock);
        if (available == 0)
            return 0;
        decimal share = Math.Min(1, shortage / available);
        decimal imported = 0;
        foreach (var offer in suppliers)
        {
            decimal quantity = decimal.Round(AvailableForStock(offer) * share, 6, MidpointRounding.ToZero);
            if (quantity == 0)
                continue;
            double units = (double)quantity;
            double value = Round(units * offer.ImportPriceIndex / 100);
            flows.Add(new(offer.Partner.Name, sectorId, 0, units, 0, value, Round(value * offer.Tariff), offer.Partner.Id,
                IntermediateImportQuantity: forFuel ? 0 : units, FuelImportQuantity: forFuel ? units : 0));
            industrialImports[offer] = industrialImports.GetValueOrDefault(offer) + units;
            imported += quantity;
        }
        return imported;
    }

    private double AvailableImportSupply(Offer offer) => offer.ImportSupply - industrialImports.GetValueOrDefault(offer);

    public (double Imports, double ImportCostWithTariffs) ClearSector(
        string sectorId, double demand, double output, double previousPriceIndex)
    {
        double shortage = Math.Max(0, demand - output);
        double surplus = Math.Max(0, output - demand);
        double totalExportOrders = 0;
        double totalImportSupply = 0;
        foreach (var offer in offers)
        {
            if (offer.SectorId != sectorId)
                continue;

            totalExportOrders += offer.ExportOrders;
            totalImportSupply += AvailableImportSupply(offer);
        }

        double exportShare = totalExportOrders > 0 ? Math.Min(1, surplus / totalExportOrders) : 0;
        double importShare = totalImportSupply > 0 ? Math.Min(1, shortage / totalImportSupply) : 0;
        double imported = 0;
        double landedCost = 0;
        foreach (var offer in offers)
        {
            if (offer.SectorId != sectorId)
                continue;

            double exports = offer.ExportOrders * exportShare;
            double imports = AvailableImportSupply(offer) * importShare;
            if (exports == 0 && imports == 0)
                continue;

            double exportValue = Round(exports * previousPriceIndex / 100);
            double importValue = Round(imports * offer.ImportPriceIndex / 100);
            double duties = Round(importValue * offer.Tariff);
            flows.Add(new TradeFlow(offer.Partner.Name, sectorId, Round(exports), Round(imports), exportValue, importValue, duties, offer.Partner.Id));
            imported += imports;
            landedCost += (importValue + duties) * 100;
        }

        unmetDomesticDemand += Math.Max(0, shortage - imported);
        return (imported, landedCost);
    }

    public TradeSnapshot Snapshot() => new(
        tariffRate, flows.ToImmutableArray(), Round(flows.Sum(flow => flow.ExportValue)),
        Round(flows.Sum(flow => flow.ImportValue)), Round(flows.Sum(flow => flow.TariffRevenue)),
        Round(unmetDomesticDemand));

    private static double Round(double value) => Math.Round(value, 6, MidpointRounding.ToEven);
}

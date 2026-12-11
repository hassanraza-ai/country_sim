using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record AirPollution(
    decimal OpeningStock, decimal Dispersed, decimal Power, decimal Manufacturing,
    double AgricultureOutputLoss, double ManufacturingOutputLoss)
{
    [JsonIgnore]
    public decimal ClosingStock => OpeningStock - Dispersed + Power + Manufacturing;

    internal double OutputFactor(string sectorId) => sectorId switch
    {
        "AGR" => 1 - AgricultureOutputLoss,
        "MAN" => 1 - ManufacturingOutputLoss,
        _ => 1,
    };
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record AirPollutionRules(
    int Version, decimal MonthlyDispersionShare, decimal PerFuelUnit, decimal PerManufacturingUnit,
    decimal FullExposureStock, double AgricultureMaximumLoss, double ManufacturingMaximumLoss)
{
    public static AirPollutionRules V1 { get; } = Load();

    public AirPollution Open(AirPollution? prior)
    {
        decimal opening = prior?.ClosingStock ?? 0;
        decimal dispersed = Math.Round(opening * MonthlyDispersionShare, 6);
        double exposure = (double)Math.Min(1, opening / FullExposureStock);
        return new(opening, dispersed, 0, 0,
            Math.Round(exposure * AgricultureMaximumLoss, 6), Math.Round(exposure * ManufacturingMaximumLoss, 6));
    }

    public AirPollution Settle(AirPollution opening, PowerGeneration power, double manufacturingOutput) => opening with
    {
        Power = Math.Round(power.FuelBurned * PerFuelUnit, 6),
        Manufacturing = Math.Round((decimal)manufacturingOutput * PerManufacturingUnit, 6),
    };

    private static AirPollutionRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.AirPollution.V1.json", ScenarioJsonContext.Default.AirPollutionRules);
        if (rules.Version != 1 || rules.MonthlyDispersionShare is <= 0 or >= 1 ||
            rules.PerFuelUnit <= 0 || rules.PerManufacturingUnit <= 0 || rules.FullExposureStock <= 0 ||
            !double.IsFinite(rules.AgricultureMaximumLoss) || rules.AgricultureMaximumLoss is <= 0 or >= 1 ||
            !double.IsFinite(rules.ManufacturingMaximumLoss) || rules.ManufacturingMaximumLoss is <= 0 or >= 1)
            throw new InvalidDataException("The air pollution balance values are invalid.");
        return rules;
    }
}

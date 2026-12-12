using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record PowerGeneration(
    double WindOutput, double ThermalOutput, double GridCapacity, double WindCapacity, double ThermalCapacity,
    decimal OpeningFuel, decimal ImportedFuel, decimal FuelBurned, decimal FuelReservedForNextMonth, bool FuelLimited,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] double SolarOutput = 0,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] double SolarCapacity = 0)
{
    [JsonIgnore]
    public decimal ClosingFuel => OpeningFuel + ImportedFuel - FuelBurned + FuelReservedForNextMonth;

    [JsonIgnore]
    public double TotalOutput => Math.Round(WindOutput + SolarOutput + ThermalOutput, 6);
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record PowerRules(
    int Version, double WindCapacity, double ThermalCapacity, double[] WindAvailability,
    decimal OpeningFuel, decimal FuelPerThermalUnit, decimal ExtractionFuelShare, decimal FuelImportReserveShare)
{
    public static PowerRules V1 { get; } = Load();

    public PowerGeneration Dispatch(PowerGeneration? previous, int month, double planned, double gridCapacity,
        TradeMonth? trade, decimal importShare, SolarRules? solarRules = null)
    {
        decimal windCapacity = Floor((decimal)WindCapacity * (decimal)WindAvailability[month - 1]);
        decimal wind = Floor(Math.Min(windCapacity, (decimal)planned));
        decimal solarCapacity = solarRules is null ? 0 : Floor(solarRules.Capacity * solarRules.MonthlyAvailability[month - 1]);
        decimal solar = Floor(Math.Min(solarCapacity, (decimal)planned - wind));
        decimal thermalTarget = Floor(Math.Min((decimal)ThermalCapacity, (decimal)planned - wind - solar));
        decimal opening = previous?.ClosingFuel ?? OpeningFuel;
        decimal imported = trade?.ImportIndustrialStock(GreenTransitionRules.Extraction,
            thermalTarget * FuelPerThermalUnit - opening, importShare, forFuel: true) ?? 0;
        decimal thermal = Floor(Math.Min(thermalTarget, (opening + imported) / FuelPerThermalUnit));
        return new((double)wind, (double)thermal, gridCapacity, (double)windCapacity, ThermalCapacity,
            opening, imported, thermal * FuelPerThermalUnit, 0, thermal < thermalTarget, (double)solar, (double)solarCapacity);
    }

    public decimal ReserveFuel(double extraction, decimal otherReservations) =>
        Floor(Math.Min((decimal)extraction * ExtractionFuelShare, Math.Max(0, (decimal)extraction - otherReservations)));

    private static decimal Floor(decimal value) => decimal.Round(value, 6, MidpointRounding.ToZero);

    private static PowerRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.Power.V1.json", ScenarioJsonContext.Default.PowerRules);
        if (rules.Version != 1 || !double.IsFinite(rules.WindCapacity) || rules.WindCapacity <= 0 ||
            !double.IsFinite(rules.ThermalCapacity) || rules.ThermalCapacity <= 0 ||
            rules.WindAvailability is not { Length: 12 } ||
            rules.WindAvailability.Any(value => !double.IsFinite(value) || value is <= 0 or > 1) ||
            rules.OpeningFuel <= 0 || rules.FuelPerThermalUnit <= 0 || rules.ExtractionFuelShare is <= 0 or >= 1 ||
            rules.FuelImportReserveShare is <= 0 or >= 1)
            throw new InvalidDataException("The power generation balance values are invalid.");
        return rules;
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record SolarRules(int Version, decimal Capacity, decimal[] MonthlyAvailability)
{
    public static SolarRules V1 { get; } = Load();

    private static SolarRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.Solar.V1.json", ScenarioJsonContext.Default.SolarRules);
        if (rules.Version != 1 || rules.Capacity <= 0 || rules.MonthlyAvailability is not { Length: 12 } ||
            rules.MonthlyAvailability.Any(share => share is <= 0 or > 1))
            throw new InvalidDataException("The solar generation balance values are invalid.");
        return rules;
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record FuelPriorityRules(int Version, int ProgramId, decimal ImportReserveShare)
{
    public static FuelPriorityRules V1 { get; } = Load();

    private static FuelPriorityRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.FuelPriority.V1.json", ScenarioJsonContext.Default.FuelPriorityRules);
        if (rules.Version != 1 || rules.ImportReserveShare <= PowerRules.V1.FuelImportReserveShare ||
            rules.ImportReserveShare >= 1 ||
            !SliceContent.V1.Policies.Any(policy => policy.Id == rules.ProgramId && policy.SectorId == GreenTransitionRules.Utilities))
            throw new InvalidDataException("The grid fuel priority values are invalid.");
        return rules;
    }
}

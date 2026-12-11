using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record DroughtOutlookMonth(
    DateOnly Month, decimal DryClosingStock, decimal WetClosingStock, decimal DryShortfall, decimal WetShortfall, decimal RechargeMultiplier);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record DroughtOutlookRules(int Version, int Months, decimal DryRechargeShare, decimal WetRechargeShare)
{
    public static DroughtOutlookRules V1 { get; } = Load();

    public ImmutableArray<DroughtOutlookMonth> Project(CalendarSnapshot calendar,
        AgriculturalWaterRules water, AgriculturalWater? lastMonth, decimal requestedWater,
        DrySpellRules? drySpell, WaterEfficiencyRules? efficiency)
    {
        int months = Math.Min(Months, calendar.MonthsRemaining);
        var outlook = ImmutableArray.CreateBuilder<DroughtOutlookMonth>(months);
        decimal dryStock = lastMonth?.ClosingStock ?? water.OpeningStock;
        decimal wetStock = dryStock;
        decimal conservation = lastMonth?.ConservationNextMonth ?? 0;
        for (int index = 0; index < months; index++)
        {
            DateOnly month = calendar.Month.AddMonths(index);
            decimal multiplier = drySpell?.RechargeMultiplier(month.Month) ?? 1;
            decimal typicalRecharge = water.MonthlyRecharge[month.Month - 1] * multiplier;
            decimal netDemand = requestedWater * (1 - conservation);
            (dryStock, decimal dryShortfall) =
                ProjectMonth(dryStock, typicalRecharge * DryRechargeShare, water.StorageCapacity, netDemand);
            (wetStock, decimal wetShortfall) =
                ProjectMonth(wetStock, typicalRecharge * WetRechargeShare, water.StorageCapacity, netDemand);
            conservation = efficiency?.NextGain(conservation, funded: false) ?? 0;
            outlook.Add(new(month, dryStock, wetStock, dryShortfall, wetShortfall, multiplier));
        }
        return outlook.MoveToImmutable();
    }

    private static (decimal ClosingStock, decimal Shortfall) ProjectMonth(
        decimal stock, decimal recharge, decimal storageCapacity, decimal requestedWater)
    {
        decimal available = Math.Min(storageCapacity, stock + recharge);
        return (Math.Max(0, available - requestedWater), Math.Max(0, requestedWater - available));
    }

    private static DroughtOutlookRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.DroughtOutlook.V1.json", ScenarioJsonContext.Default.DroughtOutlookRules);
        if (rules.Version != 1 || rules.Months is < 1 or > 6 || rules.DryRechargeShare is <= 0 or >= 1 ||
            rules.WetRechargeShare <= 1)
            throw new InvalidDataException("The drought outlook balance values are invalid.");
        return rules;
    }
}

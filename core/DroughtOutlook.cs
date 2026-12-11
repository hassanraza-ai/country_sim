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
        AgriculturalWaterRules water, decimal openingStock, decimal requestedWater, DrySpellRules? drySpell)
    {
        int months = Math.Min(Months, calendar.MonthsRemaining);
        var outlook = ImmutableArray.CreateBuilder<DroughtOutlookMonth>(months);
        decimal dryStock = openingStock;
        decimal wetStock = dryStock;
        for (int index = 0; index < months; index++)
        {
            DateOnly month = calendar.Month.AddMonths(index);
            decimal multiplier = drySpell?.RechargeMultiplier(month.Month) ?? 1;
            decimal typicalRecharge = water.MonthlyRecharge[month.Month - 1] * multiplier;
            (dryStock, decimal dryShortfall) =
                ProjectMonth(dryStock, typicalRecharge * DryRechargeShare, water.StorageCapacity, requestedWater);
            (wetStock, decimal wetShortfall) =
                ProjectMonth(wetStock, typicalRecharge * WetRechargeShare, water.StorageCapacity, requestedWater);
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

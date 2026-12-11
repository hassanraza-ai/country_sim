using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum ConflictOrder
{
    Hold,
    Resupply,
    SeekCeasefire,
}

public enum ConflictPhase
{
    Pending,
    Active,
    Settled,
}

public enum SettlementTerms
{
    MutualWithdrawal,
    MonitoredTruce,
}

public sealed record UnitReadiness(string Id, string Name, int Readiness);
public readonly record struct ScheduledConflictOrder(DateOnly Date, ConflictOrder Order);
public sealed record ScheduledConflictResult(ScheduledConflictOrder Booking, bool Applied);
public sealed record ConflictReport(
    DateOnly Month, int DaysResolved, int SupplyNeeded, int SupplyDelivered,
    int PressureLoss, int ShortageLoss, double Cost, bool CeasefireDeclined,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ScheduledConflictResult? ScheduledOrder = null);

public sealed record ConflictSnapshot(
    string Name, ProvinceId ProvinceId, CountryId RivalId, ConflictPhase Phase, int DaysElapsed,
    int SupplyStock, int Morale, int RivalResolve, ImmutableArray<UnitReadiness> Units,
    ConflictReport? LastReport, SettlementTerms? Settlement);

internal sealed record ConflictDefinition(
    string Name, int ProvinceId, int RivalId, int OpeningMonth, int MaximumDays, int OpeningStock,
    int DailyDemand, int DailyDelivery, int ReinforcedDelivery, double ResupplyCost, UnitReadiness[] Units);

internal static class Conflict
{
    public static ConflictSnapshot Open(ConflictDefinition definition) => new(
        definition.Name, new ProvinceId(definition.ProvinceId), new CountryId(definition.RivalId),
        ConflictPhase.Pending, 0, definition.OpeningStock, 100, 100,
        definition.Units.ToImmutableArray(), null, null);

    public static ConflictSnapshot Advance(
        ConflictDefinition definition, ConflictSnapshot theater, CalendarSnapshot calendar, ConflictOrder order,
        ConflictBalance rules, bool underPact, ScheduledConflictOrder? scheduled = null)
    {
        var month = calendar.Month;
        if (theater.Phase == ConflictPhase.Settled || month.Month < definition.OpeningMonth)
            return theater;

        bool wantsCeasefire = order == ConflictOrder.SeekCeasefire;
        if (underPact || wantsCeasefire && theater.DaysElapsed >= rules.CeasefireDays)
            return theater with
            {
                Phase = ConflictPhase.Settled,
                Settlement = underPact ? SettlementTerms.MonitoredTruce : SettlementTerms.MutualWithdrawal,
                LastReport = new ConflictReport(month, 0, 0, 0, 0, 0, 0, false,
                    scheduled is { } cancelled ? new(cancelled, false) : null),
            };

        var units = theater.Units.ToBuilder();
        int stock = theater.SupplyStock;
        int morale = theater.Morale;
        int rival = theater.RivalResolve;
        int supplyDelivered = 0;
        int pressureLoss = 0;
        int shortageLoss = 0;
        int days = 0;
        bool resupply = order == ConflictOrder.Resupply;
        bool scheduledApplied = false;
        bool acceptedCeasefire = false;
        int monthDays = calendar.LastDayOfMonth.Day;

        while (days < monthDays && theater.DaysElapsed + days < definition.MaximumDays && morale > 0 && rival > 0)
        {
            int elapsed = theater.DaysElapsed + days;
            if (scheduled is { } booking && days == booking.Date.Day - 1)
            {
                scheduledApplied = true;
                resupply = booking.Order == ConflictOrder.Resupply;
                wantsCeasefire = booking.Order == ConflictOrder.SeekCeasefire;
                if (wantsCeasefire && elapsed >= rules.CeasefireDays)
                {
                    acceptedCeasefire = true;
                    break;
                }
            }
            int dailyDelivery = resupply ? definition.ReinforcedDelivery : definition.DailyDelivery;
            stock += dailyDelivery;
            int delivered = Math.Min(stock, definition.DailyDemand);
            stock -= delivered;
            supplyDelivered += delivered;

            // Losses count points of fictional unit readiness and are reported by cause.
            int pressure = RemoveReadiness(units, elapsed,
                elapsed % rules.PressureInterval == 0 ? rules.IntervalPressure : rules.NormalPressure);
            bool shortage = delivered < definition.DailyDemand;
            int shortfall = shortage ? RemoveReadiness(units, elapsed + rules.ShortageOffset, definition.DailyDemand - delivered) : 0;
            pressureLoss += pressure;
            shortageLoss += shortfall;
            int moraleLoss = shortage ? rules.ShortageMoraleLoss :
                elapsed % rules.MoraleInterval == 0 ? rules.IntervalMoraleLoss : 0;
            morale = Math.Max(0, morale - moraleLoss);
            if (!shortage)
                rival = Math.Max(0, rival - rules.SuppliedResolveLoss);
            days++;
        }

        int totalDays = theater.DaysElapsed + days;
        bool truce = acceptedCeasefire || totalDays >= definition.MaximumDays || morale == 0 || rival == 0;
        return theater with
        {
            Phase = truce ? ConflictPhase.Settled : ConflictPhase.Active,
            DaysElapsed = totalDays,
            SupplyStock = stock,
            Morale = morale,
            RivalResolve = rival,
            Units = units.ToImmutable(),
            LastReport = new ConflictReport(month, days, days * definition.DailyDemand, supplyDelivered,
                pressureLoss, shortageLoss, resupply ? definition.ResupplyCost : 0, wantsCeasefire && !acceptedCeasefire,
                scheduled is { } dated ? new(dated, scheduledApplied) : null),
            Settlement = acceptedCeasefire ? SettlementTerms.MutualWithdrawal : truce ? SettlementTerms.MonitoredTruce : null,
        };
    }

    private static int RemoveReadiness(ImmutableArray<UnitReadiness>.Builder units, int offset, int loss)
    {
        for (int index = 0; index < units.Count; index++)
        {
            int slot = (offset + index) % units.Count;
            var unit = units[slot];
            if (unit.Readiness == 0)
                continue;

            int applied = Math.Min(unit.Readiness, loss);
            units[slot] = unit with { Readiness = unit.Readiness - applied };
            return applied;
        }

        return 0;
    }
}

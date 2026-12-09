using System.Collections.Immutable;

namespace Sovereign.Core;

public enum TaxPolicy
{
    Relief,
    Baseline,
    Increase,
}

public readonly record struct CampaignDecision(
    TaxPolicy Tax, TariffPolicy Tariff = TariffPolicy.Standard, ConflictOrder Conflict = ConflictOrder.Hold,
    EventResponse? Event = null);

public sealed record MonthlyReport(
    DateOnly Month,
    double TaxRate,
    double BaseGrowthRate,
    double TaxDemandEffect,
    double DemandShock,
    double Revenue,
    double Spending,
    double BudgetBalance,
    double TariffRevenue = 0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    double ConflictSpending = 0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    double EventSpending = 0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    double EventDemandEffect = 0);

public sealed record CampaignSnapshot(
    string Scenario,
    string Country,
    DateOnly Month,
    int MonthsResolved,
    int DurationMonths,
    double MonthlyOutput,
    double PublicDebt,
    MonthlyReport? LastReport)
{
    public bool IsComplete => MonthsResolved == DurationMonths;
}

public sealed class Campaign
{
    internal const byte LegacyRulesVersion = 1;
    internal const byte SectorRulesVersion = 2;
    internal const byte PoliticsRulesVersion = 3;
    internal const byte TradeRulesVersion = 4;
    internal const byte WorldSaveVersion = 5;
    internal const byte ExpandedWorldVersion = 6;
    internal const byte ConflictRulesVersion = 7;
    internal const byte EventRulesVersion = 8;
    internal const byte CurrentRulesVersion = EventRulesVersion;

    private readonly Scenario scenario;
    private readonly List<CampaignDecision> resolvedDecisions = [];

    public Campaign(ulong seed) : this(seed, CurrentRulesVersion)
    {
    }

    internal Campaign(
        ulong seed, byte rulesVersion, WorldSnapshot? restored = null, IReadOnlyList<CampaignDecision>? history = null)
    {
        Seed = seed;
        RulesVersion = rulesVersion;
        scenario = Scenario.HarborRecovery;
        var economy = rulesVersion >= SectorRulesVersion ? Economy.Open(scenario.Economy) : null;
        var politics = rulesVersion >= PoliticsRulesVersion ? Politics.Open(scenario.Politics) : null;
        var conflict = rulesVersion >= ConflictRulesVersion ? Conflict.Open(scenario.Conflict) : null;
        var systems = new CountrySystems(
            economy?.Output ?? scenario.MonthlyOutput, scenario.PublicDebt, null, economy, politics, null, conflict);
        var calendar = new CalendarSnapshot(new DateOnly(scenario.StartYear, scenario.StartMonth, 1), 0, scenario.DurationMonths);
        var openingWorld = scenario.World.Open(scenario.Id, scenario.Name, calendar, systems, rulesVersion >= ExpandedWorldVersion);
        if (rulesVersion >= EventRulesVersion)
            openingWorld = openingWorld with { Events = CampaignEvents.Open() };
        if (restored is not null)
        {
            WorldSaveValidation.Validate(restored, openingWorld);
            if ((restored.Events is null) != (openingWorld.Events is null))
                throw new InvalidDataException("The save contains unexpected event state.");
            if (restored.Events is { } events)
                scenario.EventCatalog.ValidateState(events, restored.Calendar);
            if (history is null || history.Count != restored.Calendar.MonthsResolved)
                throw new InvalidDataException("The save history does not match the world calendar.");
            resolvedDecisions.AddRange(history);
        }

        MetricHistory = restored is not null && resolvedDecisions.Count > 0
            ? RestoreMetricHistory(restored, calendar.Month)
            : [CampaignMetrics.Capture(scenario, (restored ?? openingWorld).PlayerCountry.Systems!, calendar.Month)];
        Publish(restored ?? openingWorld);
    }

    public WorldSnapshot World { get; private set; } = null!;
    public CampaignSnapshot Snapshot { get; private set; } = null!;
    public ImmutableArray<MetricMonth> MetricHistory { get; private set; }
    public EconomySnapshot? EconomySnapshot => World.PlayerCountry.Systems!.Economy;
    public PoliticsSnapshot? PoliticsSnapshot => World.PlayerCountry.Systems!.Politics;
    public TradeSnapshot? TradeSnapshot => World.PlayerCountry.Systems!.Trade;
    public CountryDossier Dossier => scenario.Dossier;
    public bool SupportsTrade => RulesVersion >= TradeRulesVersion;

    public bool SupportsConflict => RulesVersion >= ConflictRulesVersion;
    public int ConflictOpeningMonth => scenario.Conflict.OpeningMonth;

    public EventDefinition GetEventDefinition(int id) => scenario.EventCatalog.Get(id);
    internal bool SupportsEvents => RulesVersion >= EventRulesVersion;

    internal void ValidateEventResponse(EventResponse? response) => scenario.EventCatalog.ValidateResponse(World.Events, response);

    internal byte RulesVersion { get; }
    internal ulong Seed { get; }
    internal IReadOnlyList<CampaignDecision> ResolvedDecisions => resolvedDecisions;

    public CampaignSnapshot EndMonth(TaxPolicy policy) => EndMonth(new CampaignDecision(policy));

    public CampaignSnapshot EndMonth(CampaignDecision decision)
    {
        AdvanceMonth(decision);
        return Snapshot;
    }

    public WorldSnapshot AdvanceMonth(CampaignDecision decision)
    {
        var before = World;
        var calendar = before.Calendar;
        if (calendar.IsComplete)
            throw new InvalidOperationException("This campaign is complete.");

        var country = before.PlayerCountry;
        var systems = country.Systems!;
        double taxRate = decision.Tax switch
        {
            TaxPolicy.Relief => scenario.DefaultTaxRate - 0.02,
            TaxPolicy.Baseline => scenario.DefaultTaxRate,
            TaxPolicy.Increase => scenario.DefaultTaxRate + 0.02,
            _ => throw new ArgumentOutOfRangeException(nameof(decision)),
        };

        double taxDemandEffect = Round((scenario.DefaultTaxRate - taxRate) * scenario.DemandResponseToTax);
        double demandShock = Round((MonthlySample(Seed, calendar.MonthsResolved) * 2 - 1) * scenario.MonthlyDemandShock);
        if (before.Events is null && decision.Event is not null)
            throw new ArgumentException("This campaign version does not support event choices.", nameof(decision));

        var eventTurn = before.Events is { } events ? scenario.EventCatalog.Begin(events, calendar, decision.Event) : null;
        double eventDemand = eventTurn?.DemandGrowth ?? 0;
        double eventSpending = eventTurn?.Spending ?? 0;
        double growthRate = scenario.BaseGrowthRate + taxDemandEffect + demandShock + eventDemand;
        if (!SupportsTrade && decision.Tariff != TariffPolicy.Standard)
            throw new ArgumentException("This campaign version does not support tariff changes.", nameof(decision));

        if (!Enum.IsDefined(decision.Conflict) || (!SupportsConflict && decision.Conflict != ConflictOrder.Hold))
            throw new ArgumentOutOfRangeException(nameof(decision));

        var conflict = systems.Conflict is { } theater
            ? Conflict.Advance(scenario.Conflict, theater, calendar.Month, decision.Conflict)
            : null;
        double conflictSpending = conflict?.LastReport is { } conflictReport && conflictReport.Month == calendar.Month
            ? conflictReport.Cost
            : 0;
        var tradeMonth = SupportsTrade ? new TradeMonth(scenario.Trade, before, decision.Tariff) : null;
        EconomySnapshot? economy = systems.Economy is { } previous
            ? Economy.Resolve(scenario.Economy, previous, growthRate, tradeMonth)
            : null;
        double output = economy?.Output ?? Round(systems.MonthlyOutput * (1 + growthRate));
        var trade = tradeMonth?.Snapshot();
        double tariffRevenue = trade?.TariffRevenue ?? 0;
        double revenue = Round(Round(output * taxRate) + tariffRevenue);
        double spending = Round(scenario.MonthlySpending + conflictSpending + eventSpending);
        double balance = Round(revenue - spending);
        var report = new MonthlyReport(
            calendar.Month, Round(taxRate), scenario.BaseGrowthRate, taxDemandEffect, demandShock,
            revenue, spending, balance, tariffRevenue, conflictSpending, eventSpending, eventDemand);

        var nextCalendar = calendar with
        {
            Month = calendar.Month.AddMonths(1),
            MonthsResolved = calendar.MonthsResolved + 1,
        };
        var politics = systems.Politics is { } previousPolitics && systems.Economy is { } previousEconomy && economy is not null
            ? Politics.Resolve(scenario, previousPolitics, previousEconomy, economy, report, electionDue: nextCalendar.IsComplete)
            : null;
        var updatedCountry = country with
        {
            Systems = new CountrySystems(output, Round(systems.PublicDebt - balance), report, economy, politics, trade, conflict),
        };

        var countries = before.Countries.ToBuilder();
        for (int index = 0; index < countries.Count; index++)
        {
            var current = countries[index];
            if (current.Id == country.Id)
                countries[index] = updatedCountry;
            else if (current.AiEconomy is not null)
            {
                ulong countrySeed = Seed ^ unchecked((ulong)current.Id.Value * 0xD6E8FEB86659FD93UL);
                double shock = (MonthlySample(countrySeed, calendar.MonthsResolved) * 2 - 1) * 0.003;
                countries[index] = AiEconomy.Advance(current, shock);
            }
        }

        var nextEvents = eventTurn is null ? null : scenario.EventCatalog.Finish(eventTurn, calendar, updatedCountry.Systems!);
        var metrics = CampaignMetrics.Capture(scenario, updatedCountry.Systems!, calendar.Month, systems);
        resolvedDecisions.Add(decision);
        MetricHistory = MetricHistory.Add(metrics);
        Publish(before with { Calendar = nextCalendar, Countries = countries.MoveToImmutable(), Events = nextEvents });
        return World;
    }

    private ImmutableArray<MetricMonth> RestoreMetricHistory(WorldSnapshot restored, DateOnly openingMonth)
    {
        // Older saves already carry the seed and resolved decisions. Replay the earlier turns under
        // their original rules and read the last month from the authoritative saved world.
        var replay = new Campaign(Seed, RulesVersion);
        try
        {
            for (int index = 0; index < resolvedDecisions.Count - 1; index++)
                replay.AdvanceMonth(resolvedDecisions[index]);
        }
        catch (ArgumentException error)
        {
            throw new InvalidDataException("The save contains an invalid resolved decision.", error);
        }

        return replay.MetricHistory.Add(CampaignMetrics.Capture(
            scenario, restored.PlayerCountry.Systems!, openingMonth, replay.World.PlayerCountry.Systems));
    }

    private void Publish(WorldSnapshot world)
    {
        var country = world.PlayerCountry;
        var calendar = world.Calendar;
        var systems = country.Systems!;
        Snapshot = new CampaignSnapshot(
            world.Scenario, country.Name, calendar.Month, calendar.MonthsResolved, calendar.DurationMonths,
            systems.MonthlyOutput, systems.PublicDebt, systems.LastReport);
        World = world;
    }

    private static double MonthlySample(ulong seed, int turn)
    {
        // SplitMix64 finalizer over a seed and turn counter. The sample needs no mutable RNG state.
        ulong value = unchecked(seed + 0x9E3779B97F4A7C15UL * ((ulong)turn + 1));
        value = unchecked((value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL);
        value = unchecked((value ^ (value >> 27)) * 0x94D049BB133111EBUL);
        value ^= value >> 31;
        return (value >> 11) * (1.0 / (1UL << 53));
    }

    private static double Round(double value) => Math.Round(value, 6, MidpointRounding.ToEven);
}

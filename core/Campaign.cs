namespace Sovereign.Core;

public enum TaxPolicy
{
    Relief,
    Baseline,
    Increase,
}

public readonly record struct CampaignDecision(TaxPolicy Tax, TariffPolicy Tariff = TariffPolicy.Standard);

public sealed record MonthlyReport(
    DateOnly Month,
    double TaxRate,
    double BaseGrowthRate,
    double TaxDemandEffect,
    double DemandShock,
    double Revenue,
    double Spending,
    double BudgetBalance,
    double TariffRevenue = 0);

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
    internal const byte CurrentRulesVersion = TradeRulesVersion;

    private readonly Scenario scenario;
    private readonly List<CampaignDecision> resolvedDecisions = [];

    public Campaign(ulong seed) : this(seed, CurrentRulesVersion)
    {
    }

    internal Campaign(ulong seed, byte rulesVersion)
    {
        Seed = seed;
        RulesVersion = rulesVersion;
        scenario = Scenario.HarborRecovery;
        EconomySnapshot = rulesVersion >= SectorRulesVersion ? Economy.Open(scenario.Economy) : null;
        PoliticsSnapshot = rulesVersion >= PoliticsRulesVersion ? Politics.Open(scenario.Politics) : null;
        Snapshot = new CampaignSnapshot(
            scenario.Name, scenario.Country, new DateOnly(scenario.StartYear, scenario.StartMonth, 1),
            0, scenario.DurationMonths, EconomySnapshot?.Output ?? scenario.MonthlyOutput, scenario.PublicDebt, null);
    }

    public CampaignSnapshot Snapshot { get; private set; }
    public EconomySnapshot? EconomySnapshot { get; private set; }
    public PoliticsSnapshot? PoliticsSnapshot { get; private set; }
    public TradeSnapshot? TradeSnapshot { get; private set; }
    public bool SupportsTrade => RulesVersion >= TradeRulesVersion;

    internal byte RulesVersion { get; }
    internal ulong Seed { get; }
    internal IReadOnlyList<CampaignDecision> ResolvedDecisions => resolvedDecisions;

    public CampaignSnapshot EndMonth(TaxPolicy policy) => EndMonth(new CampaignDecision(policy));

    public CampaignSnapshot EndMonth(CampaignDecision decision)
    {
        if (Snapshot.IsComplete)
            throw new InvalidOperationException("This campaign is complete.");

        double taxRate = decision.Tax switch
        {
            TaxPolicy.Relief => scenario.DefaultTaxRate - 0.02,
            TaxPolicy.Baseline => scenario.DefaultTaxRate,
            TaxPolicy.Increase => scenario.DefaultTaxRate + 0.02,
            _ => throw new ArgumentOutOfRangeException(nameof(decision)),
        };

        double taxDemandEffect = Round((scenario.DefaultTaxRate - taxRate) * scenario.DemandResponseToTax);
        double demandShock = Round((MonthlyDemandSample(Snapshot.MonthsResolved) * 2 - 1) * scenario.MonthlyDemandShock);
        double growthRate = scenario.BaseGrowthRate + taxDemandEffect + demandShock;
        if (!SupportsTrade && decision.Tariff != TariffPolicy.Standard)
            throw new ArgumentException("This campaign version does not support tariff changes.", nameof(decision));

        var tradeMonth = SupportsTrade ? new TradeMonth(scenario.Trade, decision.Tariff) : null;
        EconomySnapshot? economy = EconomySnapshot is { } previous
            ? Economy.Resolve(scenario.Economy, previous, growthRate, tradeMonth)
            : null;
        double output = economy?.Output ?? Round(Snapshot.MonthlyOutput * (1 + growthRate));
        var trade = tradeMonth?.Snapshot();
        double tariffRevenue = trade?.TariffRevenue ?? 0;
        double revenue = Round(Round(output * taxRate) + tariffRevenue);
        double balance = Round(revenue - scenario.MonthlySpending);
        var report = new MonthlyReport(
            Snapshot.Month, Round(taxRate), scenario.BaseGrowthRate, taxDemandEffect, demandShock,
            revenue, scenario.MonthlySpending, balance, tariffRevenue);

        var politics = PoliticsSnapshot is { } previousPolitics && EconomySnapshot is { } before && economy is not null
            ? Politics.Resolve(scenario, previousPolitics, before, economy, report,
                electionDue: Snapshot.MonthsResolved + 1 == Snapshot.DurationMonths)
            : null;

        Snapshot = Snapshot with
        {
            Month = Snapshot.Month.AddMonths(1),
            MonthsResolved = Snapshot.MonthsResolved + 1,
            MonthlyOutput = output,
            PublicDebt = Round(Snapshot.PublicDebt - balance),
            LastReport = report,
        };
        EconomySnapshot = economy;
        PoliticsSnapshot = politics;
        TradeSnapshot = trade;
        resolvedDecisions.Add(decision);
        return Snapshot;
    }

    private double MonthlyDemandSample(int turn)
    {
        // SplitMix64 finalizer over a seed and turn counter. The sample needs no mutable RNG state.
        ulong value = unchecked(Seed + 0x9E3779B97F4A7C15UL * ((ulong)turn + 1));
        value = unchecked((value ^ (value >> 30)) * 0xBF58476D1CE4E5B9UL);
        value = unchecked((value ^ (value >> 27)) * 0x94D049BB133111EBUL);
        value ^= value >> 31;
        return (value >> 11) * (1.0 / (1UL << 53));
    }

    private static double Round(double value) => Math.Round(value, 6, MidpointRounding.ToEven);
}

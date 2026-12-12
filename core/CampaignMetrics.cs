using System.Collections.Immutable;

namespace Sovereign.Core;

public enum MetricId
{
    MonthlyOutput,
    Employment,
    Unemployment,
    ConsumerPrices,
    Inflation,
    Approval,
    Revenue,
    Spending,
    BudgetBalance,
    PublicDebt,
    DomesticUtilityCoverage,
    NonExtractionOutputGrowth,
    PrimaryBalance,
    AnnualDebtInterestRate,
    BankDeposits,
    BankLoans,
    LoanToDepositRatio,
    NominalWages,
    RealWages,
    CoreInflation,
    MonthlyEmissions,
    AirPollution,
    DomesticFoodCoverage,
    AgriculturalReservoir,
    DomesticGeneration,
    PowerFuelStock,
    RenewableGenerationShare,
    GridStorage,
    GrainReserves,
    EmissionsPerMillionResidents,
    EmissionsPerHundredOutputUnits,
    UnmetUtilityDemand,
    PowerFuelImports,
}

public sealed record MetricContributor(string Name, double Amount);

public enum MetricOwner { Economy, Politics, Treasury, Banking, Environment }

public enum MetricOrigin { OpeningScenario, SettledTurn }

public enum MetricConfidence { AuthoredBaseline, Reconciled, Unreconciled }

public readonly record struct MetricProvenance(
    MetricOwner Owner, MetricOrigin Origin, DateOnly Month, byte RulesVersion, MetricConfidence Confidence);

public sealed record MetricReading(
    MetricId Id, double Value, double? PreviousValue, ImmutableArray<MetricContributor> Contributors,
    bool ExplainsLevel = false, MetricProvenance Provenance = default);

public sealed record MetricMonth(
    DateOnly Month, bool IsOpening, ImmutableArray<MetricReading> Readings,
    ImmutableArray<MetricContributor> DemandDrivers)
{
    public MetricReading? Find(MetricId id) => Readings.FirstOrDefault(reading => reading.Id == id);
}

internal static class CampaignMetrics
{
    public static MetricMonth Capture(Scenario scenario, byte rulesVersion,
        CountrySnapshot country, DateOnly month, CountrySnapshot? priorCountry = null)
    {
        var current = country.Systems!;
        var previous = priorCountry?.Systems;
        var report = current.LastReport;
        var demandDrivers = report is null ? ImmutableArray<MetricContributor>.Empty :
            ImmutableArray.Create(
                new MetricContributor("Underlying growth", report.BaseGrowthRate * 100),
                new MetricContributor("Income tax policy", report.TaxDemandEffect * 100),
                new MetricContributor("Demand shock", report.DemandShock * 100),
                new MetricContributor("Events", report.EventDemandEffect * 100),
                new MetricContributor("Diplomacy", report.DiplomaticDemandEffect * 100));
        if (report?.Monetary is { DemandEffect: not 0 } monetary)
            demandDrivers = demandDrivers.Add(new("Central bank policy", monetary.DemandEffect * 100));
        if (report?.Banking is { DemandEffect: not 0 } banking)
            demandDrivers = demandDrivers.Add(new("Bank lending restrictions", banking.DemandEffect * 100));
        if (report is { WageDemandEffect: not 0 } income)
            demandDrivers = demandDrivers.Add(new("Household purchasing power", income.WageDemandEffect * 100));

        var readings = ImmutableArray.CreateBuilder<MetricReading>(10);
        if (current.Economy is { } economy)
        {
            AddEconomy(readings, scenario.Economy, economy, previous, report is not null);
            if (economy.CorePrices is { } prices && previous?.Economy is { } priorEconomy)
                AddCoreInflation(readings, scenario.Economy, economy, prices, priorEconomy);
            if (economy.Emissions is { } emissions)
            {
                var priorEmissions = previous?.Economy?.Emissions;
                AddEmissions(readings, MetricId.MonthlyEmissions, emissions, priorEmissions, 1, 1);
                AddEmissions(readings, MetricId.EmissionsPerMillionResidents, emissions, priorEmissions,
                    country.Population / 1_000_000d, (priorCountry?.Population ?? 0) / 1_000_000d);
                AddEmissions(readings, MetricId.EmissionsPerHundredOutputUnits, emissions, priorEmissions,
                    current.MonthlyOutput / 100, (previous?.MonthlyOutput ?? 0) / 100);
            }
            if (economy.Air is { } air)
                readings.Add(new(MetricId.AirPollution, (double)air.ClosingStock, (double?)previous?.Economy?.Air?.ClosingStock,
                    [new("Opening pollution", (double)air.OpeningStock), new("Dispersed", -(double)air.Dispersed),
                        new("Thermal power", (double)air.Power), new("Manufacturing", (double)air.Manufacturing)], ExplainsLevel: true));
        }
        else
        {
            ImmutableArray<MetricContributor> contributions = previous is null ? [] : demandDrivers.Select(driver =>
                new MetricContributor(driver.Name, previous.MonthlyOutput * driver.Amount / 100)).ToImmutableArray();
            readings.Add(new(MetricId.MonthlyOutput, current.MonthlyOutput, previous?.MonthlyOutput, contributions));
        }

        if (current.Economy is { } transitionEconomy && scenario.Id == GreenTransitionRules.ScenarioId)
        {
            AddTransitionMetrics(readings, scenario.Economy, transitionEconomy, previous?.Economy);
            if (transitionEconomy.Power is { } power)
            {
                ImmutableArray<MetricContributor> renewable = [new("Wind", power.WindOutput)];
                if (power.SolarCapacity > 0)
                    renewable = renewable.Add(new("Solar", power.SolarOutput));
                if (power.HydroCapacity > 0)
                    renewable = renewable.Add(new("Hydro", power.HydroOutput));
                if (power.Storage is { Discharged: > 0 } storage)
                    renewable = renewable.Add(new("Stored wind", (double)storage.Discharged));
                var prior = previous?.Economy?.Power;
                readings.Add(new(MetricId.DomesticGeneration, power.TotalOutput, prior?.TotalOutput,
                    renewable.Add(new("Thermal", power.ThermalOutput)), ExplainsLevel: true));
                readings.Add(new(MetricId.RenewableGenerationShare, RenewableShare(power), prior is null ? null : RenewableShare(prior),
                    renewable.Select(source => new MetricContributor(source.Name, ShareOfGeneration(source.Amount, power))).ToImmutableArray(),
                    ExplainsLevel: true));
                readings.Add(new(MetricId.PowerFuelStock, (double)power.ClosingFuel, (double)power.OpeningFuel,
                    [new("Opening fuel", (double)power.OpeningFuel), new("Fuel imports", (double)power.ImportedFuel),
                        new("Fuel burned", -(double)power.FuelBurned), new("Domestic reserves added", (double)power.FuelReservedForNextMonth)],
                    ExplainsLevel: true));
            }
            else if (report is null && rulesVersion >= Campaign.PowerGenerationRulesVersion)
                readings.Add(new(MetricId.PowerFuelStock, (double)PowerRules.V1.OpeningFuel, null, []));
            if (transitionEconomy.Power is { } settledPower && current.Trade is { } utilityTrade)
                AddUtilitySecurity(readings, transitionEconomy, utilityTrade, settledPower, previous);
            if (transitionEconomy.Power?.Storage is { } battery)
                readings.Add(new(MetricId.GridStorage, (double)battery.Closing, (double)battery.Opening,
                    [new("Opening charge", (double)battery.Opening), new("Wind stored", (double)battery.Charged),
                        new("Conversion loss", -(double)battery.Loss), new("Power supplied", -(double)battery.Discharged)],
                    ExplainsLevel: true));
            else if (report is null && rulesVersion >= Campaign.GridStorageRulesVersion)
                readings.Add(new(MetricId.GridStorage, 0, null, []));

            if (transitionEconomy.Sectors.First(sector => sector.Id == "AGR").Grain is { } grain)
                readings.Add(new(MetricId.GrainReserves, (double)grain.Closing, (double)grain.Opening,
                    [new("Opening stock", (double)grain.Opening), new("Grain purchased", (double)grain.Stored),
                        new("Grain released", -(double)grain.Released), new("Spoilage", -(double)grain.Spoiled)],
                    ExplainsLevel: true));
            else if (report is null && rulesVersion >= Campaign.GrainReserveRulesVersion)
                readings.Add(new(MetricId.GrainReserves, 0, null, []));

            if (rulesVersion >= Campaign.BankingRulesVersion)
                AddBanking(readings, report?.Banking, previous?.LastReport?.Banking);
            if (rulesVersion >= Campaign.WageRulesVersion)
                AddWages(readings, transitionEconomy, previous?.Economy);
            if (transitionEconomy.Water is { } water)
            {
                decimal seasonal = water.Anomaly?.SeasonalRecharge ?? water.Recharge;
                ImmutableArray<MetricContributor> contributors =
                    [new("Opening reservoir", (double)water.OpeningStock), new("Seasonal recharge", (double)seasonal),
                        new("Spill", -(double)water.Spill), new("Farm withdrawals", -(double)water.Used)];
                if (water.Anomaly is { } anomaly)
                    contributors = contributors.Insert(2, new(anomaly.Multiplier < 1 ? "Dry spell" : "Rainfall recovery",
                        (double)(water.Recharge - seasonal)));
                readings.Add(new(MetricId.AgriculturalReservoir, (double)water.ClosingStock, (double)water.OpeningStock,
                    contributors, ExplainsLevel: true));
            }
            else if (report is null && rulesVersion >= Campaign.AgriculturalWaterRulesVersion)
                readings.Add(new(MetricId.AgriculturalReservoir, (double)AgriculturalWaterRules.V1.OpeningStock, null, []));
            if (report is not null && transitionEconomy.Water is not null && current.Trade is { } trade)
            {
                var food = FoodSupply.Account(transitionEconomy, trade);
                double? priorCoverage = previous is { Economy.Water: not null, Trade: { } previousTrade }
                    ? FoodSupply.Account(previous.Economy, previousTrade).Coverage * 100
                    : null;
                ImmutableArray<MetricContributor> supply =
                    [new("Domestic supply", food.Demand > 0 ? (food.Domestic - food.ReserveSupply) / food.Demand * 100 : 100),
                        new("Food imports", food.Demand > 0 ? food.Imports / food.Demand * 100 : 0)];
                if (food.ReserveSupply > 0)
                    supply = supply.Insert(1, new("Grain reserves", food.ReserveSupply / food.Demand * 100));
                readings.Add(new(MetricId.DomesticFoodCoverage, food.Coverage * 100, priorCoverage, supply, ExplainsLevel: true));
            }
        }

        if (current.Politics is { } politics)
            readings.Add(new(MetricId.Approval, politics.NationalApproval, previous?.Politics?.NationalApproval,
                ApprovalEffects(scenario.Politics, politics, previous?.Politics, report?.Financing?.ApprovalLoss ?? 0)));

        if (report is not null)
            AddBudget(readings, report, previous?.LastReport);

        ImmutableArray<MetricContributor> debtEffects = report is null ? [] :
            [new("Revenue", -report.Revenue), new("Spending", report.Spending)];
        if (report?.Financing is { WriteDown: > 0 } financing)
            debtEffects = debtEffects.Add(new("Debt restructuring", -financing.WriteDown));
        readings.Add(new(MetricId.PublicDebt, current.PublicDebt, previous?.PublicDebt, debtEffects));
        bool opening = report is null;
        var recordedMonth = report?.Month ?? month;
        for (int index = 0; index < readings.Count; index++)
        {
            var reading = readings[index];
            var owner = reading.Id switch
            {
                MetricId.Approval => MetricOwner.Politics,
                MetricId.Revenue or MetricId.Spending or MetricId.BudgetBalance or MetricId.PublicDebt
                    or MetricId.PrimaryBalance or MetricId.AnnualDebtInterestRate => MetricOwner.Treasury,
                MetricId.BankDeposits or MetricId.BankLoans or MetricId.LoanToDepositRatio => MetricOwner.Banking,
                MetricId.MonthlyEmissions or MetricId.AirPollution or MetricId.AgriculturalReservoir or MetricId.DomesticGeneration
                    or MetricId.PowerFuelStock or MetricId.RenewableGenerationShare or MetricId.GrainReserves
                    or MetricId.GridStorage or MetricId.EmissionsPerMillionResidents or MetricId.EmissionsPerHundredOutputUnits
                    or MetricId.UnmetUtilityDemand or MetricId.PowerFuelImports => MetricOwner.Environment,
                _ => MetricOwner.Economy,
            };
            double explained = reading.Value - (reading.ExplainsLevel ? 0 : reading.PreviousValue ?? 0);
            var confidence = opening ? MetricConfidence.AuthoredBaseline :
                Math.Abs(explained - reading.Contributors.Sum(item => item.Amount)) <= 0.0002
                    ? MetricConfidence.Reconciled : MetricConfidence.Unreconciled;
            readings[index] = reading with
            {
                Provenance = new(owner, opening ? MetricOrigin.OpeningScenario : MetricOrigin.SettledTurn,
                    recordedMonth, rulesVersion, confidence),
            };
        }
        return new MetricMonth(recordedMonth, opening, readings.ToImmutable(), demandDrivers);
    }

    private static void AddEmissions(ImmutableArray<MetricReading>.Builder readings, MetricId id,
        EmissionsReport emissions, EmissionsReport? prior, double denominator, double priorDenominator)
    {
        if (denominator <= 0 || !double.IsFinite(denominator))
            return;
        double? priorValue = prior is not null && priorDenominator > 0 && double.IsFinite(priorDenominator)
            ? prior.Total / priorDenominator : null;
        readings.Add(new(id, emissions.Total / denominator, priorValue,
            [new("Thermal power", emissions.Power / denominator), new("Manufacturing", emissions.Manufacturing / denominator),
                new("Agriculture", emissions.Agriculture / denominator)], ExplainsLevel: true));
    }

    private static double RenewableShare(PowerGeneration power) =>
        ShareOfGeneration(power.WindOutput + power.SolarOutput + power.HydroOutput + (double)(power.Storage?.Discharged ?? 0), power);

    private static double ShareOfGeneration(double output, PowerGeneration power) =>
        power.TotalOutput > 0 ? output / power.TotalOutput * 100 : 0;

    private static void AddCoreInflation(
        ImmutableArray<MetricReading>.Builder readings, EconomyDefinition definition, EconomySnapshot current,
        CorePriceReport prices, EconomySnapshot previous)
    {
        double openingIndex = previous.CorePrices?.Index ?? 100;
        double totalWeight = definition.Sectors.Where(sector => Economy.InCoreBasket(sector.Id)).Sum(sector => sector.ConsumerWeight);
        var contributors = ImmutableArray.CreateBuilder<MetricContributor>();
        for (int index = 0; index < current.Sectors.Length; index++)
        {
            var sector = current.Sectors[index];
            if (Economy.InCoreBasket(sector.Id))
            {
                double change = sector.PriceIndex - previous.Sectors[index].PriceIndex;
                contributors.Add(new(sector.Name, change * definition.Sectors[index].ConsumerWeight / totalWeight / openingIndex * 100));
            }
        }
        readings.Add(new(MetricId.CoreInflation, prices.MonthlyInflation * 100, previous.CorePrices?.MonthlyInflation * 100,
            contributors.ToImmutable(), ExplainsLevel: true));
    }

    private static void AddWages(ImmutableArray<MetricReading>.Builder readings, EconomySnapshot current, EconomySnapshot? previous)
    {
        if (current.Wages is not { } wages)
        {
            readings.Add(new(MetricId.NominalWages, 100, null, []));
            readings.Add(new(MetricId.RealWages, 100, null, []));
            return;
        }

        double priorNominal = previous?.Wages?.NominalIndex ?? 100;
        double priorReal = previous?.Wages?.RealIndex ?? 100;
        double nominalChange = wages.NominalIndex - priorNominal;
        double purchasingPowerAtPriorPrices = wages.NominalIndex / (previous?.ConsumerPriceIndex ?? 100) * 100;
        readings.Add(new(MetricId.NominalWages, wages.NominalIndex, priorNominal, [new("Sector pay", nominalChange)]));
        readings.Add(new(MetricId.RealWages, wages.RealIndex, priorReal,
            [new("Nominal wages", purchasingPowerAtPriorPrices - priorReal),
                new("Consumer prices", wages.RealIndex - purchasingPowerAtPriorPrices)]));
    }

    private static void AddBanking(ImmutableArray<MetricReading>.Builder readings, BankingReport? current, BankingReport? previous)
    {
        var rules = BankingRules.V1;
        double openingDeposits = previous?.Deposits ?? rules.OpeningDeposits;
        double openingLoans = previous?.Loans ?? rules.OpeningLoans;
        double openingRatio = openingLoans / openingDeposits * 100;
        if (current is null)
        {
            readings.Add(new(MetricId.BankDeposits, openingDeposits, null, []));
            readings.Add(new(MetricId.BankLoans, openingLoans, null, []));
            readings.Add(new(MetricId.LoanToDepositRatio, openingRatio, null, []));
            return;
        }

        readings.Add(new(MetricId.BankDeposits, current.Deposits, openingDeposits,
            [new("Net deposit inflow", current.DepositChange)]));
        double losses = current.Capital?.LoanLosses ?? 0;
        ImmutableArray<MetricContributor> lending =
            [new("Desired net lending", current.LoanChange + current.CreditRestricted + losses),
                new("Lending limit", -current.CreditRestricted)];
        if (losses > 0)
            lending = lending.Add(new("Loan write-offs", -losses));
        readings.Add(new(MetricId.BankLoans, current.Loans, openingLoans, lending));
        double ratioAfterLending = current.Loans / openingDeposits * 100;
        double closingRatio = current.LoanToDepositRatio * 100;
        readings.Add(new(MetricId.LoanToDepositRatio, closingRatio, openingRatio,
            [new("Bank lending", ratioAfterLending - openingRatio), new("Bank deposits", closingRatio - ratioAfterLending)]));
    }

    private static void AddUtilitySecurity(ImmutableArray<MetricReading>.Builder readings, EconomySnapshot economy,
        TradeSnapshot trade, PowerGeneration power, CountrySystems? previous)
    {
        var (demand, domestic, imports) = UtilitySupply(economy, trade);
        double? priorUnmet = null;
        if (previous is { Economy.Power: not null, Trade: { } priorTrade })
        {
            var prior = UtilitySupply(previous.Economy, priorTrade);
            priorUnmet = Math.Round(prior.Demand - prior.Domestic - prior.Imports, 6);
        }

        readings.Add(new(MetricId.UnmetUtilityDemand, Math.Round(demand - domestic - imports, 6), priorUnmet,
            [new("Utility demand", demand), new("Domestic power supplied", -domestic), new("Electricity imported", -imports)],
            ExplainsLevel: true));
        var suppliers = trade.Flows.Where(flow => flow.FuelImportQuantity > 0)
            .GroupBy(flow => flow.Partner)
            .Select(partner => new MetricContributor(partner.Key, partner.Sum(flow => flow.FuelImportQuantity)))
            .ToImmutableArray();
        readings.Add(new(MetricId.PowerFuelImports, (double)power.ImportedFuel,
            (double?)previous?.Economy?.Power?.ImportedFuel, suppliers, ExplainsLevel: true));
    }

    private static (double Demand, double Domestic, double Imports) UtilitySupply(EconomySnapshot economy, TradeSnapshot trade)
    {
        var utility = economy.Sectors.Single(sector => sector.Id == GreenTransitionRules.Utilities);
        double domestic = Math.Clamp(utility.MarketOutput, 0, utility.Demand);
        double imports = trade.Flows.Where(flow => flow.SectorId == utility.Id).Sum(flow => flow.MarketImportQuantity);
        return (utility.Demand, domestic, Math.Clamp(imports, 0, utility.Demand - domestic));
    }

    private static void AddTransitionMetrics(ImmutableArray<MetricReading>.Builder readings, EconomyDefinition definition,
        EconomySnapshot current, EconomySnapshot? previous)
    {
        var utilities = current.Sectors.Single(sector => sector.Id == GreenTransitionRules.Utilities);
        var priorUtilities = previous?.Sectors.Single(sector => sector.Id == GreenTransitionRules.Utilities);
        double coverage = Coverage(utilities.Output, utilities.Demand);
        double? priorCoverage = priorUtilities is null ? null : Coverage(priorUtilities.Output, priorUtilities.Demand);
        ImmutableArray<MetricContributor> utilityDrivers = [];
        if (priorUtilities is not null && priorCoverage is { } previousValue)
        {
            double changedSupply = Coverage(utilities.Output, priorUtilities.Demand);
            utilityDrivers = [new("Domestic utility output", changedSupply - previousValue),
                new("Utility demand", coverage - changedSupply)];
        }
        readings.Add(new(MetricId.DomesticUtilityCoverage, coverage, priorCoverage, utilityDrivers));

        var baseline = definition.Sectors.Where(sector => sector.Id != GreenTransitionRules.Extraction).ToArray();
        double startingOutput = baseline.Sum(sector => sector.OpeningOutput);
        double growth = NonExtractionGrowth(current);
        double? priorGrowth = previous is null ? null : NonExtractionGrowth(previous);
        ImmutableArray<MetricContributor> growthDrivers = previous is null ? [] : baseline.Select(sector =>
            new MetricContributor(sector.Name, (OutputOf(current, sector.Id) - OutputOf(previous, sector.Id)) / startingOutput * 100))
            .ToImmutableArray();
        readings.Add(new(MetricId.NonExtractionOutputGrowth, growth, priorGrowth, growthDrivers));

        double NonExtractionGrowth(EconomySnapshot snapshot) => Math.Round(
            (baseline.Sum(sector => OutputOf(snapshot, sector.Id)) / startingOutput - 1) * 100, 6);
        static double Coverage(double output, double demand) => Math.Round(Math.Min(1, output / demand) * 100, 6);
        static double OutputOf(EconomySnapshot snapshot, string id) => snapshot.Sectors.Single(sector => sector.Id == id).Output;
    }

    private static void AddEconomy(ImmutableArray<MetricReading>.Builder readings, EconomyDefinition definition,
        EconomySnapshot current, CountrySystems? previousSystems, bool hasReport)
    {
        var previous = previousSystems?.Economy;
        var output = ImmutableArray.CreateBuilder<MetricContributor>();
        var jobs = ImmutableArray.CreateBuilder<MetricContributor>();
        var unemployment = ImmutableArray.CreateBuilder<MetricContributor>();
        var prices = ImmutableArray.CreateBuilder<MetricContributor>();
        var inflation = ImmutableArray.CreateBuilder<MetricContributor>();
        if (previous is not null)
        {
            double priorLabor = previous.Labor?.LaborForceThousands ?? definition.LaborForceThousands;
            double currentLabor = current.Labor?.LaborForceThousands ?? definition.LaborForceThousands;
            double totalWeight = definition.Sectors.Sum(sector => sector.ConsumerWeight);
            for (int index = 0; index < current.Sectors.Length; index++)
            {
                var sector = current.Sectors[index];
                var before = previous.Sectors[index];
                double jobChange = sector.JobsThousands - before.JobsThousands;
                double priceChange = (sector.PriceIndex - before.PriceIndex) * definition.Sectors[index].ConsumerWeight / totalWeight;
                output.Add(new(sector.Name, sector.Output - before.Output));
                jobs.Add(new(sector.Name, jobChange));
                unemployment.Add(new(sector.Name, -jobChange / priorLabor * 100));
                prices.Add(new(sector.Name, priceChange));
                inflation.Add(new(sector.Name, priceChange / previous.ConsumerPriceIndex * 100));
            }
            if (currentLabor != priorLabor)
                unemployment.Add(new("Labor force participation", current.EmploymentThousands *
                    (1 / priorLabor - 1 / currentLabor) * 100));
        }

        readings.Add(new(MetricId.MonthlyOutput, current.Output, previous?.Output, output.ToImmutable()));
        readings.Add(new(MetricId.Employment, current.EmploymentThousands, previous?.EmploymentThousands, jobs.ToImmutable()));
        readings.Add(new(MetricId.Unemployment, current.UnemploymentRate * 100, previous?.UnemploymentRate * 100,
            unemployment.ToImmutable()));
        readings.Add(new(MetricId.ConsumerPrices, current.ConsumerPriceIndex, previous?.ConsumerPriceIndex, prices.ToImmutable()));
        if (hasReport)
            readings.Add(new(MetricId.Inflation, current.MonthlyInflation * 100,
                previousSystems?.LastReport is null ? null : previous?.MonthlyInflation * 100,
                inflation.ToImmutable(), ExplainsLevel: true));
    }

    private static ImmutableArray<MetricContributor> ApprovalEffects(
        PoliticsDefinition definition, PoliticsSnapshot current, PoliticsSnapshot? previous, double restructuringLoss)
    {
        if (previous is null)
            return [];

        double weightedJobs = 0, weightedPrices = 0, weightedBudget = 0, weightedTax = 0, weightedLimits = 0;
        double weight = definition.Groups.Sum(group => group.Weight);
        for (int index = 0; index < current.Groups.Length; index++)
        {
            var group = current.Groups[index];
            double share = definition.Groups[index].Weight / weight;
            weightedJobs += group.JobsEffect * share;
            weightedPrices += group.PricesEffect * share;
            weightedBudget += group.BudgetEffect * share;
            weightedTax += group.TaxEffect * share;
            weightedLimits += (group.Approval - previous.Groups[index].Approval -
                group.JobsEffect - group.PricesEffect - group.BudgetEffect - group.TaxEffect + restructuringLoss) * share;
        }

        ImmutableArray<MetricContributor> effects = [new("Employment", weightedJobs), new("Prices", weightedPrices),
            new("Budget balance", weightedBudget), new("Income tax policy", weightedTax), new("Approval limits", weightedLimits)];
        return restructuringLoss == 0 ? effects : effects.Add(new("Debt restructuring", -restructuringLoss));
    }

    private static void AddBudget(ImmutableArray<MetricReading>.Builder readings, MonthlyReport current, MonthlyReport? previous)
    {
        double incomeTax = current.Revenue - current.TariffRevenue;
        double operatingSpending = current.Spending - current.EventSpending - current.ConflictSpending -
            current.PolicySpending - current.DiplomaticSpending - current.MinisterialSpending - current.DebtService;
        double oldIncomeTax = previous is null ? 0 : previous.Revenue - previous.TariffRevenue;
        double oldOperatingSpending = previous is null ? 0 :
            previous.Spending - previous.EventSpending - previous.ConflictSpending - previous.PolicySpending -
            previous.DiplomaticSpending - previous.MinisterialSpending - previous.DebtService;
        ImmutableArray<MetricContributor> revenue = [
            new("Income tax", incomeTax - oldIncomeTax),
            new("Import duties", current.TariffRevenue - (previous?.TariffRevenue ?? 0))];
        if (current.IncomeTaxCollection is { } assessment)
        {
            var prior = previous?.IncomeTaxCollection;
            revenue = [
                new("Income tax assessed", assessment.Assessed - (prior?.Assessed ?? 0)),
                new("Uncollected income tax", (prior?.Uncollected ?? 0) - assessment.Uncollected),
                revenue[1]];
        }
        ImmutableArray<MetricContributor> spending = [
            new("Operating spending", operatingSpending - oldOperatingSpending),
            new("Policy spending", current.PolicySpending - (previous?.PolicySpending ?? 0)),
            new("Diplomatic spending", current.DiplomaticSpending - (previous?.DiplomaticSpending ?? 0)),
            new("Event spending", current.EventSpending - (previous?.EventSpending ?? 0)),
            new("Extra conflict supplies", current.ConflictSpending - (previous?.ConflictSpending ?? 0))];
        if (current.Ministers != default || previous is { Ministers: var priorTasks } && priorTasks != default)
            spending = spending.Add(new("Ministerial actions", current.MinisterialSpending - (previous?.MinisterialSpending ?? 0)));

        if (current.DebtPricing is { } pricing)
        {
            readings.Add(new(MetricId.PrimaryBalance, current.PrimaryBalance, previous?.PrimaryBalance,
                [.. revenue, .. spending.Select(item => item with { Amount = -item.Amount })]));
            double? priorRate = previous?.DebtPricing is { } prior ? prior.AnnualRate * 100 : null;
            readings.Add(new(MetricId.AnnualDebtInterestRate, pricing.AnnualRate * 100, priorRate,
                [new("Base interest rate", pricing.AnnualBaseRate * 100),
                    new("Debt risk premium", pricing.AnnualRiskPremium * 100)],
                ExplainsLevel: true));
        }

        if (current.DebtService != 0 || previous is { DebtService: > 0 })
            spending = spending.Add(new("Debt service", current.DebtService - (previous?.DebtService ?? 0)));

        readings.Add(new(MetricId.Revenue, current.Revenue, previous?.Revenue, revenue));
        readings.Add(new(MetricId.Spending, current.Spending, previous?.Spending, spending));
        readings.Add(new(MetricId.BudgetBalance, current.BudgetBalance, previous?.BudgetBalance,
            [.. revenue, .. spending.Select(item => item with { Amount = -item.Amount })]));
    }
}

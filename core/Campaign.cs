using System.Collections.Immutable;
using System.Diagnostics;

namespace Sovereign.Core;

internal enum MonthlyPhase
{
    Decisions,
    DomesticSettlement,
    Politics,
    ForeignEconomies,
    Publication,
    Count,
}

public enum TaxPolicy
{
    Relief,
    Baseline,
    Increase,
}

public readonly record struct CampaignDecision(
    TaxPolicy Tax, TariffPolicy Tariff = TariffPolicy.Standard, ConflictOrder Conflict = ConflictOrder.Hold,
    EventResponse? Event = null, int PolicyId = 0, CampaignAction Outreach = CampaignAction.None,
    DiplomaticOrder? Diplomacy = null, MinisterialOrders Ministers = default, ScheduledConflictOrder? DatedConflict = null,
    MonetaryStance Monetary = MonetaryStance.Maintain);

public sealed record CampaignSpending(
    double Operating, double Program, double Diplomacy, double Events, double Supplies, double Ministerial = 0,
    double DebtService = 0, DebtInterestQuote? DebtPricing = null)
{
    public double Total => Math.Round(Operating + Supplies + Events + Program + Diplomacy + Ministerial + DebtService, 6, MidpointRounding.ToEven);
}

public sealed record BudgetForecast(
    CampaignSpending Spending, double IncomeTax, double ImportDuties, double Revenue, double Balance, double PublicDebt,
    IncomeTaxCollection? IncomeTaxCollection = null, DebtFinancing? Financing = null)
{
    public double PrimaryBalance => Math.Round(Balance + Spending.DebtService, 6, MidpointRounding.ToEven);
}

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
    double EventDemandEffect = 0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    int PolicyId = 0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    double PolicySpending = 0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    double DiplomaticSpending = 0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    double DiplomaticDemandEffect = 0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    MinisterialOrders Ministers = default,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    double MinisterialSpending = 0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    double DebtService = 0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    DebtInterestQuote? DebtPricing = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    IncomeTaxCollection? IncomeTaxCollection = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    DebtFinancing? Financing = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    MonetaryReport? Monetary = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    BankingReport? Banking = null,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    double WageDemandEffect = 0)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public double PrimaryBalance => Math.Round(BudgetBalance + DebtService, 6, MidpointRounding.ToEven);
}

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
    internal const byte SliceContentRulesVersion = 9;
    internal const byte ElectionCampaignRulesVersion = 10;
    internal const byte DiplomacyRulesVersion = 11;
    internal const byte BriefingRulesVersion = 12;
    internal const byte SeasonalCapacityRulesVersion = 13;
    internal const byte SeasonalDemandRulesVersion = 14;
    internal const byte GovernanceRulesVersion = 15;
    internal const byte ProgramScheduleRulesVersion = 16;
    internal const byte CabinetRulesVersion = 17;
    internal const byte DiplomaticScheduleRulesVersion = 18;
    internal const byte ConflictScheduleRulesVersion = 19;
    internal const byte CampaignSetupRulesVersion = 20;
    internal const byte CampaignObjectiveRulesVersion = 21;
    internal const byte ScenarioSelectionRulesVersion = 22;
    internal const byte ForeignPriorityRulesVersion = 23;
    internal const byte GreenTransitionRulesVersion = 24;
    internal const byte DebtServiceRulesVersion = 25;
    internal const byte DebtPricingRulesVersion = 26;
    internal const byte TaxComplianceRulesVersion = 27;
    internal const byte DebtRestructuringRulesVersion = 28;
    internal const byte MonetaryPolicyRulesVersion = 29;
    internal const byte BankingRulesVersion = 30;
    internal const byte IndustrialInputsRulesVersion = 31;
    internal const byte WageRulesVersion = 32;
    internal const byte CapacityInvestmentRulesVersion = 33;
    internal const byte LaborParticipationRulesVersion = 34;
    internal const byte IndustrialImportsRulesVersion = 35;
    internal const byte BankCapitalRulesVersion = 36;
    internal const byte SectorSkillsRulesVersion = 37;
    internal const byte ResourceReservesRulesVersion = 38;
    internal const byte PowerGenerationRulesVersion = 39;
    internal const byte EmissionsRulesVersion = 40;
    internal const byte AgriculturalWaterRulesVersion = 41;
    internal const byte AirPollutionRulesVersion = 42;
    internal const byte CultivableLandRulesVersion = 43;
    internal const byte DrySpellRulesVersion = 44;
    internal const byte WaterEfficiencyRulesVersion = 45;
    internal const byte FuelPriorityRulesVersion = 46;
    internal const byte EnvironmentalNewsRulesVersion = 47;
    internal const byte SolarGenerationRulesVersion = 48;
    internal const byte HydroGenerationRulesVersion = 49;
    internal const byte WindLullRulesVersion = 50;
    internal const byte UtilityResponseRulesVersion = 51;
    internal const byte SolarInvestmentRulesVersion = 52;
    internal const byte EmissionsStandardRulesVersion = 53;
    internal const byte GridStorageRulesVersion = 54;
    internal const byte GrainReserveRulesVersion = 55;
    internal const byte ReserveNewsRulesVersion = 56;
    internal const byte GridReinforcementRulesVersion = 57;
    internal const byte IrrigationRulesVersion = 58;
    internal const byte EnvironmentalLegacyRulesVersion = 59;
    internal const byte CurrentRulesVersion = EnvironmentalLegacyRulesVersion;

    private readonly Scenario scenario;
    private readonly int durationMonths;
    private readonly BalanceRules balanceRules;
    private readonly SliceContent? content;
    private readonly CampaignEvents eventCatalog;
    private readonly ElectionRules? electionRules;
    private readonly DiplomacyRules? diplomacyRules;
    private readonly GovernanceRules? governanceRules;
    private readonly CabinetRules? cabinetRules;
    private readonly AiPolicyCatalog? foreignPolicies;
    private readonly List<CampaignDecision> resolvedDecisions = [];

    private sealed record PreparedDecisions(
        CampaignDecision Decision, PolicyDefinition? Program, EventTurn? Events, DiplomacyTurn? Diplomacy,
        ConflictSnapshot? Conflict, CampaignSpending Spending, GovernancePreview? Governance,
        ImmutableArray<MinisterialTaskResult> MinisterialTasks);

    public Campaign(ulong seed) : this(seed, CurrentRulesVersion)
    {
    }

    public Campaign(ulong seed, CampaignOptions options) : this(seed, CurrentRulesVersion, options: options)
    {
    }

    internal Campaign(
        ulong seed, byte rulesVersion, WorldSnapshot? restored = null, IReadOnlyList<CampaignDecision>? history = null,
        CampaignOptions options = default)
    {
        if (!options.IsValid || rulesVersion < CampaignSetupRulesVersion && options != default ||
            rulesVersion < CampaignObjectiveRulesVersion && options.Challenge != CampaignChallenge.None ||
            !Scenario.IsSupported(options.Scenario, rulesVersion))
            throw new ArgumentException("Choose supported campaign settings.", nameof(options));
        Seed = seed;
        RulesVersion = rulesVersion;
        Options = options;
        scenario = Scenario.Select(options.Scenario);
        durationMonths = options.ResolveDuration(scenario.DurationMonths);
        balanceRules = BalanceRules.V1;
        foreignPolicies = rulesVersion >= ForeignPriorityRulesVersion ? AiPolicyCatalog.V1 : null;
        content = rulesVersion >= SliceContentRulesVersion ? SliceContent.V1 : null;
        Policies = content?.Policies ?? [];
        if (SolarInvestmentModel is { } solarInvestment)
            Policies = Policies.Add(solarInvestment.Program);
        if (EmissionsStandardModel is { } emissionsStandard)
            Policies = Policies.Add(emissionsStandard.Program);
        if (GridStorageModel is { } storage)
            Policies = Policies.Add(storage.Program);
        if (GrainReserveModel is { } grain)
            Policies = Policies.Add(grain.Program);
        if (WaterEfficiencyModel?.IrrigationProgram is { } irrigation)
        {
            if (Policies.Any(policy => policy.Id == irrigation.Id ||
                string.Equals(policy.Title, irrigation.Title, StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("The drip irrigation program duplicates an existing policy.");
            Policies = Policies.Add(irrigation);
        }
        Briefings = rulesVersion >= BriefingRulesVersion ? HarborBriefings.V1 : null;
        eventCatalog = Briefings is { } pack && content is not null
            ? new CampaignEvents([.. content.Events.Definitions, .. pack.Crises.Select(item => item.Event)], scenario.DurationMonths, pack)
            : content?.Events ?? scenario.EventCatalog;
        electionRules = rulesVersion >= ElectionCampaignRulesVersion ? ElectionRules.V1 : null;
        diplomacyRules = rulesVersion >= DiplomacyRulesVersion ? DiplomacyRules.V1 : null;
        governanceRules = rulesVersion >= GovernanceRulesVersion ? GovernanceRules.V1 : null;
        cabinetRules = rulesVersion >= CabinetRulesVersion ? CabinetRules.V1 : null;
        var economy = rulesVersion >= SectorRulesVersion ? Economy.Open(scenario.Economy) : null;
        var politics = rulesVersion >= PoliticsRulesVersion ? Politics.Open(scenario.Politics) : null;
        var conflict = rulesVersion >= ConflictRulesVersion ? Conflict.Open(scenario.Conflict) : null;
        var systems = new CountrySystems(
            economy?.Output ?? scenario.MonthlyOutput, scenario.PublicDebt, null, economy, politics, null, conflict);
        var calendar = new CalendarSnapshot(new DateOnly(scenario.StartYear, scenario.StartMonth, 1), 0, durationMonths);
        var openingWorld = scenario.World.Open(scenario.Id, scenario.Name, calendar, systems, rulesVersion >= ExpandedWorldVersion);
        if (rulesVersion >= EventRulesVersion)
            openingWorld = openingWorld with { Events = CampaignEvents.Open() };
        if (diplomacyRules is not null)
            openingWorld = openingWorld with { Diplomacy = diplomacyRules.Open() };
        if (governanceRules is not null)
            openingWorld = openingWorld with { Governance = governanceRules.Open(options.OpeningPoliticalCapital) };
        if (SupportsProgramSchedule)
            openingWorld = openingWorld with { ProgramSchedule = [] };
        if (SupportsDiplomaticSchedule)
            openingWorld = openingWorld with { DiplomaticSchedule = [] };
        if (SupportsConflictSchedule)
            openingWorld = openingWorld with { ConflictSchedule = [] };
        if (restored is not null)
        {
            WorldSaveValidation.Validate(restored, openingWorld, balanceRules.Ai);
            if ((restored.Governance is null) != (openingWorld.Governance is null) ||
                restored.Calendar.MonthsResolved == 0 && restored.Governance != openingWorld.Governance)
                throw new InvalidDataException("The saved government action budget is invalid.");
            if ((restored.Events is null) != (openingWorld.Events is null))
                throw new InvalidDataException("The save contains unexpected event state.");
            if (restored.Events is { } events)
                eventCatalog.ValidateState(events, restored.Calendar);
            ValidateProgramSchedule(restored);
            ValidateDiplomaticSchedule(restored);
            ValidateConflictSchedule(restored);
            if (restored.PlayerCountry.Systems?.LastReport is { } report &&
                (report.PolicyId != 0 && !Policies.Any(item => item.Id == report.PolicyId && item.Spending == report.PolicySpending) ||
                 report.PolicyId == 0 && report.PolicySpending != 0))
                throw new InvalidDataException("The save contains an invalid settled policy.");
            if (history is null || history.Count != restored.Calendar.MonthsResolved)
                throw new InvalidDataException("The save history does not match the world calendar.");
            if (history.Count > 0 && history[^1].PolicyId != restored.PlayerCountry.Systems!.LastReport!.PolicyId)
                throw new InvalidDataException("The save history does not match the settled policy.");
            ValidateElectionHistory(restored, history);
            ValidateDiplomacyHistory(restored, calendar, history);
            ValidateCabinetReport(restored.PlayerCountry.Systems!.LastReport, history);
            resolvedDecisions.AddRange(history);
        }

        MetricHistory = restored is not null && resolvedDecisions.Count > 0
            ? RestoreMetricHistory(restored, calendar.Month)
            : [CampaignMetrics.Capture(scenario, rulesVersion, (restored ?? openingWorld).PlayerCountry, calendar.Month)];
        Publish(restored ?? openingWorld);
    }

    public WorldSnapshot World { get; private set; } = null!;
    public CampaignSnapshot Snapshot { get; private set; } = null!;
    public CampaignOptions Options { get; }
    public bool SupportsMonetaryPolicy =>
        RulesVersion >= MonetaryPolicyRulesVersion && Options.Scenario == CampaignScenario.GreenTransition;
    private bool UsesIndustrialInputs =>
        RulesVersion >= IndustrialInputsRulesVersion && Options.Scenario == CampaignScenario.GreenTransition;
    private WageRules? WageModel => RulesVersion >= WageRulesVersion && UsesIndustrialInputs ? WageRules.V1 : null;
    private CapacityInvestment? InvestmentModel =>
        RulesVersion >= CapacityInvestmentRulesVersion && UsesIndustrialInputs
            ? RulesVersion >= GridReinforcementRulesVersion ? CapacityInvestment.V2 : CapacityInvestment.V1
            : null;
    private LaborRules? LaborModel => RulesVersion >= LaborParticipationRulesVersion && UsesIndustrialInputs ? LaborRules.V1 : null;
    public ImmutableArray<HouseholdWageIncome> DescribeHouseholdWages() =>
        EconomySnapshot is { Wages: not null } economy ? HouseholdWageRules.V1.Describe(scenario, economy) : [];
    private bool UsesIndustrialImports => RulesVersion >= IndustrialImportsRulesVersion && UsesIndustrialInputs;
    private AgriculturalWaterRules? WaterModel =>
        RulesVersion >= AgriculturalWaterRulesVersion && UsesIndustrialInputs ? AgriculturalWaterRules.V1 : null;

    private DrySpellRules? DrySpellModel =>
        RulesVersion >= DrySpellRulesVersion && UsesIndustrialInputs ? DrySpellRules.V1 : null;

    private WaterEfficiencyRules? WaterEfficiencyModel =>
        RulesVersion >= WaterEfficiencyRulesVersion && UsesIndustrialInputs
            ? RulesVersion >= IrrigationRulesVersion ? WaterEfficiencyRules.V2 : WaterEfficiencyRules.V1
            : null;

    private HydroRules? HydroModel =>
        RulesVersion >= HydroGenerationRulesVersion && UsesIndustrialInputs ? HydroRules.V1 : null;

    private WindLullRules? WindLullModel =>
        RulesVersion >= WindLullRulesVersion && UsesIndustrialInputs ? WindLullRules.V1 : null;

    public (DateOnly Month, decimal WindShare)? ForecastWindLull()
    {
        if (WindLullModel is not { } model)
            return null;
        var calendar = World.Calendar;
        int horizon = Math.Min(3, calendar.MonthsRemaining);
        for (int offset = 0; offset < horizon; offset++)
        {
            var month = calendar.Month.AddMonths(offset);
            if (model.ShareFor(month.Month) is { } share)
                return (month, share);
        }
        return null;
    }

    public ImmutableArray<DroughtOutlookMonth> ForecastDrought()
    {
        if (WaterModel is not { } water || EconomySnapshot is not { } economy || World.Calendar.IsComplete)
            return [];
        decimal farmDemand = (decimal)economy.Sectors.Single(sector => sector.Id == "AGR").Demand;
        return DroughtOutlookRules.V1.Project(World.Calendar, water, economy.Water, farmDemand * water.WaterPerOutput,
            DrySpellModel, WaterEfficiencyModel, HydroModel);
    }

    public decimal PreviewWaterConservation(int policyId) => WaterModel?.Gain(policyId) ?? 0;

    public decimal? PreviewIrrigationInvestment(int policyId)
    {
        var efficiency = WaterEfficiencyModel;
        if (efficiency?.IrrigationProgram?.Id != policyId)
            return null;

        decimal installed = EconomySnapshot?.Water?.ConservationNextMonth ?? 0;
        return efficiency.NextGain(installed, funded: false, programId: policyId) - efficiency.NextGain(installed, funded: false);
    }

    public decimal? PreviewFuelImportPriority(int policyId)
    {
        if (RulesVersion < FuelPriorityRulesVersion || !UsesIndustrialInputs)
            return null;
        var priority = FuelPriorityRules.V1;
        return policyId == priority.ProgramId ? priority.ImportReserveShare : null;
    }

    private UtilityResponseRules? UtilityResponseModel =>
        RulesVersion >= UtilityResponseRulesVersion && UsesIndustrialInputs ? UtilityResponseRules.V1 : null;

    public UtilityResponse? PreviewUtilityResponse(int eventId, int optionId) =>
        UtilityResponseModel?.Find((eventId, optionId));

    private SolarInvestmentRules? SolarInvestmentModel =>
        RulesVersion >= SolarInvestmentRulesVersion && UsesIndustrialInputs ? SolarInvestmentRules.V1 : null;

    public decimal? PreviewSolarInvestment(int programId)
    {
        if (SolarInvestmentModel is not { } model || model.Program.Id != programId)
            return null;
        decimal installed = EconomySnapshot?.Power?.SolarBonusNextMonth ?? 0;
        return model.NextBonus(installed, programId) - installed;
    }

    private EmissionsStandardRules? EmissionsStandardModel =>
        RulesVersion >= EmissionsStandardRulesVersion && UsesIndustrialInputs ? EmissionsStandardRules.V1 : null;

    public decimal? PreviewEmissionsStandard(int programId) =>
        EmissionsStandardModel is { } model && model.Program.Id == programId ? model.PowerEmissionsLimit : null;

    private GridStorageRules? GridStorageModel =>
        RulesVersion >= GridStorageRulesVersion && UsesIndustrialInputs ? GridStorageRules.V1 : null;

    public decimal? PreviewStorageCharge(int programId) =>
        GridStorageModel is { } model && model.Program.Id == programId ? model.ChargeLimit : null;

    private GrainReserveRules? GrainReserveModel =>
        RulesVersion >= GrainReserveRulesVersion && UsesIndustrialInputs ? GrainReserveRules.V1 : null;

    public decimal? PreviewGrainPurchase(int programId) =>
        GrainReserveModel is { } model && model.Program.Id == programId ? model.PurchaseLimit : null;

    public double PreviewCapacityInvestment(PolicyDefinition program)
    {
        if (InvestmentModel is not { } rules)
            return 0;
        double opening = EconomySnapshot!.Sectors.Single(sector => sector.Id == program.SectorId).NextCapacityBonus;
        return Round(rules.BonusNextMonth(opening, program.Id) - rules.BonusNextMonth(opening, 0));
    }

    public double PreviewTraining(PolicyDefinition program)
    {
        if (RulesVersion < SectorSkillsRulesVersion || !UsesIndustrialInputs)
            return 0;
        var definition = scenario.Economy.Sectors.Single(sector => sector.Id == program.SectorId);
        var previous = EconomySnapshot!.Sectors.Single(sector => sector.Id == program.SectorId);
        var funded = SkillRules.V1.Forecast(definition, previous, program.Id, 0);
        if (funded is null)
            return 0;
        var baseline = SkillRules.V1.Forecast(definition, previous, 0, 0)!;
        return Round(funded.NextMonthQualifiedThousands - baseline.NextMonthQualifiedThousands);
    }

    public MonetaryReport? PreviewMonetaryPolicy(MonetaryStance stance)
    {
        ValidateMonetaryStance(stance);
        return ForecastMonetaryPolicy(World.PlayerCountry.Systems!, stance);
    }

    private void ValidateMonetaryStance(MonetaryStance stance)
    {
        if (!Enum.IsDefined(stance) || stance != MonetaryStance.Maintain && (!SupportsMonetaryPolicy || World.Calendar.IsComplete))
            throw new ArgumentOutOfRangeException(nameof(stance), "Choose an available monetary policy.");
    }

    private MonetaryReport? ForecastMonetaryPolicy(CountrySystems opening, MonetaryStance stance) =>
        SupportsMonetaryPolicy ? MonetaryRules.V1.Forecast(opening.LastReport?.Monetary, stance) : null;

    public BankingReport? ForecastBanking()
    {
        var opening = World.PlayerCountry.Systems!;
        return SettleBanking(opening, ForecastMonetaryPolicy(opening, MonetaryStance.Maintain));
    }

    private BankingReport? SettleBanking(CountrySystems opening, MonetaryReport? monetary) =>
        RulesVersion >= BankingRulesVersion && monetary is not null
            ? BankingRules.V1.Settle(opening.LastReport?.Banking, monetary.OpeningRate, MonetaryRules.V1.NeutralRate,
                RulesVersion >= BankCapitalRulesVersion ? BankCapitalRules.V1 : null, opening.Economy!.UnemploymentRate)
            : null;

    public ForeignEconomicPolicy? GetForeignEconomicPolicy(CountryId countryId) =>
        World.GetCountry(countryId).AiEconomy is { } economy ? AiEconomy.Explain(economy, balanceRules.Ai, ForeignProfile(countryId)) : null;

    private AiPolicyProfile ForeignProfile(CountryId country) => foreignPolicies?.Get(country) ?? AiPolicyProfile.Balanced;

    public static string ScenarioName(CampaignScenario selected) => Scenario.Select(selected).Name;

    public static string? ScenarioBriefing(CampaignScenario selected) => selected switch
    {
        CampaignScenario.GreenTransition => GreenTransitionRules.V1.Description,
        CampaignScenario.DebtTrap => $"Lydora opens with higher public debt and operating costs. The base annual interest rate is " +
            $"{DebtTrapRules.V1.AnnualInterestRate:0.0%}. Lenders charge a premium above {DebtPricingRules.V1.PremiumThreshold:0%} of annualized output " +
            $"and force restructuring above {DebtRestructuringRules.V1.LimitRatio:0%}.",
        _ => null,
    };
    public ImmutableArray<CampaignObjective> Objectives => RulesVersion >= CampaignObjectiveRulesVersion
        ? CampaignObjectiveRules.V1.Evaluate(this) : [];
    public CampaignOutcome? Outcome => RulesVersion >= CampaignObjectiveRulesVersion && World.Government is { } government
        ? new(Objectives, government) : null;
    public CampaignLegacyReport? LegacyReport => Outcome is { } outcome ? CampaignLegacyRules.V1.Evaluate(this, outcome) : null;
    public HarborBriefings? Briefings { get; }
    public ImmutableArray<MetricMonth> MetricHistory { get; private set; }
    public EconomySnapshot? EconomySnapshot => World.PlayerCountry.Systems!.Economy;
    public PoliticsSnapshot? PoliticsSnapshot => World.PlayerCountry.Systems!.Politics;
    public TradeSnapshot? TradeSnapshot => World.PlayerCountry.Systems!.Trade;
    public CountryDossier Dossier => scenario.Dossier;
    public bool SupportsTrade => RulesVersion >= TradeRulesVersion;

    public bool SupportsConflict => RulesVersion >= ConflictRulesVersion;
    public bool SupportsConflictSchedule => RulesVersion >= ConflictScheduleRulesVersion;
    public int ConflictOpeningMonth => scenario.Conflict.OpeningMonth;
    public bool CanIssueSupplyOrder => !World.Calendar.IsComplete &&
        World.PlayerCountry.Systems!.Conflict is { Phase: not ConflictPhase.Settled } &&
        World.Calendar.Month.Month >= ConflictOpeningMonth;

    public GovernanceCost ConflictOrderCost(ConflictOrder order) => governanceRules?.ConflictOrders.GetValueOrDefault(order) ?? default;
    public double ExtraSupplySpending => scenario.Conflict.ResupplyCost;

    public IEnumerable<DateOnly> ConflictBookingDates()
    {
        if (!SupportsConflictSchedule || World.Calendar.IsComplete ||
            World.PlayerCountry.Systems!.Conflict is not { Phase: not ConflictPhase.Settled })
            yield break;

        var (start, end) = ConflictBookingWindow(World.Calendar);
        for (var date = start; date < end; date = date.AddDays(1))
            yield return date;
    }

    public ImmutableArray<PolicyDefinition> Policies { get; }
    public ImmutableArray<MinisterDefinition> Ministers => cabinetRules?.Ministers ?? [];
    public ImmutableArray<MinisterialTaskDefinition> MinisterialTasks => cabinetRules?.Tasks ?? [];
    public bool SupportsProgramSchedule => RulesVersion >= ProgramScheduleRulesVersion;
    public PolicyDefinition? ProgramDue => SupportsProgramSchedule
        ? FindProgram(ScheduledProgramFor(World.Calendar.Month).PolicyId)
        : null;
    public ImmutableArray<EventDefinition> EventDefinitions => SupportsEvents ? eventCatalog.Definitions : [];
    public int BalanceVersion => balanceRules.Version;
    public int ContentVersion => content is null ? 0 : SliceContent.Version;
    public bool HasElectionCampaign => electionRules is not null;
    public ImmutableArray<DiplomaticActionDefinition> DiplomaticActions => diplomacyRules?.Actions ?? [];
    public ImmutableArray<AgreementDefinition> DiplomaticAgreements => diplomacyRules?.Agreements ?? [];
    public bool SupportsDiplomaticSchedule => RulesVersion >= DiplomaticScheduleRulesVersion;
    public DiplomaticOrder? DiplomaticOrderDue => GetScheduledDiplomacy(World.Calendar.Month)?.Order;
    public bool CanCampaign => CampaignOpen(World.Calendar.MonthsResolved);
    public ImmutableArray<CampaignActionDefinition> CampaignActions => electionRules?.Actions ?? [];
    public int CampaignCredits => (electionRules?.Credits ?? 0) - resolvedDecisions.Sum(decision => OutreachCost(decision.Outreach));
    public double OppositionPoints => electionRules?.OppositionPoints ?? 0;
    public ImmutableArray<GovernmentTransition> GovernmentOptions =>
        electionRules is not null && PoliticsSnapshot?.Election is { } election ? electionRules.Outcomes(election) : [];

    public EventDefinition GetEventDefinition(int id) => eventCatalog.Get(id);
    internal bool SupportsEvents => RulesVersion >= EventRulesVersion;

    public void ScheduleProgram(DateOnly month, int policyId)
    {
        var calendar = World.Calendar;
        if (!SupportsProgramSchedule || month.Day != 1 || month <= calendar.Month || month >= calendar.MonthAfterCampaign)
            throw new ArgumentOutOfRangeException(nameof(month), "Choose a future month within this campaign.");
        if (!Policies.Any(policy => policy.Id == policyId))
            throw new ArgumentOutOfRangeException(nameof(policyId), "Choose a program to schedule.");

        var schedule = World.ProgramSchedule.Remove(ScheduledProgramFor(month)).Add(new(month, policyId));
        Publish(World with { ProgramSchedule = schedule.Sort((left, right) => left.Month.CompareTo(right.Month)) });
    }

    public void CancelScheduledProgram(DateOnly month)
    {
        if (!SupportsProgramSchedule || ScheduledProgramFor(month) is not { PolicyId: > 0 } scheduled)
            throw new ArgumentOutOfRangeException(nameof(month), "There is no program scheduled for this month.");

        Publish(World with { ProgramSchedule = World.ProgramSchedule.Remove(scheduled) });
    }

    private ScheduledProgram ScheduledProgramFor(DateOnly month) =>
        World.ProgramSchedule.FirstOrDefault(entry => entry.Month == month);

    private PolicyDefinition? FindProgram(int id) => id > 0 ? Policies.FirstOrDefault(policy => policy.Id == id) : null;

    private void ValidateProgramSchedule(WorldSnapshot world)
    {
        var schedule = world.ProgramSchedule;
        if (schedule.IsDefault == SupportsProgramSchedule || !schedule.IsDefault &&
            (schedule.Any(entry => entry.Month.Day != 1 || entry.Month < world.Calendar.Month ||
                entry.Month >= world.Calendar.MonthAfterCampaign || !Policies.Any(policy => policy.Id == entry.PolicyId)) ||
             !schedule.Select(entry => entry.Month).SequenceEqual(schedule.Select(entry => entry.Month).Distinct().Order())))
            throw new InvalidDataException("The saved program schedule is invalid.");
    }

    public ScheduledDiplomaticOrder? GetScheduledDiplomacy(DateOnly month) => SupportsDiplomaticSchedule
        ? World.DiplomaticSchedule.FirstOrDefault(booking => booking.Month == month)
        : null;

    public string? DiplomacyBookingBlockedReason(DateOnly month, DiplomaticOrder order)
    {
        var calendar = World.Calendar;
        if (!SupportsDiplomaticSchedule || diplomacyRules is null)
            return "Diplomatic scheduling is unavailable in this campaign.";
        if (month.Day != 1 || month <= calendar.Month || month >= calendar.MonthAfterCampaign)
            return "Choose a future month within this campaign.";

        return diplomacyRules.BookingBlockedReason(month, MonthsUntil(month, calendar.MonthAfterCampaign), order);
    }

    public void ScheduleDiplomacy(DateOnly month, DiplomaticOrder order)
    {
        if (DiplomacyBookingBlockedReason(month, order) is { } blocked)
            throw new ArgumentException(blocked, nameof(order));

        var schedule = World.DiplomaticSchedule.RemoveAll(booking => booking.Month == month).Add(new(month, order));
        Publish(World with { DiplomaticSchedule = schedule.Sort((left, right) => left.Month.CompareTo(right.Month)) });
    }

    public void CancelScheduledDiplomacy(DateOnly month)
    {
        var scheduled = GetScheduledDiplomacy(month) ??
            throw new ArgumentOutOfRangeException(nameof(month), "There is no diplomatic order scheduled for this month.");
        Publish(World with { DiplomaticSchedule = World.DiplomaticSchedule.Remove(scheduled) });
    }

    private void ValidateDiplomaticSchedule(WorldSnapshot world)
    {
        var schedule = world.DiplomaticSchedule;
        var calendar = world.Calendar;
        DateOnly end = calendar.MonthAfterCampaign;
        if (schedule.IsDefault == SupportsDiplomaticSchedule || !schedule.IsDefault &&
            (schedule.Any(booking => booking is null || booking.Month.Day != 1 || booking.Month < calendar.Month ||
                booking.Month >= end || diplomacyRules!.BookingBlockedReason(booking.Month,
                    MonthsUntil(booking.Month, end), booking.Order) is not null) ||
             !schedule.Select(booking => booking.Month).SequenceEqual(schedule.Select(booking => booking.Month).Distinct().Order())))
            throw new InvalidDataException("The saved diplomatic schedule is invalid.");
    }

    private static int MonthsUntil(DateOnly month, DateOnly end) => (end.Year - month.Year) * 12 + end.Month - month.Month;

    public void ScheduleConflictOrder(DateOnly date, ConflictOrder order)
    {
        var (start, end) = ConflictBookingWindow(World.Calendar);
        if (!SupportsConflictSchedule || World.PlayerCountry.Systems!.Conflict is not { Phase: not ConflictPhase.Settled } ||
            date < start || date >= end)
            throw new ArgumentOutOfRangeException(nameof(date), "Choose a date within the West Ridge dispute.");
        if (!IsBookableConflictOrder(order))
            throw new ArgumentOutOfRangeException(nameof(order), "Choose extra supplies or a ceasefire proposal.");

        var schedule = World.ConflictSchedule.RemoveAll(item => SameMonth(item.Date, date)).Add(new(date, order));
        Publish(World with { ConflictSchedule = schedule.Sort((left, right) => left.Date.CompareTo(right.Date)) });
    }

    public ScheduledConflictOrder? ConflictOrderBookedFor(DateOnly month)
    {
        if (SupportsConflictSchedule)
        {
            foreach (var booking in World.ConflictSchedule)
                if (SameMonth(booking.Date, month))
                    return booking;
        }
        return null;
    }

    public void CancelScheduledConflictOrder(DateOnly month)
    {
        var booking = ConflictOrderBookedFor(month) ??
            throw new ArgumentOutOfRangeException(nameof(month), "There is no West Ridge order booked for this month.");
        Publish(World with { ConflictSchedule = World.ConflictSchedule.Remove(booking) });
    }

    private (DateOnly Start, DateOnly End) ConflictBookingWindow(CalendarSnapshot calendar)
    {
        var opening = new DateOnly(scenario.StartYear, ConflictOpeningMonth, 1);
        var end = opening.AddDays(scenario.Conflict.MaximumDays);
        return (calendar.Month > opening ? calendar.Month : opening,
            calendar.MonthAfterCampaign < end ? calendar.MonthAfterCampaign : end);
    }

    private static bool SameMonth(DateOnly first, DateOnly second) => first.Year == second.Year && first.Month == second.Month;

    private static bool IsBookableConflictOrder(ConflictOrder order) => order is ConflictOrder.Resupply or ConflictOrder.SeekCeasefire;

    private void ValidateConflictSchedule(WorldSnapshot world)
    {
        var schedule = world.ConflictSchedule;
        var (start, end) = ConflictBookingWindow(world.Calendar);
        if (schedule.IsDefault == SupportsConflictSchedule || !schedule.IsDefaultOrEmpty &&
            (world.PlayerCountry.Systems!.Conflict is not { Phase: not ConflictPhase.Settled } ||
             schedule.Any(item => item.Date < start || item.Date >= end || !IsBookableConflictOrder(item.Order)) ||
             !schedule.Select(item => item.Date.Month).SequenceEqual(schedule.Select(item => item.Date.Month).Distinct().Order())))
            throw new InvalidDataException("The saved West Ridge schedule is invalid.");
    }

    internal void ValidatePendingDecision(CampaignDecision decision)
    {
        if (decision.DatedConflict is not null)
            throw new ArgumentException("Pending West Ridge bookings belong to the campaign schedule.", nameof(decision));
        ValidateDecision(decision, includeBooking: decision.PolicyId != 0 || decision.Diplomacy is not null ||
            decision.Conflict != ConflictOrder.Hold || decision.Ministers != default);
    }

    private (CampaignDecision Decision, PolicyDefinition? Program, GovernancePreview? Governance,
        ImmutableArray<MinisterialTaskResult> MinisterialTasks, ConflictSnapshot? DatedTheater) ValidateDecision(
        CampaignDecision decision, bool includeBooking = true)
    {
        if (!Enum.IsDefined(decision.Tax) || !Enum.IsDefined(decision.Tariff) ||
            (!SupportsTrade && decision.Tariff != TariffPolicy.Standard) ||
            !Enum.IsDefined(decision.Conflict) || (!SupportsConflict && decision.Conflict != ConflictOrder.Hold))
            throw new ArgumentOutOfRangeException(nameof(decision), "Choose an available tax, tariff, and supply policy.");
        ValidateMonetaryStance(decision.Monetary);

        eventCatalog.ValidateResponse(World.Events, decision.Event);
        ValidateOutreach(decision.Outreach);
        var diplomacy = decision.Diplomacy ?? (includeBooking ? DiplomaticOrderDue : null);
        ValidateDiplomacy(diplomacy, fromBooking: decision.Diplomacy is null);
        if (World.Calendar.IsComplete && decision.Ministers != default)
            throw new ArgumentException("The campaign is complete.", nameof(decision));
        var tasks = PreviewMinisterialTasks(decision.Ministers);
        var program = decision.PolicyId == 0 ? (includeBooking ? ProgramDue : null) : FindProgram(decision.PolicyId)
            ?? throw new ArgumentOutOfRangeException(nameof(decision), "Unknown policy.");
        decision = decision with { PolicyId = program?.Id ?? 0, Diplomacy = diplomacy, DatedConflict = DatedOrder(decision, includeBooking) };
        var datedTheater = ForecastDatedTheater(decision.DatedConflict);
        var governance = PreviewGovernance(decision, program, tasks, datedTheater);
        if (governance?.BlockedReason is { } reason)
            throw new GovernanceBudgetException(reason);
        return (decision, program, governance, tasks, datedTheater);
    }

    public GovernancePreview? PreviewGovernance(CampaignDecision decision)
    {
        decision = decision with { Diplomacy = decision.Diplomacy ?? DiplomaticOrderDue, DatedConflict = DatedOrder(decision, true) };
        return PreviewGovernance(decision,
            decision.PolicyId == 0 ? ProgramDue : FindProgram(decision.PolicyId),
            PreviewMinisterialTasks(decision.Ministers), ForecastDatedTheater(decision.DatedConflict));
    }

    private ScheduledConflictOrder? DatedOrder(CampaignDecision decision, bool includeBooking)
    {
        if (decision.DatedConflict is { } dated)
        {
            var (start, end) = ConflictBookingWindow(World.Calendar);
            if (!SupportsConflictSchedule || !CanIssueSupplyOrder || decision.Conflict != ConflictOrder.Hold ||
                !SameMonth(dated.Date, World.Calendar.Month) || dated.Date < start || dated.Date >= end ||
                !IsBookableConflictOrder(dated.Order))
                throw new ArgumentException("The dated West Ridge order is invalid.", nameof(decision));
            return dated;
        }
        return includeBooking && decision.Conflict == ConflictOrder.Hold ? ConflictOrderBookedFor(World.Calendar.Month) : null;
    }

    public ScheduledConflictResult? PreviewScheduledConflictOrder(ConflictOrder immediate) =>
        immediate == ConflictOrder.Hold
            ? ForecastDatedTheater(ConflictOrderBookedFor(World.Calendar.Month))?.LastReport?.ScheduledOrder
            : null;

    private ConflictSnapshot? ForecastDatedTheater(ScheduledConflictOrder? booking)
    {
        if (booking is null)
            return null;
        var theater = World.PlayerCountry.Systems!.Conflict!;
        var calendar = World.Calendar;
        bool pact = World.Diplomacy!.Agreements.Any(item => item.Kind == AgreementKind.NonAggression &&
            item.Partner == theater.RivalId && item.Starts <= calendar.Month &&
            (item.Expires is null || item.Expires > calendar.Month));
        return Conflict.Advance(scenario.Conflict, theater, calendar, ConflictOrder.Hold, balanceRules.Conflict, pact, booking);
    }

    public ImmutableArray<MinisterialTaskResult> PreviewMinisterialTasks(MinisterialOrders orders)
    {
        if (orders == default)
            return [];
        return cabinetRules?.Forecast(orders) ??
            throw new ArgumentException("Ministerial actions are unavailable in this campaign.", nameof(orders));
    }

    private GovernancePreview? PreviewGovernance(CampaignDecision decision, PolicyDefinition? program,
        ImmutableArray<MinisterialTaskResult> tasks, ConflictSnapshot? datedTheater)
    {
        if (governanceRules is null || World.Governance is not { } state || World.Calendar.IsComplete)
            return null;

        GovernanceCost taskCost = default;
        foreach (var result in tasks)
            taskCost += result.Task.Cost;
        var conflictCost = datedTheater?.LastReport?.ScheduledOrder is { Applied: true } scheduled
            ? scheduled.Booking.Order : decision.Conflict;
        return governanceRules.Preview(state, program, decision.Diplomacy,
            CanIssueSupplyOrder ? conflictCost : ConflictOrder.Hold, taskCost);
    }

    private void ValidateOutreach(CampaignAction action)
    {
        if (action != CampaignAction.None && (!CanCampaign || OutreachCost(action) > CampaignCredits))
            throw new ArgumentException("The campaign action is unavailable or exceeds the remaining campaign credits.", nameof(action));
    }

    public DiplomaticPreview PreviewDiplomacy(DiplomaticOrder order) =>
        diplomacyRules is not null && World.Diplomacy is { } state && !World.Calendar.IsComplete
            ? diplomacyRules.Preview(state, World.Calendar.Month, World.Calendar.MonthsRemaining, order)
            : new("Diplomatic orders are unavailable in this campaign.", null);

    public ImmutableArray<SeasonalAdjustment> GetSeasonalAdjustments(DateOnly month)
    {
        if (RulesVersion < SeasonalCapacityRulesVersion)
            return [];

        var adjustments = scenario.SeasonalAdjustments.Where(effect => effect.Month == month.Month);
        return RulesVersion >= SeasonalDemandRulesVersion
            ? [.. adjustments]
            : [.. adjustments.Where(effect => effect.CapacityChange != 0).Select(effect => effect with { DemandChange = 0 })];
    }

    private void ValidateDiplomacy(DiplomaticOrder? order, bool fromBooking)
    {
        if (order is not { } selected || PreviewDiplomacy(selected).BlockedReason is not { } reason)
            return;
        if (fromBooking)
            throw new ScheduledDiplomacyException($"Scheduled diplomatic order blocked. {reason}");
        throw new ArgumentException(reason, nameof(order));
    }

    public WorldSnapshot CompleteGovernment(int chosenPartner)
    {
        if (!World.Calendar.IsComplete || World.Government is not null || electionRules is null)
            throw new InvalidOperationException("There is no open government formation.");

        var outcome = GovernmentOptions.FirstOrDefault(option => option.ChosenPartner == chosenPartner)
            ?? throw new ArgumentOutOfRangeException(nameof(chosenPartner), "The selected agreement cannot form a government.");
        var news = World.Events is { } state ? eventCatalog.RecordHandover(state, outcome) : null;
        Publish(World with { Government = outcome, Events = news });
        return World;
    }

    public byte RulesVersion { get; }
    internal ulong Seed { get; }
    internal IReadOnlyList<CampaignDecision> ResolvedDecisions => resolvedDecisions;

    public CampaignSnapshot EndMonth(TaxPolicy policy) => EndMonth(new CampaignDecision(policy));

    public double IncomeTaxRate(TaxPolicy policy) => policy switch
    {
        TaxPolicy.Relief => scenario.DefaultTaxRate - balanceRules.IncomeTaxStep,
        TaxPolicy.Baseline => scenario.DefaultTaxRate,
        TaxPolicy.Increase => scenario.DefaultTaxRate + balanceRules.IncomeTaxStep,
        _ => throw new ArgumentOutOfRangeException(nameof(policy)),
    };

    public CampaignSnapshot EndMonth(CampaignDecision decision)
    {
        AdvanceMonth(decision);
        return Snapshot;
    }

    public CampaignSpending PreviewSpending(CampaignDecision decision) => PrepareDecisions(World, decision).Spending;

    public BudgetForecast ForecastBudget(CampaignDecision decision)
    {
        var before = World;
        var prepared = PrepareDecisions(before, decision);
        var (_, _, _, report) = ResolveDomesticMonth(before, prepared, demandShock: 0);
        return new(prepared.Spending, Round(report.Revenue - report.TariffRevenue), report.TariffRevenue,
            report.Revenue, report.BudgetBalance, ClosingDebt(before.PlayerCountry.Systems!, report),
            report.IncomeTaxCollection, report.Financing);
    }

    public TradeForecast ForecastTrade(CampaignDecision decision)
    {
        if (!SupportsTrade)
            throw new InvalidOperationException("This campaign does not support trade.");

        var before = World;
        var prepared = PrepareDecisions(before, decision);
        var (_, economy, trade, _) = ResolveDomesticMonth(before, prepared, demandShock: 0);
        return new(trade!, economy!);
    }

    private DebtFinancing? SettleFinancing(CountrySystems opening, double balance) =>
        RulesVersion >= DebtRestructuringRulesVersion && Options.Scenario == CampaignScenario.DebtTrap
            ? DebtRestructuringRules.V1.Settle(opening.MonthlyOutput, Round(opening.PublicDebt - balance))
            : null;

    private static double ClosingDebt(CountrySystems opening, MonthlyReport report) =>
        Round(opening.PublicDebt - report.BudgetBalance - (report.Financing?.WriteDown ?? 0));

    private IncomeTaxCollection? CollectIncomeTax(double assessed, CountrySystems opening, TaxPolicy policy) =>
        RulesVersion >= TaxComplianceRulesVersion && Options.Scenario == CampaignScenario.DebtTrap
            ? TaxComplianceRules.V1.Collect(assessed, opening.Politics!.NationalApproval, policy)
            : null;

    private DebtInterestQuote? DebtPricing(CountrySystems opening) =>
        RulesVersion >= DebtPricingRulesVersion && Options.Scenario == CampaignScenario.DebtTrap
            ? DebtPricingRules.V1.Quote(opening.PublicDebt, opening.MonthlyOutput, DebtTrapRules.V1.AnnualInterestRate)
            : null;

    private double DebtService(double openingDebt, DebtInterestQuote? pricing) =>
        RulesVersion >= DebtServiceRulesVersion && Options.Scenario == CampaignScenario.DebtTrap
            ? Round(Math.Max(0, openingDebt) * (pricing?.AnnualRate ?? DebtTrapRules.V1.AnnualInterestRate) / 12)
            : 0;

    private PreparedDecisions PrepareDecisions(WorldSnapshot before, CampaignDecision decision)
    {
        var calendar = before.Calendar;
        if (calendar.IsComplete)
            throw new InvalidOperationException("This campaign is complete.");

        var (effective, program, governance, tasks, datedTheater) = ValidateDecision(decision);
        var eventTurn = before.Events is { } events ? eventCatalog.Begin(events, calendar, decision.Event) : null;
        var diplomaticTurn = diplomacyRules?.Resolve(before.Diplomacy!, calendar.Month,
            calendar.MonthsRemaining, effective.Diplomacy);
        var conflict = datedTheater ?? (before.PlayerCountry.Systems!.Conflict is { } theater
            ? Conflict.Advance(scenario.Conflict, theater, calendar, decision.Conflict, balanceRules.Conflict,
                diplomaticTurn?.HasPact(theater.RivalId) == true)
            : null);
        double supplies = conflict?.LastReport is { } conflictReport && conflictReport.Month == calendar.Month
            ? conflictReport.Cost
            : 0;
        var opening = before.PlayerCountry.Systems!;
        var debtPricing = DebtPricing(opening);
        return new(effective, program, eventTurn, diplomaticTurn, conflict, new CampaignSpending(scenario.MonthlySpending,
            program?.Spending ?? 0, diplomaticTurn?.Spending ?? 0, eventTurn?.Spending ?? 0, supplies,
            MinisterialSpending(tasks), DebtService(opening.PublicDebt, debtPricing), debtPricing), governance, tasks);
    }

    private (double Output, EconomySnapshot? Economy, TradeSnapshot? Trade, MonthlyReport Report) ResolveDomesticMonth(
        WorldSnapshot before, PreparedDecisions prepared, double demandShock)
    {
        var calendar = before.Calendar;
        var (decision, program, eventTurn, diplomaticTurn, _, spending, _, tasks) = prepared;
        double taxRate = IncomeTaxRate(decision.Tax);
        var systems = before.PlayerCountry.Systems!;
        double taxDemandEffect = Round((scenario.DefaultTaxRate - taxRate) * scenario.DemandResponseToTax);
        double eventDemand = eventTurn?.DemandGrowth ?? 0;
        double diplomaticDemand = diplomaticTurn?.DemandGrowth ?? 0;
        var monetary = ForecastMonetaryPolicy(systems, decision.Monetary);
        var banking = SettleBanking(systems, monetary);
        var wageRules = WageModel;
        double wageDemand = wageRules?.DemandFromWages(systems.Economy?.Wages) ?? 0;
        double growthRate = scenario.BaseGrowthRate + taxDemandEffect + demandShock + eventDemand + diplomaticDemand +
            (monetary?.DemandEffect ?? 0) + (banking?.DemandEffect ?? 0) + wageDemand;
        var tradeMonth = SupportsTrade
            ? new TradeMonth(scenario.Trade, before, decision.Tariff, balanceRules.TradeDistanceKilometers, program, diplomaticTurn)
            : null;
        ImmutableArray<SeasonalAdjustment> previousSeason = calendar.MonthsResolved == 0
            ? [] : GetSeasonalAdjustments(calendar.Month.AddMonths(-1));
        var powerRules = RulesVersion >= PowerGenerationRulesVersion && UsesIndustrialInputs ? PowerRules.V1 : null;
        if (powerRules is not null && PreviewFuelImportPriority(program?.Id ?? 0) is { } fuelShare)
            powerRules = powerRules with { FuelImportReserveShare = fuelShare };

        var utilityResponse = UtilityResponseModel?.Find(eventTurn?.SelectedChoice);
        if (powerRules is not null && utilityResponse is { StandbyCapacity: > 0 })
            powerRules = powerRules with { ThermalCapacity = powerRules.ThermalCapacity + utilityResponse.StandbyCapacity };

        var solarRules = RulesVersion >= SolarGenerationRulesVersion && UsesIndustrialInputs ? SolarRules.V1 : null;
        decimal openingSolarBonus = systems.Economy?.Power?.SolarBonusNextMonth ?? 0;
        if (solarRules is not null && openingSolarBonus > 0)
            solarRules = solarRules with { Capacity = solarRules.Capacity + openingSolarBonus };
        decimal nextSolarBonus = SolarInvestmentModel?.NextBonus(openingSolarBonus, program?.Id ?? 0) ?? 0;

        EconomySnapshot? economy = systems.Economy is { } previous
            ? Economy.Resolve(scenario.Economy, previous, growthRate, tradeMonth, program,
                GetSeasonalAdjustments(calendar.Month), previousSeason, tasks, UsesIndustrialInputs ? IndustrialInputs.V1 : null,
                wageRules, InvestmentModel, LaborModel, UsesIndustrialImports ? IndustrialImportRules.V1.MaximumShare : 0,
                RulesVersion >= SectorSkillsRulesVersion && UsesIndustrialInputs ? SkillRules.V1 : null,
                RulesVersion >= ResourceReservesRulesVersion && UsesIndustrialInputs ? ResourceRules.V1 : null,
                powerRules, calendar.Month.Month, WaterModel,
                RulesVersion >= AirPollutionRulesVersion && UsesIndustrialInputs ? AirPollutionRules.V1 : null,
                RulesVersion >= CultivableLandRulesVersion && UsesIndustrialInputs ? CultivableLandRules.V1 : null,
                DrySpellModel?.RechargeMultiplier(calendar.Month.Month) ?? 1, WaterEfficiencyModel,
                solarRules, HydroModel, WindLullModel?.ShareFor(calendar.Month.Month), utilityResponse, nextSolarBonus,
                PreviewEmissionsStandard(program?.Id ?? 0), GridStorageModel, GrainReserveModel)
            : null;
        if (RulesVersion >= EmissionsRulesVersion && economy?.Power is not null)
            economy = economy with { Emissions = EmissionsRules.V1.Account(economy) };
        double output = economy?.Output ?? Round(systems.MonthlyOutput * (1 + growthRate));
        var trade = tradeMonth?.Snapshot();
        double tariffRevenue = trade?.TariffRevenue ?? 0;
        double assessed = Round(output * taxRate);
        var collection = CollectIncomeTax(assessed, systems, decision.Tax);
        double revenue = Round((collection?.Collected ?? assessed) + tariffRevenue);
        double balance = Round(revenue - spending.Total);
        var financing = SettleFinancing(systems, balance);
        var report = new MonthlyReport(
            calendar.Month, Round(taxRate), scenario.BaseGrowthRate, taxDemandEffect, demandShock,
            revenue, spending.Total, balance, tariffRevenue, spending.Supplies, spending.Events, eventDemand, decision.PolicyId,
            spending.Program, spending.Diplomacy, diplomaticDemand, decision.Ministers, spending.Ministerial,
            spending.DebtService, spending.DebtPricing, collection, financing, monetary, banking, wageDemand);
        return (output, economy, trade, report);
    }

    public WorldSnapshot AdvanceMonth(CampaignDecision decision) => AdvanceMonth(decision, Span<long>.Empty);

    internal WorldSnapshot AdvanceMonth(CampaignDecision decision, Span<long> timings)
    {
        if (!timings.IsEmpty && timings.Length != (int)MonthlyPhase.Count)
            throw new ArgumentException("Provide one timing slot per monthly phase.", nameof(timings));

        long start = timings.IsEmpty ? 0 : Stopwatch.GetTimestamp();
        var before = World;
        var calendar = before.Calendar;
        var nextCalendar = calendar.Advance();
        var prepared = PrepareDecisions(before, decision);
        var (effective, _, eventTurn, diplomaticTurn, conflict, _, governance, _) = prepared;
        decision = effective;
        var country = before.PlayerCountry;
        var systems = country.Systems!;
        RecordPhase(timings, MonthlyPhase.Decisions, ref start);
        double demandShock = Round((MonthlySample(Seed, calendar.MonthsResolved) * 2 - 1) * scenario.MonthlyDemandShock * Options.DemandVolatility);
        var (output, economy, trade, report) = ResolveDomesticMonth(before, prepared, demandShock);
        RecordPhase(timings, MonthlyPhase.DomesticSettlement, ref start);
        var politics = systems.Politics is { } previousPolitics && systems.Economy is { } previousEconomy && economy is not null
            ? Politics.Resolve(scenario, previousPolitics, previousEconomy, economy, report,
                electionDue: nextCalendar.IsComplete && electionRules is null)
            : null;
        if (politics is not null && nextCalendar.IsComplete && electionRules is not null)
        {
            var actions = resolvedDecisions.Select(item => item.Outreach).Append(decision.Outreach);
            politics = politics with { Election = Politics.HoldContestedElection(scenario.Politics, politics.Groups, electionRules, actions) };
        }
        var updatedCountry = country with
        {
            Systems = new CountrySystems(output, ClosingDebt(systems, report), report, economy, politics, trade, conflict),
        };

        RecordPhase(timings, MonthlyPhase.Politics, ref start);

        var countries = before.Countries.ToBuilder();
        for (int index = 0; index < countries.Count; index++)
        {
            var current = countries[index];
            if (current.Id == country.Id)
                countries[index] = updatedCountry;
            else if (current.AiEconomy is not null)
            {
                ulong countrySeed = Seed ^ unchecked((ulong)current.Id.Value * 0xD6E8FEB86659FD93UL);
                double shock = (MonthlySample(countrySeed, calendar.MonthsResolved) * 2 - 1) * balanceRules.Ai.MonthlyShock;
                countries[index] = AiEconomy.Advance(current, shock, balanceRules.Ai, ForeignProfile(current.Id));
            }
        }

        RecordPhase(timings, MonthlyPhase.ForeignEconomies, ref start);

        var nextWorld = before with
        {
            Calendar = nextCalendar, Countries = countries.MoveToImmutable(), Diplomacy = diplomaticTurn?.Next,
            Governance = governanceRules?.Settle(governance!, politics!.NationalApproval),
            ProgramSchedule = SupportsProgramSchedule
                ? before.ProgramSchedule.Remove(ScheduledProgramFor(calendar.Month))
                : default,
            DiplomaticSchedule = SupportsDiplomaticSchedule
                ? before.DiplomaticSchedule.RemoveAll(booking => booking.Month == calendar.Month)
                : default,
            ConflictSchedule = !SupportsConflictSchedule ? default : conflict?.Phase == ConflictPhase.Settled
                ? [] : before.ConflictSchedule.RemoveAll(booking => SameMonth(booking.Date, calendar.Month)),
        };
        var nextEvents = eventTurn is null ? null : eventCatalog.Finish(eventTurn, calendar.Month, nextWorld,
            includeEnvironmentNews: RulesVersion >= EnvironmentalNewsRulesVersion,
            includeReserveNews: RulesVersion >= ReserveNewsRulesVersion);
        var metrics = CampaignMetrics.Capture(scenario, RulesVersion, updatedCountry, calendar.Month, country);
        resolvedDecisions.Add(decision);
        MetricHistory = MetricHistory.Add(metrics);
        Publish(nextWorld with { Events = nextEvents });
        RecordPhase(timings, MonthlyPhase.Publication, ref start);
        return World;
    }

    private static void RecordPhase(Span<long> timings, MonthlyPhase phase, ref long start)
    {
        if (timings.IsEmpty)
            return;

        long now = Stopwatch.GetTimestamp();
        timings[(int)phase] = now - start;
        start = now;
    }

    private ImmutableArray<MetricMonth> RestoreMetricHistory(WorldSnapshot restored, DateOnly openingMonth)
    {
        // Older saves already carry the seed and resolved decisions. Replay the earlier turns under
        // their original rules and read the last month from the authoritative saved world.
        var replay = new Campaign(Seed, RulesVersion, options: Options);
        try
        {
            for (int index = 0; index < resolvedDecisions.Count - 1; index++)
                replay.AdvanceMonth(resolvedDecisions[index]);
        }
        catch (ArgumentException error)
        {
            throw new InvalidDataException("The save contains an invalid resolved decision.", error);
        }

        if (governanceRules is not null)
        {
            var lastDecision = resolvedDecisions[^1];
            GovernancePreview preview;
            try
            {
                preview = replay.PreviewGovernance(lastDecision)!;
            }
            catch (ArgumentException error)
            {
                throw new InvalidDataException("The save contains an invalid resolved decision.", error);
            }
            double approval = restored.PlayerCountry.Systems!.Politics!.NationalApproval;
            if (!double.IsFinite(approval) || approval is < 0 or > 100 || preview.BlockedReason is not null ||
                restored.Governance != governanceRules.Settle(preview, approval))
                throw new InvalidDataException("The saved government action budget is invalid.");
            if (SupportsConflictSchedule)
            {
                var conflictReport = restored.PlayerCountry.Systems.Conflict?.LastReport;
                var outcome = conflictReport?.Month == replay.World.Calendar.Month ? conflictReport.ScheduledOrder : null;
                var forecast = replay.ForecastDatedTheater(lastDecision.DatedConflict)?.LastReport;
                if (outcome != forecast?.ScheduledOrder ||
                    forecast is not null && restored.PlayerCountry.Systems.LastReport!.ConflictSpending != forecast.Cost)
                    throw new InvalidDataException("The saved West Ridge order does not match its resolved result.");
            }
        }

        var lastReport = restored.PlayerCountry.Systems!.LastReport!;
        var opening = replay.World.PlayerCountry.Systems!;
        var pricing = DebtPricing(opening);
        if (lastReport.DebtPricing != pricing || lastReport.DebtService != DebtService(opening.PublicDebt, pricing))
            throw new InvalidDataException("The saved debt service does not match the opening fiscal position.");

        var lastTaxPolicy = resolvedDecisions[^1].Tax;
        var collection = CollectIncomeTax(
            Round(restored.PlayerCountry.Systems.MonthlyOutput * IncomeTaxRate(lastTaxPolicy)), opening, lastTaxPolicy);
        if (lastReport.IncomeTaxCollection != collection ||
            collection is not null && lastReport.Revenue != Round(collection.Collected + lastReport.TariffRevenue))
            throw new InvalidDataException("The saved income tax collection does not match the resolved tax policy.");

        var financing = SettleFinancing(opening, lastReport.BudgetBalance);
        if (lastReport.Financing != financing ||
            financing is not null && restored.PlayerCountry.Systems.PublicDebt != ClosingDebt(opening, lastReport))
            throw new InvalidDataException("The saved financing result does not match the settled budget.");

        var stance = resolvedDecisions[^1].Monetary;
        var monetary = ForecastMonetaryPolicy(opening, stance);
        if (!SupportsMonetaryPolicy && stance != MonetaryStance.Maintain ||
            lastReport.Monetary != monetary)
            throw new InvalidDataException("The saved monetary policy does not match the resolved decision.");
        if (lastReport.Banking != SettleBanking(opening, monetary))
            throw new InvalidDataException("The saved banking results do not match the opening rate and balances.");

        var savedEconomy = restored.PlayerCountry.Systems.Economy!;
        if (UsesIndustrialInputs)
        {
            CountrySystems reconstructedSystems;
            try
            {
                reconstructedSystems = replay.AdvanceMonth(resolvedDecisions[^1]).PlayerCountry.Systems!;
            }
            catch (ArgumentException error)
            {
                throw new InvalidDataException("The saved industrial production has an invalid decision.", error);
            }
            var reconstructed = reconstructedSystems.Economy!;
            if (!savedEconomy.Sectors.SequenceEqual(reconstructed.Sectors) || savedEconomy.Wages != reconstructed.Wages ||
                savedEconomy.CorePrices != reconstructed.CorePrices ||
                savedEconomy.Labor != reconstructed.Labor || savedEconomy.Power != reconstructed.Power ||
                savedEconomy.Emissions != reconstructed.Emissions || savedEconomy.Water != reconstructed.Water ||
                savedEconomy.Air != reconstructed.Air || savedEconomy.Land != reconstructed.Land ||
                savedEconomy.UnemploymentRate != reconstructed.UnemploymentRate ||
                lastReport.WageDemandEffect != (WageModel?.DemandFromWages(opening.Economy?.Wages) ?? 0))
                throw new InvalidDataException("The saved industrial production does not match the settled inputs.");
            if (UsesIndustrialImports)
            {
                var savedTrade = restored.PlayerCountry.Systems.Trade!;
                var reconstructedTrade = reconstructedSystems.Trade!;
                if ((savedTrade with { Flows = [] }) != (reconstructedTrade with { Flows = [] }) ||
                    !savedTrade.Flows.SequenceEqual(reconstructedTrade.Flows))
                    throw new InvalidDataException("The saved trade does not match industrial imports.");
            }
            return replay.MetricHistory;
        }
        if (savedEconomy.Sectors.Any(sector =>
                sector.Inventory is not null || sector.NominalWageIndex is not null || sector.NextCapacityBonus != 0 ||
                sector.Skills is not null || sector.Reserve is not null || sector.FuelReserved != 0 || sector.Grain is not null) ||
            savedEconomy.Power is not null || savedEconomy.Emissions is not null || savedEconomy.Water is not null ||
            savedEconomy.Air is not null || savedEconomy.Land is not null || savedEconomy.Wages is not null || savedEconomy.CorePrices is not null || savedEconomy.Labor is not null ||
            lastReport.WageDemandEffect != 0)
            throw new InvalidDataException("The saved campaign does not support these production and wage rules.");

        return replay.MetricHistory.Add(CampaignMetrics.Capture(
            scenario, RulesVersion, restored.PlayerCountry, openingMonth, replay.World.PlayerCountry));
    }

    private bool CampaignOpen(int monthsResolved) => electionRules is not null &&
        monthsResolved >= durationMonths - electionRules.CampaignMonths && monthsResolved < durationMonths;

    private int OutreachCost(CampaignAction id) => id == CampaignAction.None ? 0 :
        CampaignActions.FirstOrDefault(action => action.Id == id)?.Cost ??
        throw new ArgumentOutOfRangeException(nameof(id), "Unknown campaign action.");

    private static double MinisterialSpending(ImmutableArray<MinisterialTaskResult> tasks) =>
        tasks.IsEmpty ? 0 : Round(tasks.Sum(task => task.NetSpending));

    private void ValidateCabinetReport(MonthlyReport? report, IReadOnlyList<CampaignDecision> history)
    {
        if (report is null || history.Count == 0)
            return;
        try
        {
            var orders = history[^1].Ministers;
            if (report.Ministers != orders || report.MinisterialSpending != MinisterialSpending(PreviewMinisterialTasks(orders)))
                throw new InvalidDataException("The saved ministerial results do not match the resolved tasks.");
        }
        catch (ArgumentException error)
        {
            throw new InvalidDataException("The save contains an invalid ministerial task.", error);
        }
    }

    private void ValidateDiplomacyHistory(WorldSnapshot restored, CalendarSnapshot opening, IReadOnlyList<CampaignDecision> history)
    {
        var restoredState = restored.Diplomacy;
        var report = restored.PlayerCountry.Systems!.LastReport;
        var state = diplomacyRules?.Open();
        DiplomacyTurn? lastTurn = null;
        try
        {
            for (int index = 0; index < history.Count; index++)
            {
                var order = history[index].Diplomacy;
                if (diplomacyRules is not null)
                {
                    lastTurn = diplomacyRules.Resolve(state!, opening.Month.AddMonths(index), opening.DurationMonths - index, order);
                    state = lastTurn.Next;
                }
                else if (order is not null)
                {
                    throw new InvalidDataException("This save version does not support diplomacy.");
                }
            }
        }
        catch (ArgumentException error)
        {
            throw new InvalidDataException("The save contains an invalid diplomatic decision.", error);
        }

        if ((report?.DiplomaticSpending ?? 0) != (lastTurn?.Spending ?? 0) ||
            (report?.DiplomaticDemandEffect ?? 0) != (lastTurn?.DemandGrowth ?? 0) ||
            (restoredState is null) != (state is null) ||
            restoredState is not null && state is not null &&
            (restoredState.Relations.IsDefault || !restoredState.Relations.SequenceEqual(state.Relations) ||
             restoredState.Agreements.IsDefault || !restoredState.Agreements.SequenceEqual(state.Agreements) ||
             restoredState.Sanctions.IsDefault || !restoredState.Sanctions.SequenceEqual(state.Sanctions) ||
             restoredState.LastDispatch != state.LastDispatch))
            throw new InvalidDataException("The save does not match its diplomatic history.");
    }

    private void ValidateElectionHistory(WorldSnapshot restored, IReadOnlyList<CampaignDecision> history)
    {
        int credits = electionRules?.Credits ?? 0;
        for (int index = 0; index < history.Count; index++)
        {
            var action = history[index].Outreach;
            if (action == CampaignAction.None)
                continue;
            var definition = CampaignActions.FirstOrDefault(item => item.Id == action);
            if (!CampaignOpen(index) || definition is null || (credits -= definition.Cost) < 0)
                throw new InvalidDataException("The save contains an invalid campaign action history.");
        }

        var politics = restored.PlayerCountry.Systems!.Politics;
        if (electionRules is not null && politics?.Election is { } election)
        {
            var result = Politics.HoldContestedElection(scenario.Politics, politics.Groups, electionRules, history.Select(item => item.Outreach));
            if (election.MajoritySeats != result.MajoritySeats || !election.Parties.SequenceEqual(result.Parties))
                throw new InvalidDataException("The saved vote does not match the campaign result.");

            if (restored.Government is null || electionRules.Outcomes(result).Contains(restored.Government))
                return;
        }
        else if (restored.Government is null)
        {
            return;
        }

        throw new InvalidDataException("The save contains an invalid government transition.");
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

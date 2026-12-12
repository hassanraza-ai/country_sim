using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

internal sealed record Scenario(
    string Id,
    string Name,
    int StartYear,
    int StartMonth,
    int DurationMonths,
    double MonthlyOutput,
    double PublicDebt,
    double MonthlySpending,
    double DefaultTaxRate,
    double BaseGrowthRate,
    double DemandResponseToTax,
    double MonthlyDemandShock,
    EconomyDefinition Economy,
    PoliticsDefinition Politics,
    TradeDefinition Trade,
    WorldDefinition World,
    CountryDossier Dossier,
    ConflictDefinition Conflict,
    EventDefinition[] Events,
    SeasonalAdjustment[] SeasonalAdjustments)
{
    [JsonIgnore]
    public CampaignEvents EventCatalog { get; } = new(Events, DurationMonths);

    public static Scenario HarborRecovery { get; } = LoadHarborRecovery();

    private static readonly Lazy<Scenario> GreenTransition = new(() => GreenTransitionRules.V1.CreateScenario());

    public static Scenario Select(CampaignScenario selection) => selection switch
    {
        CampaignScenario.DebtTrap => DebtTrapRules.V1.Scenario,
        CampaignScenario.GreenTransition => GreenTransition.Value,
        _ => HarborRecovery,
    };

    public static bool IsSupported(CampaignScenario selection, byte rulesVersion) => selection switch
    {
        CampaignScenario.HarborRecovery => true,
        CampaignScenario.DebtTrap => rulesVersion >= Campaign.ScenarioSelectionRulesVersion,
        CampaignScenario.GreenTransition => rulesVersion >= Campaign.GreenTransitionRulesVersion,
        _ => false,
    };

    private static Scenario LoadHarborRecovery()
    {
        var scenario = ScenarioData.Load("Sovereign.HarborRecovery.json", ScenarioJsonContext.Default.Scenario);
        scenario.World.Validate(scenario.Trade, BalanceRules.V1.Ai);
        var seasons = scenario.SeasonalAdjustments;
        if (seasons is null ||
            seasons.Any(season => season.Month is < 1 or > 12 ||
                !double.IsFinite(season.CapacityChange) || season.CapacityChange <= -1 ||
                !double.IsFinite(season.DemandChange) || season.DemandChange <= -1 ||
                !scenario.Economy.Sectors.Any(sector => sector.Id == season.SectorId)) ||
            seasons.Select(season => (season.Month, season.SectorId)).Distinct().Count() != seasons.Length)
            throw new InvalidDataException("The scenario contains invalid seasonal adjustments.");
        var conflict = scenario.Conflict;
        if (!scenario.World.ExpandedProvinces.Any(province => province.Id == conflict.ProvinceId &&
                province.CountryId == scenario.World.PlayerCountryId) ||
            !scenario.World.AdditionalCountries.Concat(scenario.World.Countries).Any(country =>
                country.Id == conflict.RivalId && country.Id != scenario.World.PlayerCountryId) ||
            conflict.OpeningMonth is < 1 or > 12 || conflict.MaximumDays <= 0 ||
            conflict.OpeningStock < 0 || conflict.DailyDemand <= 0 || conflict.DailyDelivery < 0 ||
            conflict.ReinforcedDelivery < conflict.DailyDelivery || conflict.ResupplyCost < 0 ||
            conflict.Units.Length != 6 || conflict.Units.Select(unit => unit.Id).Distinct().Count() != 6 ||
            conflict.Units.Any(unit => unit.Readiness is < 0 or > 100))
            throw new InvalidDataException("The scenario contains an invalid conflict theater.");
        return scenario;
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record DebtTrapRules(
    int Version, string Id, string Name, double OpeningDebt, double OperatingSpending,
    double OutputGrowthTarget, int BalancedMonthsTarget, double AnnualInterestRate)
{
    public static DebtTrapRules V1 { get; } = Load();

    [JsonIgnore]
    public Scenario Scenario => Sovereign.Core.Scenario.HarborRecovery with
    {
        Id = Id, Name = Name, PublicDebt = OpeningDebt, MonthlySpending = OperatingSpending,
    };

    private static DebtTrapRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.DebtTrap.V1.json", ScenarioJsonContext.Default.DebtTrapRules);
        var harbor = Sovereign.Core.Scenario.HarborRecovery;
        if (rules.Version != 1 || string.IsNullOrWhiteSpace(rules.Id) || rules.Id == harbor.Id ||
            string.IsNullOrWhiteSpace(rules.Name) || !double.IsFinite(rules.OpeningDebt) ||
            rules.OpeningDebt <= harbor.PublicDebt || !double.IsFinite(rules.OperatingSpending) ||
            rules.OperatingSpending <= harbor.MonthlySpending || !double.IsFinite(rules.OutputGrowthTarget) ||
            rules.OutputGrowthTarget <= 0 || rules.BalancedMonthsTarget is < 1 or > 6 ||
            !double.IsFinite(rules.AnnualInterestRate) || rules.AnnualInterestRate is <= 0 or > 0.3)
            throw new InvalidDataException("The Debt Trap scenario is invalid.");
        return rules;
    }
}

internal static class ScenarioData
{
    public static T Load<T>(string name, System.Text.Json.Serialization.Metadata.JsonTypeInfo<T> type)
        where T : class
    {
        using var stream = typeof(ScenarioData).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidDataException($"Missing campaign data {name}.");
        return JsonSerializer.Deserialize(stream, type)
            ?? throw new InvalidDataException($"Empty campaign data {name}.");
    }
}

public sealed record CountryDossier(
    string Capital, string Government, string PrimeMinister, string OppositionLeader, string Summary,
    DossierReference Reference);

public sealed record DossierReference(
    string Country, int Year, int Population, decimal NominalGdpUsDollars,
    string Dataset, string License, string PopulationUrl, string GdpUrl);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(Scenario))]
[JsonSerializable(typeof(WorldSnapshot))]
[JsonSerializable(typeof(BalanceRules))]
[JsonSerializable(typeof(PolicyContent))]
[JsonSerializable(typeof(ElectionRules))]
[JsonSerializable(typeof(DiplomacyRules))]
[JsonSerializable(typeof(GovernanceRules))]
[JsonSerializable(typeof(CabinetRules))]
[JsonSerializable(typeof(CampaignObjectiveRules))]
[JsonSerializable(typeof(CampaignLegacyRules))]
[JsonSerializable(typeof(EnvironmentalLegacyRules))]
[JsonSerializable(typeof(PolicyModDefinition))]
[JsonSerializable(typeof(DebtTrapRules))]
[JsonSerializable(typeof(DebtPricingRules))]
[JsonSerializable(typeof(DebtRestructuringRules))]
[JsonSerializable(typeof(MonetaryRules))]
[JsonSerializable(typeof(BankingRules))]
[JsonSerializable(typeof(BankCapitalRules))]
[JsonSerializable(typeof(IndustrialInputs))]
[JsonSerializable(typeof(IndustrialImportRules))]
[JsonSerializable(typeof(WageRules))]
[JsonSerializable(typeof(HouseholdWageRules))]
[JsonSerializable(typeof(CapacityInvestment))]
[JsonSerializable(typeof(LaborRules))]
[JsonSerializable(typeof(SkillRules))]
[JsonSerializable(typeof(ResourceRules))]
[JsonSerializable(typeof(PowerRules))]
[JsonSerializable(typeof(SolarRules))]
[JsonSerializable(typeof(SolarInvestmentRules))]
[JsonSerializable(typeof(HydroRules))]
[JsonSerializable(typeof(WindLullRules))]
[JsonSerializable(typeof(UtilityResponseRules))]
[JsonSerializable(typeof(FuelPriorityRules))]
[JsonSerializable(typeof(EmissionsRules))]
[JsonSerializable(typeof(EmissionsStandardRules))]
[JsonSerializable(typeof(GridStorageRules))]
[JsonSerializable(typeof(GrainReserveRules))]
[JsonSerializable(typeof(AgriculturalWaterRules))]
[JsonSerializable(typeof(AirPollutionRules))]
[JsonSerializable(typeof(CultivableLandRules))]
[JsonSerializable(typeof(DroughtOutlookRules))]
[JsonSerializable(typeof(DrySpellRules))]
[JsonSerializable(typeof(WaterEfficiencyRules))]
[JsonSerializable(typeof(TaxComplianceRules))]
[JsonSerializable(typeof(GreenTransitionRules))]
[JsonSerializable(typeof(AiPolicyCatalogDefinition))]
[JsonSerializable(typeof(HarborBriefings))]
internal sealed partial class ScenarioJsonContext : JsonSerializerContext;

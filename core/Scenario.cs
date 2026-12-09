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
    EventDefinition[] Events)
{
    [JsonIgnore]
    public CampaignEvents EventCatalog { get; } = new(Events);

    public static Scenario HarborRecovery { get; } = LoadHarborRecovery();

    private static Scenario LoadHarborRecovery()
    {
        using var stream = typeof(Scenario).Assembly.GetManifestResourceStream("Sovereign.HarborRecovery.json")
            ?? throw new InvalidOperationException("The Harbor Recovery scenario is missing.");
        var scenario = JsonSerializer.Deserialize(stream, ScenarioJsonContext.Default.Scenario)
            ?? throw new InvalidOperationException("The Harbor Recovery scenario is empty.");
        scenario.World.Validate(scenario.Trade);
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

public sealed record CountryDossier(
    string Capital, string Government, string PrimeMinister, string OppositionLeader, string Summary,
    DossierReference Reference);

public sealed record DossierReference(
    string Country, int Year, int Population, decimal NominalGdpUsDollars,
    string Dataset, string License, string PopulationUrl, string GdpUrl);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(Scenario))]
[JsonSerializable(typeof(WorldSnapshot))]
internal sealed partial class ScenarioJsonContext : JsonSerializerContext;

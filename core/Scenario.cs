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
    CountryDossier Dossier)
{
    public static Scenario HarborRecovery { get; } = LoadHarborRecovery();

    private static Scenario LoadHarborRecovery()
    {
        using var stream = typeof(Scenario).Assembly.GetManifestResourceStream("Sovereign.HarborRecovery.json")
            ?? throw new InvalidOperationException("The Harbor Recovery scenario is missing.");
        var scenario = JsonSerializer.Deserialize(stream, ScenarioJsonContext.Default.Scenario)
            ?? throw new InvalidOperationException("The Harbor Recovery scenario is empty.");
        scenario.World.Validate(scenario.Trade);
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

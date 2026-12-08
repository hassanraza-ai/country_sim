using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public readonly record struct CountryId(int Value);
public readonly record struct ProvinceId(int Value);

public sealed record CalendarSnapshot(DateOnly Month, int MonthsResolved, int DurationMonths)
{
    [JsonIgnore]
    public bool IsComplete => MonthsResolved == DurationMonths;
}

public sealed record ProvinceSnapshot(ProvinceId Id, CountryId CountryId, string Name, int Population);

public sealed record CountrySystems(
    double MonthlyOutput,
    double PublicDebt,
    MonthlyReport? LastReport,
    EconomySnapshot? Economy,
    PoliticsSnapshot? Politics,
    TradeSnapshot? Trade);

public sealed record CountrySnapshot(CountryId Id, string Code, string Name, int Population, CountrySystems? Systems);

public sealed record WorldSnapshot(
    string ScenarioId,
    string Scenario,
    CountryId PlayerCountryId,
    CalendarSnapshot Calendar,
    ImmutableArray<CountrySnapshot> Countries,
    ImmutableArray<ProvinceSnapshot> Provinces)
{
    [JsonIgnore]
    public CountrySnapshot PlayerCountry => Countries.Single(country => country.Id == PlayerCountryId);

    public CountrySnapshot GetCountry(CountryId id) => Countries.FirstOrDefault(country => country.Id == id)
        ?? throw new KeyNotFoundException($"Country {id.Value} was not found.");

    public ProvinceSnapshot GetProvince(ProvinceId id) => Provinces.FirstOrDefault(province => province.Id == id)
        ?? throw new KeyNotFoundException($"Province {id.Value} was not found.");
}

internal sealed record WorldDefinition(
    int PlayerCountryId, CountryDefinition[] Countries, ProvinceDefinition[] Provinces)
{
    public WorldSnapshot Open(string scenarioId, string scenario, CalendarSnapshot calendar, CountrySystems playerSystems) => new(
        scenarioId,
        scenario,
        new CountryId(PlayerCountryId),
        calendar,
        Countries.OrderBy(country => country.Id).Select(country => new CountrySnapshot(
            new CountryId(country.Id), country.Code, country.Name, country.Population,
            country.Id == PlayerCountryId ? playerSystems : null)).ToImmutableArray(),
        Provinces.OrderBy(province => province.Id).Select(province => new ProvinceSnapshot(
            new ProvinceId(province.Id), new CountryId(province.CountryId), province.Name, province.Population)).ToImmutableArray());

    public void Validate(TradeDefinition trade)
    {
        if (Countries.Select(country => country.Id).Distinct().Count() != Countries.Length ||
            Countries.Select(country => country.Code).Distinct(StringComparer.Ordinal).Count() != Countries.Length ||
            Countries.Any(country => country.Id < 0 || string.IsNullOrWhiteSpace(country.Code) ||
                string.IsNullOrWhiteSpace(country.Name) || country.Population < 0))
            throw new InvalidDataException("The scenario contains an invalid or duplicate country.");

        var ids = Countries.Select(country => country.Id).ToHashSet();
        if (!ids.Contains(PlayerCountryId) ||
            trade.Partners.Any(partner => partner.CountryId == PlayerCountryId || !ids.Contains(partner.CountryId)))
            throw new InvalidDataException("The scenario references an unknown player country or trade partner.");

        if (Provinces.Select(province => province.Id).Distinct().Count() != Provinces.Length ||
            Provinces.Any(province => province.Id < 0 || !ids.Contains(province.CountryId) ||
                string.IsNullOrWhiteSpace(province.Name) || province.Population < 0))
            throw new InvalidDataException("The scenario contains an invalid province or country reference.");
    }
}

internal sealed record CountryDefinition(int Id, string Code, string Name, int Population);
internal sealed record ProvinceDefinition(int Id, int CountryId, string Name, int Population);

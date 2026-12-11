using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public readonly record struct CountryId(int Value);
public readonly record struct ProvinceId(int Value);

public sealed record CalendarSnapshot(DateOnly Month, int MonthsResolved, int DurationMonths)
{
    [JsonIgnore]
    public bool IsComplete => MonthsResolved == DurationMonths;

    [JsonIgnore]
    public int MonthsRemaining => DurationMonths - MonthsResolved;

    [JsonIgnore]
    public DateOnly LastDayOfMonth => new(Month.Year, Month.Month, DateTime.DaysInMonth(Month.Year, Month.Month));

    [JsonIgnore]
    public DateOnly MonthAfterCampaign => Month.AddMonths(MonthsRemaining);

    public CalendarSnapshot Advance()
    {
        if (IsComplete)
            throw new InvalidOperationException("This campaign is complete.");

        return this with { Month = Month.AddMonths(1), MonthsResolved = MonthsResolved + 1 };
    }
}

public sealed record ProvinceSnapshot(ProvinceId Id, CountryId CountryId, string Name, int Population);

public sealed record CountrySystems(
    double MonthlyOutput,
    double PublicDebt,
    MonthlyReport? LastReport,
    EconomySnapshot? Economy,
    PoliticsSnapshot? Politics,
    TradeSnapshot? Trade,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ConflictSnapshot? Conflict = null);

public sealed record CountrySnapshot(
    CountryId Id, string Code, string Name, int Population, CountrySystems? Systems,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AiEconomySnapshot? AiEconomy = null);

public readonly record struct ScheduledProgram(DateOnly Month, int PolicyId);

public sealed record WorldSnapshot(
    string ScenarioId,
    string Scenario,
    CountryId PlayerCountryId,
    CalendarSnapshot Calendar,
    ImmutableArray<CountrySnapshot> Countries,
    ImmutableArray<ProvinceSnapshot> Provinces,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CampaignEventsSnapshot? Events = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GovernmentTransition? Government = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] DiplomacySnapshot? Diplomacy = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GovernanceSnapshot? Governance = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] ImmutableArray<ScheduledProgram> ProgramSchedule = default,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] ImmutableArray<ScheduledDiplomaticOrder> DiplomaticSchedule = default,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] ImmutableArray<ScheduledConflictOrder> ConflictSchedule = default)
{
    [JsonIgnore]
    public CountrySnapshot PlayerCountry => Countries.Single(country => country.Id == PlayerCountryId);

    public CountrySnapshot GetCountry(CountryId id) => Countries.FirstOrDefault(country => country.Id == id)
        ?? throw new KeyNotFoundException($"Country {id.Value} was not found.");

    public ProvinceSnapshot GetProvince(ProvinceId id) => Provinces.FirstOrDefault(province => province.Id == id)
        ?? throw new KeyNotFoundException($"Province {id.Value} was not found.");
}

internal sealed record WorldDefinition(
    int PlayerCountryId, CountryDefinition[] Countries, ProvinceDefinition[] Provinces,
    CountryDefinition[] AdditionalCountries, ProvinceDefinition[] ExpandedProvinces)
{
    public WorldSnapshot Open(
        string scenarioId, string scenario, CalendarSnapshot calendar, CountrySystems playerSystems, bool expanded) => new(
        scenarioId,
        scenario,
        new CountryId(PlayerCountryId),
        calendar,
        (expanded ? Countries.Concat(AdditionalCountries) : Countries).OrderBy(country => country.Id).Select(country => new CountrySnapshot(
            new CountryId(country.Id), country.Code, country.Name, country.Population,
            country.Id == PlayerCountryId ? playerSystems : null,
            expanded ? country.OpeningAiEconomy : null)).ToImmutableArray(),
        (expanded ? ExpandedProvinces : Provinces).OrderBy(province => province.Id).Select(province => new ProvinceSnapshot(
            new ProvinceId(province.Id), new CountryId(province.CountryId), province.Name, province.Population)).ToImmutableArray());

    public void Validate(TradeDefinition trade, AiBalance balance)
    {
        ValidateRoster(Countries, Provinces, trade);
        var expanded = Countries.Concat(AdditionalCountries).ToArray();
        ValidateRoster(expanded, ExpandedProvinces, trade);
        if (expanded.Any(country => country.Id == PlayerCountryId
                ? country.OpeningAiEconomy is not null
                : country.OpeningAiEconomy is not { MonthlyOutput: > 0, PublicDebt: >= 0 } economy ||
                    economy.MonthlyInflation < balance.MinimumInflation || economy.MonthlyInflation > balance.MaximumInflation))
            throw new InvalidDataException("The scenario contains an invalid opening AI economy.");
    }

    private void ValidateRoster(CountryDefinition[] countries, ProvinceDefinition[] provinces, TradeDefinition trade)
    {
        if (countries.Select(country => country.Id).Distinct().Count() != countries.Length ||
            countries.Select(country => country.Code).Distinct(StringComparer.Ordinal).Count() != countries.Length ||
            countries.Any(country => country.Id < 0 || string.IsNullOrWhiteSpace(country.Code) ||
                string.IsNullOrWhiteSpace(country.Name) || country.Population < 0))
            throw new InvalidDataException("The scenario contains an invalid or duplicate country.");

        var ids = countries.Select(country => country.Id).ToHashSet();
        if (!ids.Contains(PlayerCountryId) ||
            trade.Partners.Any(partner => partner.CountryId == PlayerCountryId || !ids.Contains(partner.CountryId)))
            throw new InvalidDataException("The scenario references an unknown player country or trade partner.");

        if (provinces.Select(province => province.Id).Distinct().Count() != provinces.Length ||
            provinces.Any(province => province.Id < 0 || !ids.Contains(province.CountryId) ||
                string.IsNullOrWhiteSpace(province.Name) || province.Population < 0))
            throw new InvalidDataException("The scenario contains an invalid province or country reference.");

        int playerPopulation = countries.Single(country => country.Id == PlayerCountryId).Population;
        if (provinces.Where(province => province.CountryId == PlayerCountryId).Sum(province => (long)province.Population) != playerPopulation)
            throw new InvalidDataException("The province population does not match the player country.");
    }
}

internal sealed record CountryDefinition(
    int Id, string Code, string Name, int Population, AiEconomySnapshot? OpeningAiEconomy = null);
internal sealed record ProvinceDefinition(int Id, int CountryId, string Name, int Population);

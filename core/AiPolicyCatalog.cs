using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum AiPolicyPriority { Balanced, Growth, Debt, Prices }

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record AiPolicyProfile(
    [property: JsonRequired] AiPolicyPriority Priority,
    [property: JsonRequired] double InflationThresholdMultiplier,
    [property: JsonRequired] double DebtThresholdMultiplier)
{
    public static AiPolicyProfile Balanced { get; } = new(AiPolicyPriority.Balanced, 1, 1);

    public (double Inflation, double DebtRatio) Thresholds(AiBalance rules) =>
        (rules.InflationTarget * InflationThresholdMultiplier, rules.DebtRatioTarget * DebtThresholdMultiplier);
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record AiPolicyCatalogDefinition(
    int Version, AiPolicyProfile[] Profiles, Dictionary<int, AiPolicyPriority> CountryPriorities);

internal sealed class AiPolicyCatalog
{
    private readonly ImmutableDictionary<CountryId, AiPolicyProfile> profiles;

    private AiPolicyCatalog(ImmutableDictionary<CountryId, AiPolicyProfile> profiles)
    {
        this.profiles = profiles;
    }

    public static AiPolicyCatalog V1 { get; } = Load();
    public AiPolicyProfile Get(CountryId country) => profiles[country];

    private static AiPolicyCatalog Load()
    {
        var data = ScenarioData.Load("Sovereign.HarborRecovery.AiPriorities.V1.json",
            ScenarioJsonContext.Default.AiPolicyCatalogDefinition);
        var ids = Scenario.HarborRecovery.World.Countries.Concat(Scenario.HarborRecovery.World.AdditionalCountries)
            .Where(country => country.OpeningAiEconomy is not null).Select(country => country.Id).Order();
        if (data.Version != 1 || data.Profiles is null || data.CountryPriorities is null ||
            data.Profiles.Any(profile => profile is null) ||
            !data.Profiles.Select(profile => profile.Priority).Order().SequenceEqual(Enum.GetValues<AiPolicyPriority>()) ||
            data.Profiles.Any(profile => !ValidMultiplier(profile.InflationThresholdMultiplier) ||
                !ValidMultiplier(profile.DebtThresholdMultiplier)) ||
            !data.CountryPriorities.Keys.Order().SequenceEqual(ids) ||
            data.CountryPriorities.Values.Any(priority => !Enum.IsDefined(priority)))
            throw new InvalidDataException("The scenario contains invalid foreign policy priorities.");

        var byPriority = data.Profiles.ToDictionary(profile => profile.Priority);
        return new(data.CountryPriorities.ToImmutableDictionary(
            country => new CountryId(country.Key), country => byPriority[country.Value]));
    }

    private static bool ValidMultiplier(double value) => double.IsFinite(value) && value is >= 0.75 and <= 1.25;
}

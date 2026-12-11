using System.Collections.Immutable;

namespace Sovereign.Core;

internal enum FidelityTier { Full, Regional, Aggregate }

[Flags]
internal enum FidelityReason
{
    None = 0,
    Scenario = 1,
    GreatPower = 2,
    Conflict = 4,
    Crisis = 8,
    Inspection = 16,
    MajorEconomy = 32,
}

internal sealed record FidelityInput(
    CountryId Country, FidelityReason Reasons = FidelityReason.None, int? MonthsSinceConflict = null, int? MonthsSinceContact = null);
internal sealed record CountryTick(CountryId Country, FidelityTier Tier, bool IsDue);
internal sealed record ProvinceAllocation(ProvinceId Province, long Units);

internal static class WorldFidelity
{
    private const FidelityReason FullDetail = FidelityReason.Scenario | FidelityReason.GreatPower |
        FidelityReason.Conflict | FidelityReason.Crisis | FidelityReason.Inspection;

    public static ImmutableArray<CountryTick> Plan(CountryId player, int turn, IEnumerable<FidelityInput> countries)
    {
        if (turn < 0)
            throw new ArgumentOutOfRangeException(nameof(turn));

        var ordered = countries.OrderBy(country => country.Country.Value).ToArray();
        if (ordered.Any(country => country.Country.Value < 0 || country.MonthsSinceConflict < 0 || country.MonthsSinceContact < 0) ||
            ordered.Select(country => country.Country).Distinct().Count() != ordered.Length ||
            !ordered.Any(country => country.Country == player))
            throw new ArgumentException("The plan needs unique country IDs, valid month counts, and the player country.", nameof(countries));

        return ordered.Select(country =>
        {
            var tier = country.Country == player || (country.Reasons & FullDetail) != 0 || country.MonthsSinceConflict is >= 0 and < 12
                ? FidelityTier.Full
                : (country.Reasons & FidelityReason.MajorEconomy) != 0 || country.MonthsSinceContact is >= 0 and < 24
                    ? FidelityTier.Regional : FidelityTier.Aggregate;

            bool due = tier != FidelityTier.Aggregate || turn % 3 == country.Country.Value % 3;
            return new CountryTick(country.Country, tier, due);
        }).ToImmutableArray();
    }

    public static ImmutableArray<ProvinceAllocation> Distribute(long total, IEnumerable<ProvinceSnapshot> provinces)
    {
        if (total < 0)
            throw new ArgumentOutOfRangeException(nameof(total));

        var ordered = provinces.OrderBy(province => province.Id.Value).ToArray();
        long population = ordered.Sum(province => (long)province.Population);
        if (population <= 0 || ordered.Any(province => province.Population < 0) ||
            ordered.Select(province => province.Id).Distinct().Count() != ordered.Length ||
            ordered.Any(province => province.CountryId != ordered[0].CountryId))
            throw new ArgumentException("Province weights need valid populations and unique IDs within one country.", nameof(provinces));

        var allocations = new ProvinceAllocation[ordered.Length];
        var remainders = new long[ordered.Length];
        long leftover = total;
        for (int index = 0; index < ordered.Length; index++)
        {
            var province = ordered[index];
            Int128 weighted = (Int128)total * province.Population;
            long units = (long)(weighted / population);
            allocations[index] = new(province.Id, units);
            remainders[index] = (long)(weighted % population);
            leftover -= units;
        }

        // The remainder order starts from stable province IDs for equal shares.
        var recipients = Enumerable.Range(0, ordered.Length).OrderByDescending(index => remainders[index]);
        foreach (int index in recipients.Take((int)leftover))
            allocations[index] = allocations[index] with { Units = allocations[index].Units + 1 };

        return allocations.ToImmutableArray();
    }
}

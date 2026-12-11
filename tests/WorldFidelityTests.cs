using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class WorldFidelityTests
{
    [Fact]
    public void AggregateCountriesAdvanceOnceInEveryThreeTurnsWithStableOrder()
    {
        CountryId player = new(1);
        var countries = Enumerable.Range(1, 200).Reverse().Select(id => new FidelityInput(new(id),
            id is >= 2 and <= 10 ? FidelityReason.GreatPower :
            id is >= 11 and <= 20 ? FidelityReason.Scenario :
            id is >= 21 and <= 60 ? FidelityReason.MajorEconomy : FidelityReason.None)).ToArray();
        var first = WorldFidelity.Plan(player, 0, countries);
        Assert.Equal(20, first.Count(country => country.Tier == FidelityTier.Full));
        Assert.Equal(40, first.Count(country => country.Tier == FidelityTier.Regional));
        Assert.Equal(Enumerable.Range(1, 200), first.Select(item => item.Country.Value));
        Assert.All(first.Where(item => item.Tier != FidelityTier.Aggregate), item => Assert.True(item.IsDue));

        var quarter = Enumerable.Range(0, 3).SelectMany(turn => WorldFidelity.Plan(player, turn, countries))
            .Where(item => item.IsDue && item.Tier == FidelityTier.Aggregate).ToArray();
        Assert.Equal(140, quarter.Length);
        Assert.Equal(140, quarter.Select(item => item.Country).Distinct().Count());
    }

    [Fact]
    public void WarAndContactKeepDetailOnlyForTheirStatedWindows()
    {
        CountryId player = new(1);
        CountryId foreign = new(12);
        var detail = new FidelityInput(foreign, MonthsSinceConflict: 11, MonthsSinceContact: 23);
        Assert.Equal(FidelityTier.Full, Assert.Single(WorldFidelity.Plan(player, 1, [new(player), detail]), row => row.Country == foreign).Tier);
        detail = detail with { MonthsSinceConflict = 12 };
        Assert.Equal(FidelityTier.Regional, Assert.Single(WorldFidelity.Plan(player, 1, [new(player), detail]), row => row.Country == foreign).Tier);
        detail = detail with { MonthsSinceContact = 24 };
        Assert.Equal(FidelityTier.Aggregate, Assert.Single(WorldFidelity.Plan(player, 1, [new(player), detail]), row => row.Country == foreign).Tier);
        detail = detail with { Reasons = FidelityReason.Inspection };
        Assert.Equal(FidelityTier.Full, Assert.Single(WorldFidelity.Plan(player, 1, [new(player), detail]), row => row.Country == foreign).Tier);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(83)]
    [InlineData(long.MaxValue)]
    public void PromotingToProvinceDetailPreservesTheExactNationalTotal(long total)
    {
        CountryId country = new(2);
        ProvinceSnapshot[] provinces = [new(new(3), country, "Bay", 97), new(new(1), country, "Port", 27), new(new(2), country, "Hills", 27)];
        var distributed = WorldFidelity.Distribute(total, provinces);
        Assert.Equal(total, distributed.Sum(province => province.Units));
        Assert.Equal(new[] { 1, 2, 3 }, distributed.Select(province => province.Province.Value));
        Assert.Equal(distributed.ToArray(), WorldFidelity.Distribute(total, provinces.Reverse()).ToArray());
        Assert.InRange(distributed[0].Units - distributed[1].Units, 0L, 1L);
    }
}

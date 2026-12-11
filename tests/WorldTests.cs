using System.Buffers;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text;
using MessagePack;
using Sovereign.Core;
using Xunit;
using ZstdSharp;

namespace Sovereign.Tests;

public sealed class WorldTests
{
    private const string VersionFourSave = "U1ZSTgRFP0P6QQPts7Nqvr7ew/4ANA2XnAMTdnTjRSWURR/TKyi1L/0gHvEAAJSvaGFyYm9yLXJlY292ZXJ5zQfpkgIBkpIAApIBAQ==";

    [Fact]
    public void OpeningWorldHasStableCountryAndProvinceRelationships()
    {
        var world = new Campaign(2025).World;
        var restarted = new Campaign(2026).World;

        Assert.Equal("harbor-recovery", world.ScenarioId);
        Assert.Equal(world.PlayerCountryId, restarted.PlayerCountryId);
        Assert.Equal(21, world.Countries.Length);
        Assert.Equal(20, world.Countries.Count(country => country.AiEconomy is not null));
        Assert.Equal(Enumerable.Range(101, 12), world.Provinces.Select(province => province.Id.Value));
        Assert.Equal(world.Provinces.ToArray(), restarted.Provinces.ToArray());
        Assert.Equal(world.PlayerCountry.Population, world.Provinces.Sum(province => province.Population));
        Assert.All(world.Provinces, province =>
        {
            Assert.Equal(world.PlayerCountryId, province.CountryId);
            Assert.Same(province, world.GetProvince(province.Id));
            Assert.Same(world.PlayerCountry, world.GetCountry(province.CountryId));
        });
    }

    [Fact]
    public void AdvanceMonthPublishesOneWorldWithoutChangingThePreviousSnapshot()
    {
        var campaign = new Campaign(2025);
        var opening = campaign.World;

        Assert.Throws<ArgumentOutOfRangeException>(() => campaign.AdvanceMonth(new CampaignDecision((TaxPolicy)99)));
        Assert.Same(opening, campaign.World);

        var next = campaign.AdvanceMonth(new CampaignDecision(TaxPolicy.Relief, TariffPolicy.Raised));

        Assert.Same(next, campaign.World);
        Assert.Equal(new DateOnly(2025, 2, 1), next.Calendar.Month);
        Assert.Equal(1, next.Calendar.MonthsResolved);
        Assert.Equal(new DateOnly(2025, 1, 1), opening.Calendar.Month);
        Assert.Null(opening.PlayerCountry.Systems!.LastReport);
        Assert.Equal(120, opening.PlayerCountry.Systems.PublicDebt);
        Assert.Equal(next.PlayerCountry.Systems!.PublicDebt, campaign.Snapshot.PublicDebt);
        Assert.NotEqual(opening.GetCountry(new CountryId(2)).AiEconomy, next.GetCountry(new CountryId(2)).AiEconomy);
        Assert.Equal(opening.Provinces, next.Provinces);
        Assert.All(next.PlayerCountry.Systems.Trade!.Flows, flow =>
            Assert.Equal(flow.Partner, next.GetCountry(flow.PartnerId).Name));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(12)]
    public void WorldStateAndPendingDecisionRoundTrip(int monthsResolved)
    {
        var campaign = new Campaign(2025);
        var pending = new CampaignDecision(TaxPolicy.Increase, TariffPolicy.Reduced);
        for (int month = 0; month < monthsResolved; month++)
            campaign.AdvanceMonth(new CampaignDecision((TaxPolicy)(month % 3), (TariffPolicy)(month % 3)));

        byte[] save = CampaignSave.Write(campaign, pending);
        var resumed = CampaignSave.Read(save);

        Assert.Equal(Campaign.CurrentRulesVersion, save[4]);
        Assert.Equal(campaign.World.Calendar, resumed.Campaign.World.Calendar);
        Assert.Equal(campaign.World.Provinces.ToArray(), resumed.Campaign.World.Provinces.ToArray());
        Assert.Equal(campaign.World.Countries.Select(country => country.AiEconomy),
            resumed.Campaign.World.Countries.Select(country => country.AiEconomy));
        Assert.Equal(campaign.Snapshot, resumed.Campaign.Snapshot);
        Assert.Equal(pending, resumed.PendingDecision);
        Assert.Equal(save, CampaignSave.Write(resumed.Campaign, resumed.PendingDecision));

        if (!campaign.World.Calendar.IsComplete)
        {
            campaign.AdvanceMonth(pending);
            resumed.Campaign.AdvanceMonth(resumed.PendingDecision);
            Assert.Equal(CampaignSave.Write(campaign, pending), CampaignSave.Write(resumed.Campaign, pending));
        }
    }

    [Fact]
    public void WorldSaveRejectsUnknownProvinceOwnerEvenWithValidChecksum()
    {
        byte[] save = CampaignSave.Write(new Campaign(2025), TaxPolicy.Baseline);
        const int payloadOffset = 5 + SHA256.HashSizeInBytes;
        using var decompressor = new Decompressor();
        var body = decompressor.Unwrap(save.AsSpan(payloadOffset), maxDecompressedSize: 64 * 1024).ToArray();
        var reader = new MessagePackReader(body);
        reader.ReadArrayHeader();
        reader.ReadString();
        reader.ReadUInt64();
        reader.Skip(); // Campaign settings.
        reader.Skip(); // Pending decision.
        reader.Skip(); // Resolved decision history.
        int snapshotHeaderOffset = checked((int)reader.Consumed);
        var snapshot = reader.ReadBytes()!.Value.FirstSpan;
        string json = Encoding.UTF8.GetString(snapshot);
        string damaged = json.Replace("\"countryId\":{\"value\":1}", "\"countryId\":{\"value\":9}", StringComparison.Ordinal);
        Assert.NotEqual(json, damaged);

        // The replacement has the same byte length, so its MessagePack binary header is still valid.
        Assert.Equal(json.Length, damaged.Length);
        int snapshotOffset = body.Length - snapshot.Length;
        Assert.True(snapshotOffset > snapshotHeaderOffset);
        Encoding.UTF8.GetBytes(damaged, body.AsSpan(snapshotOffset));
        using var compressor = new Compressor();
        var compressed = compressor.Wrap(body);
        byte[] malformed = new byte[payloadOffset + compressed.Length];
        save.AsSpan(0, 5).CopyTo(malformed);
        SHA256.HashData(compressed, malformed.AsSpan(5, SHA256.HashSizeInBytes));
        compressed.CopyTo(malformed.AsSpan(payloadOffset));

        Assert.Contains("province", Assert.Throws<InvalidDataException>(() => CampaignSave.Read(malformed)).Message);
    }

    [Fact]
    public void VersionFourKeepsItsReplayLayoutAndTrade()
    {
        // Version 4 save of two turns with raised then reduced tariffs and a queued tax increase.
        byte[] versionFour = Convert.FromBase64String(VersionFourSave);
        var loaded = CampaignSave.Read(versionFour);
        var newCampaign = new Campaign(2025);
        newCampaign.AdvanceMonth(new CampaignDecision(TaxPolicy.Relief, TariffPolicy.Raised));
        newCampaign.AdvanceMonth(new CampaignDecision(TaxPolicy.Baseline, TariffPolicy.Reduced));

        Assert.Equal(newCampaign.Snapshot, loaded.Campaign.Snapshot);
        Assert.Equal(newCampaign.TradeSnapshot!.Flows.ToArray(), loaded.Campaign.TradeSnapshot!.Flows.ToArray());
        Assert.Equal(new CampaignDecision(TaxPolicy.Increase, TariffPolicy.Reduced), loaded.PendingDecision);
        Assert.Equal(4, CampaignSave.Write(loaded.Campaign, loaded.PendingDecision)[4]);
    }
    [Fact]
    public void TwentyAiCountriesMakeDeterministicPolicyDecisionsEachMonth()
    {
        var first = new Campaign(2025);
        var second = new Campaign(2025);
        var opening = first.World.Countries.Where(country => country.AiEconomy is not null).ToArray();
        var next = first.AdvanceMonth(new CampaignDecision(TaxPolicy.Baseline));
        var repeat = second.AdvanceMonth(new CampaignDecision(TaxPolicy.Relief));

        var abroad = next.Countries.Where(country => country.AiEconomy is not null).ToArray();
        Assert.Equal(20, abroad.Length);
        Assert.Equal(abroad, repeat.Countries.Where(country => country.AiEconomy is not null).ToArray());
        Assert.All(abroad, country =>
        {
            var economy = Assert.IsType<AiEconomySnapshot>(country.AiEconomy);
            Assert.NotEqual(opening.Single(prior => prior.Id == country.Id).AiEconomy, economy);
            Assert.True(economy.MonthlyOutput > 0);
        });
        Assert.Contains(abroad, country => country.AiEconomy!.Policy == AiEconomicPolicy.Invest);
        Assert.Contains(abroad, country => country.AiEconomy!.Policy == AiEconomicPolicy.LowerInflation);
        Assert.Contains(abroad, country => country.AiEconomy!.Policy == AiEconomicPolicy.ReduceDeficit);
    }

    [Fact]
    public void ForeignPrioritiesAffectNewCampaignsWhileOlderSavesKeepTheirOriginalDecisions()
    {
        CountryId iverdale = new(12);
        var current = new Campaign(2025);
        var earlier = new Campaign(2025, Campaign.ScenarioSelectionRulesVersion);
        Assert.Equal(AiPolicyPriority.Prices, current.GetForeignEconomicPolicy(iverdale)!.Priority);
        Assert.Equal(AiPolicyPriority.Balanced, earlier.GetForeignEconomicPolicy(iverdale)!.Priority);
        current.EndMonth(TaxPolicy.Baseline);
        earlier.EndMonth(TaxPolicy.Baseline);
        Assert.Equal(AiEconomicPolicy.LowerInflation, current.GetForeignEconomicPolicy(iverdale)!.Policy);
        Assert.Equal(AiEconomicPolicy.Invest, earlier.GetForeignEconomicPolicy(iverdale)!.Policy);

        foreach (var campaign in new[] { current, earlier })
        {
            var packed = CampaignSave.Write(campaign, TaxPolicy.Baseline);
            var resumed = CampaignSave.Read(packed).Campaign;
            Assert.Equal(campaign.GetForeignEconomicPolicy(iverdale), resumed.GetForeignEconomicPolicy(iverdale));
            campaign.EndMonth(TaxPolicy.Baseline);
            resumed.EndMonth(TaxPolicy.Baseline);
            Assert.Equal(CampaignSave.Write(campaign, TaxPolicy.Baseline), CampaignSave.Write(resumed, TaxPolicy.Baseline));
        }
    }

    [Theory]
    [InlineData(5, 3, 3, 0)]
    [InlineData(6, 21, 12, 20)]
    [InlineData(7, 21, 12, 20)]
    public void OlderSnapshotsContinueWithTheirOriginalRules(
        byte version, int countryCount, int provinceCount, int aiCount)
    {
        Campaign legacy;
        if (version == 5)
        {
            legacy = CampaignSave.Read(Convert.FromBase64String(VersionFourSave)).Campaign;
        }
        else
        {
            legacy = new Campaign(2025);
            legacy.AdvanceMonth(new CampaignDecision(TaxPolicy.Relief, TariffPolicy.Raised));
            legacy.AdvanceMonth(new CampaignDecision(TaxPolicy.Baseline, TariffPolicy.Reduced));
        }

        var prior = legacy.World;
        var player = prior.PlayerCountry;
        prior = prior with
        {
            Countries = prior.Countries.SetItem(prior.Countries.IndexOf(player),
                player with { Systems = player.Systems! with { Conflict = version < 7 ? null : player.Systems.Conflict } }),
            Events = null,
            Diplomacy = null,
            Governance = null,
            ProgramSchedule = default,
            DiplomaticSchedule = default,
            ConflictSchedule = default,
        };
        var options = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        var buffer = new ArrayBufferWriter<byte>();
        var writer = new MessagePackWriter(buffer);
        writer.WriteArrayHeader(5);
        writer.Write("harbor-recovery");
        writer.Write(2025UL);
        WritePriorDecision(ref writer, version, TaxPolicy.Increase, TariffPolicy.Reduced);
        writer.WriteArrayHeader(2);
        WritePriorDecision(ref writer, version, TaxPolicy.Relief, TariffPolicy.Raised);
        WritePriorDecision(ref writer, version, TaxPolicy.Baseline, TariffPolicy.Reduced);
        writer.Write(JsonSerializer.SerializeToUtf8Bytes(prior, options));
        writer.Flush();

        using var compressor = new Compressor();
        var compressed = compressor.Wrap(buffer.WrittenSpan);
        const int offset = 5 + SHA256.HashSizeInBytes;
        byte[] save = new byte[offset + compressed.Length];
        "SVRN"u8.CopyTo(save);
        save[4] = version;
        SHA256.HashData(compressed, save.AsSpan(5, SHA256.HashSizeInBytes));
        compressed.CopyTo(save.AsSpan(offset));

        var restored = CampaignSave.Read(save);
        Assert.Equal(countryCount, restored.Campaign.World.Countries.Length);
        Assert.Equal(provinceCount, restored.Campaign.World.Provinces.Length);
        Assert.Equal(legacy.Snapshot, restored.Campaign.Snapshot);
        Assert.Equal(legacy.EndMonth(restored.PendingDecision), restored.Campaign.EndMonth(restored.PendingDecision));
        Assert.Equal(aiCount, restored.Campaign.World.Countries.Count(country => country.AiEconomy is not null));
        Assert.Equal(version >= 7, restored.Campaign.SupportsConflict);
        Assert.Null(restored.Campaign.World.Events);
        Assert.Equal(version, CampaignSave.Write(restored.Campaign, restored.PendingDecision)[4]);
    }
    private static void WritePriorDecision(ref MessagePackWriter writer, byte version, TaxPolicy tax, TariffPolicy tariff)
    {
        writer.WriteArrayHeader(version >= 7 ? 3 : 2);
        writer.Write((int)tax);
        writer.Write((int)tariff);
        if (version >= 7)
            writer.Write((int)ConflictOrder.Hold);
    }


}

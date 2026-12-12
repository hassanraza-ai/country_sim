using System.Security.Cryptography;
using Sovereign.Core;
using Xunit;
using ZstdSharp;

namespace Sovereign.Tests;

public sealed class CampaignSaveTests
{
    private const string VersionOneSave = "U1ZSTgG7FzWogjCFOzCzt7tKcDlTwiAmnrCHIi4vewY3dxzMwSi1L/0gGMEAAJSvaGFyYm9yLXJlY292ZXJ5zQfpApIAAQ==";

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    [InlineData(12)]
    public void SaveRestoresTheSnapshotPendingPolicyAndRemainingTurns(int checkpoint)
    {
        var campaign = new Campaign(ulong.MaxValue);
        for (int turn = 0; turn < checkpoint; turn++)
            campaign.EndMonth((TaxPolicy)(turn % 3));

        byte[] file = CampaignSave.Write(campaign, TaxPolicy.Increase);
        SavedCampaign loaded = CampaignSave.Read(file);

        Assert.Equal(TaxPolicy.Increase, loaded.PendingPolicy);
        Assert.Equal(campaign.Snapshot, loaded.Campaign.Snapshot);

        for (int turn = checkpoint; turn < 12; turn++)
        {
            var policy = (TaxPolicy)((turn + 1) % 3);
            Assert.Equal(campaign.EndMonth(policy), loaded.Campaign.EndMonth(policy));
        }
    }

    [Fact]
    public void VersionOneKeepsItsOriginalEconomyWhenLoadedAndResaved()
    {
        var loaded = CampaignSave.Read(Convert.FromBase64String(VersionOneSave));

        Assert.Equal(TaxPolicy.Increase, loaded.PendingPolicy);
        Assert.Null(loaded.Campaign.EconomySnapshot);
        Assert.Equal(new DateOnly(2025, 3, 1), loaded.Campaign.Snapshot.Month);
        Assert.Equal(101.016237, loaded.Campaign.Snapshot.MonthlyOutput);
        Assert.Equal(125.765189, loaded.Campaign.Snapshot.PublicDebt);
        Assert.Equal(3, loaded.Campaign.MetricHistory.Length);
        Assert.Equal(101.016237, loaded.Campaign.MetricHistory[^1].Find(MetricId.MonthlyOutput)!.Value);
        Assert.Null(loaded.Campaign.MetricHistory[^1].Find(MetricId.Employment));

        byte[] resaved = CampaignSave.Write(loaded.Campaign, loaded.PendingPolicy);
        Assert.Equal(1, resaved[4]);
        var resumed = CampaignSave.Read(resaved).Campaign.EndMonth(loaded.PendingPolicy);
        Assert.Equal(100.873299, resumed.MonthlyOutput);
        Assert.Equal(125.590529, resumed.PublicDebt);
    }

    [Fact]
    public void VersionTwoKeepsItsSectorEconomyWhenElectionRulesAreAdded()
    {
        byte[] file = Convert.FromBase64String(VersionOneSave);
        file[4] = 2; // Version 2 used the same payload layout and checksum as version 1.
        var loaded = CampaignSave.Read(file);
        file[4] = 3;
        var withElections = CampaignSave.Read(file).Campaign;

        Assert.Null(loaded.Campaign.PoliticsSnapshot);
        Assert.Equal(withElections.Snapshot, loaded.Campaign.Snapshot);
        Assert.Equal(withElections.EconomySnapshot!.Sectors.ToArray(), loaded.Campaign.EconomySnapshot!.Sectors.ToArray());
        Assert.Equal(2, CampaignSave.Write(loaded.Campaign, loaded.PendingPolicy)[4]);
    }

    [Fact]
    public void VersionThreeKeepsElectionsWithoutAddingTrade()
    {
        byte[] file = Convert.FromBase64String(VersionOneSave);
        file[4] = 3;
        var loaded = CampaignSave.Read(file);

        Assert.NotNull(loaded.Campaign.PoliticsSnapshot);
        Assert.False(loaded.Campaign.SupportsTrade);
        Assert.Equal(TariffPolicy.Standard, loaded.PendingDecision.Tariff);
        Assert.Equal(3, CampaignSave.Write(loaded.Campaign, loaded.PendingDecision)[4]);

        while (!loaded.Campaign.Snapshot.IsComplete)
            loaded.Campaign.EndMonth(TaxPolicy.Baseline);

        Assert.NotNull(loaded.Campaign.PoliticsSnapshot!.Election);
        Assert.Null(loaded.Campaign.TradeSnapshot);
        Assert.Equal(0, loaded.Campaign.Snapshot.LastReport!.TariffRevenue);
    }

    public static TheoryData<byte> SupportedRules()
    {
        var versions = new TheoryData<byte>();
        for (byte version = Campaign.LegacyRulesVersion; version <= Campaign.CurrentRulesVersion; version++)
            versions.Add(version);
        return versions;
    }

    [Theory]
    [MemberData(nameof(SupportedRules))]
    public void EverySupportedSaveVersionCanResumeAndReplay(byte rules)
    {
        var options = rules switch
        {
            >= Campaign.MonetaryPolicyRulesVersion =>
                new CampaignOptions(CampaignLength.Short, Scenario: CampaignScenario.GreenTransition),
            >= Campaign.DebtServiceRulesVersion =>
                new CampaignOptions(CampaignLength.Short, Scenario: CampaignScenario.DebtTrap),
            >= Campaign.GreenTransitionRulesVersion =>
                new CampaignOptions(CampaignLength.Short, Scenario: CampaignScenario.GreenTransition),
            >= Campaign.ScenarioSelectionRulesVersion =>
                new CampaignOptions(CampaignLength.Short, CampaignDifficulty.Easy, Scenario: CampaignScenario.DebtTrap),
            >= Campaign.CampaignObjectiveRulesVersion =>
                new CampaignOptions(CampaignLength.Short, CampaignDifficulty.Hard, CampaignChallenge.NoBorrowing),
            >= Campaign.CampaignSetupRulesVersion =>
                new CampaignOptions(CampaignLength.Short, CampaignDifficulty.Hard),
            _ => default,
        };
        var uninterrupted = new Campaign(3025, rules, options: options);
        for (int month = 0; month < 4; month++)
            uninterrupted.EndMonth((TaxPolicy)(month % 3));

        var pending = new CampaignDecision(TaxPolicy.Increase);
        byte[] checkpoint = CampaignSave.Write(uninterrupted, pending);
        var restored = CampaignSave.Read(checkpoint);
        Assert.Equal(rules, restored.Campaign.RulesVersion);
        Assert.Equal(options, restored.Campaign.Options);
        Assert.Equal(pending, restored.PendingDecision);
        Assert.Equal(checkpoint, CampaignSave.Write(restored.Campaign, restored.PendingDecision));

        uninterrupted.AdvanceMonth(pending);
        restored.Campaign.AdvanceMonth(restored.PendingDecision);
        while (!uninterrupted.Snapshot.IsComplete)
        {
            uninterrupted.EndMonth(TaxPolicy.Baseline);
            restored.Campaign.EndMonth(TaxPolicy.Baseline);
        }
        Assert.Equal(CampaignSave.Write(uninterrupted, TaxPolicy.Baseline),
            CampaignSave.Write(restored.Campaign, TaxPolicy.Baseline));
    }

    [Fact]
    public void RejectsCorruptAndTruncatedSaves()
    {
        byte[] file = CampaignSave.Write(new Campaign(2025), TaxPolicy.Baseline);
        file[^1] ^= 1;

        Assert.Throws<InvalidDataException>(() => CampaignSave.Read(file));
        Assert.Throws<InvalidDataException>(() => CampaignSave.Read(file.AsSpan(0, 8)));
        Assert.Throws<InvalidDataException>(() => CampaignSave.Read(new byte[CampaignSave.MaxFileSize + 1]));
    }

    [Theory]
    [InlineData(Campaign.LegacyRulesVersion)]
    [InlineData(Campaign.CurrentRulesVersion)]
    public void RejectsTruncatedAndTrailingPayloadsWithValidChecksums(byte version)
    {
        const int checksumOffset = 5;
        const int payloadOffset = checksumOffset + SHA256.HashSizeInBytes;
        var campaign = new Campaign(2025, version);
        campaign.EndMonth(TaxPolicy.Baseline);
        byte[] valid = CampaignSave.Write(campaign, TaxPolicy.Increase);
        using var decompressor = new Decompressor();
        using var compressor = new Compressor();
        byte[] payload = decompressor.Unwrap(valid.AsSpan(payloadOffset)).ToArray();
        Assert.Equal(valid, Repack(payload));

        // Sample truncations across the tuple header, decisions, and world state when present.
        foreach (int length in new[] { 0, 1, payload.Length / 2, payload.Length - 1 })
        {
            byte[] truncated = Repack(payload.AsSpan(0, length));
            Assert.Throws<InvalidDataException>(() => CampaignSave.Read(truncated));
        }
        byte[] trailing = Repack([.. payload, 0xC0]);
        var exception = Assert.Throws<InvalidDataException>(() => CampaignSave.Read(trailing));
        Assert.Contains("unexpected data", exception.Message);

        byte[] Repack(ReadOnlySpan<byte> data)
        {
            byte[] compressed = compressor.Wrap(data).ToArray();
            byte[] result = new byte[payloadOffset + compressed.Length];
            valid.AsSpan(0, checksumOffset).CopyTo(result);
            compressed.CopyTo(result, payloadOffset);
            SHA256.HashData(compressed, result.AsSpan(checksumOffset, SHA256.HashSizeInBytes));
            return result;
        }
    }

    [Fact]
    public void RejectsSettledResourcesInAnOpeningSave()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var opening = campaign.World;
        var player = opening.PlayerCountry;
        var systems = player.Systems!;
        campaign.EndMonth(TaxPolicy.Baseline);
        var settled = campaign.EconomySnapshot!;
        var invalid = player with { Systems = systems with { Economy = systems.Economy! with { Water = settled.Water } } };
        var save = opening with { Countries = opening.Countries.Replace(player, invalid) };
        var error = Assert.Throws<InvalidDataException>(() =>
            new Campaign(campaign.Seed, campaign.RulesVersion, save, [], options));
        Assert.Contains("settled resources before the first month", error.Message);
    }

    [Fact]
    public void RejectsUnknownSaveVersions()
    {
        byte[] file = CampaignSave.Write(new Campaign(2025), TaxPolicy.Baseline);
        file[4] = byte.MaxValue;

        var error = Assert.Throws<InvalidDataException>(() => CampaignSave.Read(file));
        Assert.Contains("unsupported save version", error.Message);
    }
}

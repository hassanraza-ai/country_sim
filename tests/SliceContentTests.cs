using System.Buffers;
using System.Security.Cryptography;
using System.Text.Json;
using MessagePack;
using Sovereign.Core;
using Xunit;
using ZstdSharp;

namespace Sovereign.Tests;

public sealed class SliceContentTests
{
    [Fact]
    public void AllFortyProgramsResolveThroughTheEconomyAndBudget()
    {
        var control = new Campaign(2025);
        Assert.Equal(1, control.BalanceVersion);
        Assert.Equal(1, control.ContentVersion);
        Assert.Equal(40, control.Policies.Length);
        Assert.Equal(5, control.Policies.Select(item => item.Category).Distinct().Count());
        control.EndMonth(TaxPolicy.Baseline);

        foreach (var program in control.Policies)
        {
            var campaign = new Campaign(2025);
            var pending = new CampaignDecision(TaxPolicy.Baseline, PolicyId: program.Id);
            var restored = CampaignSave.Read(CampaignSave.Write(campaign, pending));
            Assert.Equal(pending, restored.PendingDecision);
            var result = restored.Campaign.EndMonth(restored.PendingDecision);
            var sector = restored.Campaign.EconomySnapshot!.Sectors.Single(item => item.Id == program.SectorId);
            var original = control.EconomySnapshot!.Sectors.Single(item => item.Id == program.SectorId);

            Assert.NotEqual((original.Demand, original.Capacity, original.PriceIndex), (sector.Demand, sector.Capacity, sector.PriceIndex));
            Assert.Equal(original.Capacity * (1 + program.CapacityChange), sector.Capacity, 6);
            Assert.Equal(program.Id, result.LastReport!.PolicyId);
            Assert.Equal(program.Spending, result.LastReport.PolicySpending);
            Assert.Equal(control.Snapshot.LastReport!.Spending + program.Spending, result.LastReport.Spending, 6);
            Assert.Contains(restored.Campaign.MetricHistory[^1].Find(MetricId.Spending)!.Contributors,
                item => item.Name == "Policy spending" && item.Amount == program.Spending);

            var resumed = CampaignSave.Read(CampaignSave.Write(restored.Campaign, TaxPolicy.Baseline)).Campaign;
            Assert.Equal(result, resumed.Snapshot);
            resumed.EndMonth(TaxPolicy.Baseline);
            Assert.Equal(0, resumed.Snapshot.LastReport!.PolicyId);
            Assert.Equal(original.Capacity, resumed.EconomySnapshot!.Sectors.Single(item => item.Id == program.SectorId).Capacity, 6);
        }

        var invalid = new CampaignDecision(TaxPolicy.Baseline, PolicyId: -1);
        Assert.Throws<ArgumentOutOfRangeException>(() => control.AdvanceMonth(invalid));
        Assert.Throws<ArgumentOutOfRangeException>(() => CampaignSave.Write(control, invalid));
        Assert.Equal(1, control.Snapshot.MonthsResolved);
    }

    [Fact]
    public void AllThirtyEventsCanReachTheInboxAndEveryOptionApplies()
    {
        var checkpoints = new Dictionary<int, byte[]>();
        for (int branch = 1; branch <= 2; branch++)
        {
            var campaign = new Campaign(2025);
            var branchesChosen = new HashSet<int>();
            while (!campaign.Snapshot.IsComplete)
            {
                var inbox = campaign.World.Events!.Inbox;
                foreach (var item in inbox)
                {
                    if (!checkpoints.ContainsKey(item.DefinitionId))
                        checkpoints.Add(item.DefinitionId, CampaignSave.Write(campaign, TaxPolicy.Relief));
                }

                var root = inbox.FirstOrDefault(item => item.DefinitionId is >= 4 and <= 6);
                EventResponse? response = null;
                if (root is not null)
                {
                    Assert.True(branchesChosen.Add(root.DefinitionId));
                    response = new EventResponse(root.InstanceId, branch);
                }

                var order = campaign.Snapshot.Month.Month switch
                {
                    4 => ConflictOrder.Resupply,
                    5 => ConflictOrder.SeekCeasefire,
                    _ => ConflictOrder.Hold,
                };
                campaign.AdvanceMonth(new CampaignDecision(TaxPolicy.Relief, TariffPolicy.Raised, order, response));
            }

            var finalInbox = campaign.World.Events!.Inbox.Select(item => item.DefinitionId);
            Assert.All(Enumerable.Range(0, 3), index =>
            {
                Assert.Contains(24 + index * 2 + branch, finalInbox);
                Assert.DoesNotContain(24 + index * 2 + (3 - branch), finalInbox);
            });
        }

        var catalog = new Campaign(2025).EventDefinitions.Where(definition => definition.Id <= 30).ToArray();
        Assert.Equal(30, catalog.Length);
        Assert.Equal(catalog.Select(item => item.Id), checkpoints.Keys.Where(id => id <= 30).Order());
        foreach (var definition in catalog)
        {
            var outcomes = new HashSet<(double Spending, double Demand, int ScheduledCount)>();
            foreach (var option in definition.Options)
            {
                var campaign = CampaignSave.Read(checkpoints[definition.Id]).Campaign;
                var queued = Assert.Single(campaign.World.Events!.Inbox, item => item.DefinitionId == definition.Id);
                var response = new CampaignDecision(TaxPolicy.Relief, Event: new EventResponse(queued.InstanceId, option.Id));
                var saved = CampaignSave.Read(CampaignSave.Write(campaign, response));
                var result = saved.Campaign.EndMonth(saved.PendingDecision).LastReport!;
                Assert.DoesNotContain(saved.Campaign.World.Events!.Inbox, item => item.InstanceId == queued.InstanceId);
                var edition = saved.Campaign.World.Events.Newspaper[^1];
                Assert.Contains(edition.Entries, entry => entry.Headline == definition.Title && entry.Detail == option.Label);
                Assert.All(option.Effects.Where(effect => effect.DelayMonths == 0),
                    effect => Assert.Contains(edition.Entries, entry => entry.Headline == effect.Headline));
                outcomes.Add((result.EventSpending, result.EventDemandEffect, saved.Campaign.World.Events.ScheduledEffects.Length));
            }
            Assert.Equal(definition.Options.Length, outcomes.Count);
        }
    }

    [Theory]
    [InlineData((byte)8)]
    [InlineData((byte)9)]
    public void SavesBeforeCampaigningKeepTheirCatalogsAndElectionRules(byte version)
    {
        var campaign = new Campaign(2025);
        campaign.EndMonth(TaxPolicy.Baseline);
        var current = campaign.World.Events!;
        var openingEdition = Assert.Single(current.Newspaper);
        var legacyEntry = openingEdition.Entries.Single(entry => entry.Headline == "Export orders return to Port Lydora")
            with { Kind = NewsKind.Legacy };
        var world = campaign.World with
        {
            Diplomacy = null,
            Governance = null,
            ProgramSchedule = default,
            DiplomaticSchedule = default,
            ConflictSchedule = default,
            Events = current with { Newspaper = [openingEdition with { Entries = [legacyEntry] }] },
        };
        var port = Assert.Single(world.Events!.Inbox);

        var buffer = new ArrayBufferWriter<byte>();
        var writer = new MessagePackWriter(buffer);
        writer.WriteArrayHeader(5);
        writer.Write(world.ScenarioId);
        writer.Write(2025UL);
        WriteDecision(ref writer, version, new EventResponse(port.InstanceId, 1));
        writer.WriteArrayHeader(1);
        WriteDecision(ref writer, version, null);
        writer.Write(JsonSerializer.SerializeToUtf8Bytes(world, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        }));
        writer.Flush();

        using var compressor = new Compressor();
        var payload = compressor.Wrap(buffer.WrittenSpan);
        Span<byte> header = stackalloc byte[5 + SHA256.HashSizeInBytes];
        "SVRN"u8.CopyTo(header);
        header[4] = version;
        SHA256.HashData(payload, header[5..]);
        byte[] bytes = [.. header, .. payload];
        var restored = CampaignSave.Read(bytes);
        Assert.Equal(version == 8 ? 0 : 40, restored.Campaign.Policies.Length);
        Assert.Equal(version == 8 ? 3 : 30, restored.Campaign.EventDefinitions.Length);
        Assert.False(restored.Campaign.HasElectionCampaign);
        Assert.Equal(version, CampaignSave.Write(restored.Campaign, restored.PendingDecision)[4]);
        Assert.Equal(0.8, restored.Campaign.EndMonth(restored.PendingDecision).LastReport!.EventSpending);
        Assert.DoesNotContain(restored.Campaign.World.Events!.Inbox, item => item.DefinitionId == port.DefinitionId);
        Assert.Equal(0.006, restored.Campaign.EndMonth(TaxPolicy.Baseline).LastReport!.EventDemandEffect);
        while (!restored.Campaign.Snapshot.IsComplete)
            restored.Campaign.EndMonth(TaxPolicy.Baseline);
        var politics = restored.Campaign.PoliticsSnapshot!;
        Assert.Equal(politics.NationalApproval / 100, politics.Election!.Parties[0].VoteShare, 5);
        Assert.Empty(restored.Campaign.GovernmentOptions);
    }

    private static void WriteDecision(ref MessagePackWriter writer, byte version, EventResponse? choice)
    {
        writer.WriteArrayHeader(version >= 9 ? 5 : 4);
        writer.Write((int)TaxPolicy.Baseline);
        writer.Write((int)TariffPolicy.Standard);
        writer.Write((int)ConflictOrder.Hold);
        if (choice is { } response)
        {
            writer.WriteArrayHeader(2);
            writer.Write(response.InstanceId);
            writer.Write(response.OptionId);
        }
        else
            writer.WriteNil();
        if (version >= 9)
            writer.Write(0);
    }
}

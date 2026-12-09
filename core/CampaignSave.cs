using System.Text.Json;
using System.Buffers;
using System.Security.Cryptography;
using MessagePack;
using ZstdSharp;

namespace Sovereign.Core;

public sealed record SavedCampaign(Campaign Campaign, CampaignDecision PendingDecision)
{
    public TaxPolicy PendingPolicy => PendingDecision.Tax;
}

public static class CampaignSave
{
    public const int MaxFileSize = 32 * 1024;

    private const int HeaderSize = 5;
    private const int PayloadOffset = HeaderSize + SHA256.HashSizeInBytes;
    private const int LegacyMaxFileSize = 4096;
    private const int LegacyMaxPayloadSize = 256;
    private const int MaxWorldPayloadSize = 64 * 1024;

    private static ReadOnlySpan<byte> Magic => "SVRN"u8;

    public static byte[] Write(Campaign campaign, TaxPolicy pendingPolicy) => Write(campaign, new CampaignDecision(pendingPolicy));

    public static byte[] Write(Campaign campaign, CampaignDecision pendingDecision)
    {
        if (!Enum.IsDefined(pendingDecision.Tax) || !Enum.IsDefined(pendingDecision.Tariff) ||
            (!campaign.SupportsTrade && pendingDecision.Tariff != TariffPolicy.Standard) ||
            !Enum.IsDefined(pendingDecision.Conflict) || (!campaign.SupportsConflict && pendingDecision.Conflict != ConflictOrder.Hold))
            throw new ArgumentOutOfRangeException(nameof(pendingDecision));

        campaign.ValidateEventResponse(pendingDecision.Event);

        var buffer = new ArrayBufferWriter<byte>();
        var writer = new MessagePackWriter(buffer);
        bool containsWorld = campaign.RulesVersion >= Campaign.WorldSaveVersion;
        writer.WriteArrayHeader(containsWorld ? 5 : 4);
        writer.Write(campaign.World.ScenarioId);
        writer.Write(campaign.Seed);
        WriteDecision(ref writer, pendingDecision, campaign.SupportsTrade, campaign.SupportsConflict, campaign.SupportsEvents);
        writer.WriteArrayHeader(campaign.ResolvedDecisions.Count);
        foreach (CampaignDecision decision in campaign.ResolvedDecisions)
            WriteDecision(ref writer, decision, campaign.SupportsTrade, campaign.SupportsConflict, campaign.SupportsEvents);
        if (containsWorld)
        {
            var snapshot = JsonSerializer.SerializeToUtf8Bytes(campaign.World, ScenarioJsonContext.Default.WorldSnapshot);
            writer.Write(snapshot);
        }
        writer.Flush();

        if (buffer.WrittenCount > MaxWorldPayloadSize)
            throw new IOException("The campaign is too large to save.");

        using var compressor = new Compressor();
        Span<byte> payload = compressor.Wrap(buffer.WrittenSpan);
        if (payload.Length > MaxFileSize - PayloadOffset)
            throw new IOException("The campaign is too large to save.");

        byte[] file = new byte[PayloadOffset + payload.Length];
        Magic.CopyTo(file);
        file[Magic.Length] = campaign.RulesVersion;
        payload.CopyTo(file.AsSpan(PayloadOffset));
        SHA256.HashData(file.AsSpan(PayloadOffset), file.AsSpan(HeaderSize, SHA256.HashSizeInBytes));
        return file;
    }

    public static SavedCampaign Read(ReadOnlySpan<byte> file)
    {
        if (file.Length <= PayloadOffset || file.Length > MaxFileSize || !file[..Magic.Length].SequenceEqual(Magic))
            throw new InvalidDataException("The file is not a SOVEREIGN save.");

        byte rulesVersion = file[Magic.Length];
        if (rulesVersion is < Campaign.LegacyRulesVersion or > Campaign.CurrentRulesVersion)
            throw new InvalidDataException("This save was made with an unsupported save version.");

        bool containsWorld = rulesVersion >= Campaign.WorldSaveVersion;
        if (!containsWorld && file.Length > LegacyMaxFileSize)
            throw new InvalidDataException("The legacy save file is too large.");

        var payload = file[PayloadOffset..];
        Span<byte> checksum = stackalloc byte[SHA256.HashSizeInBytes];
        SHA256.HashData(payload, checksum);
        if (!checksum.SequenceEqual(file[HeaderSize..PayloadOffset]))
            throw new InvalidDataException("The save checksum does not match.");

        try
        {
            using var decompressor = new Decompressor();
            byte[] unpacked = new byte[containsWorld ? MaxWorldPayloadSize : LegacyMaxPayloadSize];
            if (!decompressor.TryUnwrap(payload, unpacked, out int length))
                throw new InvalidDataException("The save payload exceeds the supported size.");

            var reader = new MessagePackReader(unpacked.AsMemory(0, length));
            if (reader.ReadArrayHeader() != (containsWorld ? 5 : 4) || reader.ReadString() != Scenario.HarborRecovery.Id)
                throw new InvalidDataException("The save scenario is not supported.");

            ulong seed = reader.ReadUInt64();
            bool includesTariff = rulesVersion >= Campaign.TradeRulesVersion;
            bool includesConflict = rulesVersion >= Campaign.ConflictRulesVersion;
            bool includesEvents = rulesVersion >= Campaign.EventRulesVersion;
            var pendingDecision = ReadDecision(ref reader, includesTariff, includesConflict, includesEvents);
            int turns = reader.ReadArrayHeader();
            if (turns > Scenario.HarborRecovery.DurationMonths)
                throw new InvalidDataException("The save contains too many months.");
            var history = new CampaignDecision[turns];
            for (int turn = 0; turn < turns; turn++)
                history[turn] = ReadDecision(ref reader, includesTariff, includesConflict, includesEvents);

            Campaign campaign;
            if (containsWorld)
            {
                var snapshot = reader.ReadBytes()
                    ?? throw new InvalidDataException("The save is missing its world state.");
                var json = new Utf8JsonReader(snapshot);
                var world = JsonSerializer.Deserialize(ref json, ScenarioJsonContext.Default.WorldSnapshot)
                    ?? throw new InvalidDataException("The save is missing its world state.");
                if (json.Read())
                    throw new InvalidDataException("The saved world contains unexpected data.");
                campaign = new Campaign(seed, rulesVersion, world, history);
            }
            else
            {
                campaign = new Campaign(seed, rulesVersion);
                foreach (CampaignDecision decision in history)
                    campaign.AdvanceMonth(decision);
            }

            if (!reader.End)
                throw new InvalidDataException("The save contains unexpected data.");

            try
            {
                campaign.ValidateEventResponse(pendingDecision.Event);
            }
            catch (ArgumentException error)
            {
                throw new InvalidDataException("The saved event choice is invalid.", error);
            }

            return new SavedCampaign(campaign, pendingDecision);
        }
        catch (Exception error) when (error is JsonException or ZstdException or MessagePackSerializationException or EndOfStreamException or OverflowException)
        {
            throw new InvalidDataException("The save payload is damaged.", error);
        }
    }

    private static void WriteDecision(
        ref MessagePackWriter writer, CampaignDecision decision, bool includesTariff, bool includesConflict, bool includesEvents)
    {
        if (includesTariff)
            writer.WriteArrayHeader(includesEvents ? 4 : includesConflict ? 3 : 2);
        writer.Write((int)decision.Tax);
        if (includesTariff)
            writer.Write((int)decision.Tariff);
        if (includesConflict)
            writer.Write((int)decision.Conflict);
        if (includesEvents)
        {
            if (decision.Event is { } choice)
            {
                writer.WriteArrayHeader(2);
                writer.Write(choice.InstanceId);
                writer.Write(choice.OptionId);
            }
            else
            {
                writer.WriteNil();
            }
        }
    }

    private static CampaignDecision ReadDecision(
        ref MessagePackReader reader, bool includesTariff, bool includesConflict, bool includesEvents)
    {
        if (includesTariff && reader.ReadArrayHeader() != (includesEvents ? 4 : includesConflict ? 3 : 2))
            throw new InvalidDataException("The save contains an invalid decision.");

        var tax = (TaxPolicy)reader.ReadInt32();
        var tariff = includesTariff ? (TariffPolicy)reader.ReadInt32() : TariffPolicy.Standard;
        var order = includesConflict ? (ConflictOrder)reader.ReadInt32() : ConflictOrder.Hold;
        if (!Enum.IsDefined(tax) || !Enum.IsDefined(tariff) || !Enum.IsDefined(order))
            throw new InvalidDataException("The save contains an unknown policy.");

        EventResponse? choice = null;
        if (includesEvents && !reader.TryReadNil())
        {
            if (reader.ReadArrayHeader() != 2)
                throw new InvalidDataException("The save contains an invalid event choice.");
            choice = new EventResponse(reader.ReadInt32(), reader.ReadInt32());
        }
        return new CampaignDecision(tax, tariff, order, choice);
    }
}

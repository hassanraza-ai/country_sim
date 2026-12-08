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
    public const int MaxFileSize = 4096;

    private const int HeaderSize = 5;
    private const int PayloadOffset = HeaderSize + SHA256.HashSizeInBytes;
    private const int MaxPayloadSize = 256;
    private const string ScenarioId = "harbor-recovery";

    private static ReadOnlySpan<byte> Magic => "SVRN"u8;

    public static byte[] Write(Campaign campaign, TaxPolicy pendingPolicy) => Write(campaign, new CampaignDecision(pendingPolicy));

    public static byte[] Write(Campaign campaign, CampaignDecision pendingDecision)
    {
        if (!Enum.IsDefined(pendingDecision.Tax) || !Enum.IsDefined(pendingDecision.Tariff) ||
            (!campaign.SupportsTrade && pendingDecision.Tariff != TariffPolicy.Standard))
            throw new ArgumentOutOfRangeException(nameof(pendingDecision));

        var buffer = new ArrayBufferWriter<byte>();
        var writer = new MessagePackWriter(buffer);
        writer.WriteArrayHeader(4);
        writer.Write(ScenarioId);
        writer.Write(campaign.Seed);
        WriteDecision(ref writer, pendingDecision, campaign.SupportsTrade);
        writer.WriteArrayHeader(campaign.ResolvedDecisions.Count);
        foreach (CampaignDecision decision in campaign.ResolvedDecisions)
            WriteDecision(ref writer, decision, campaign.SupportsTrade);
        writer.Flush();

        using var compressor = new Compressor();
        Span<byte> payload = compressor.Wrap(buffer.WrittenSpan);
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

        var payload = file[PayloadOffset..];
        Span<byte> checksum = stackalloc byte[SHA256.HashSizeInBytes];
        SHA256.HashData(payload, checksum);
        if (!checksum.SequenceEqual(file[HeaderSize..PayloadOffset]))
            throw new InvalidDataException("The save checksum does not match.");

        try
        {
            using var decompressor = new Decompressor();
            byte[] unpacked = new byte[MaxPayloadSize];
            if (!decompressor.TryUnwrap(payload, unpacked, out int length))
                throw new InvalidDataException("The save payload exceeds the supported size.");

            var reader = new MessagePackReader(unpacked.AsMemory(0, length));
            if (reader.ReadArrayHeader() != 4 || reader.ReadString() != ScenarioId)
                throw new InvalidDataException("The save scenario is not supported.");

            var campaign = new Campaign(reader.ReadUInt64(), rulesVersion);
            var pendingDecision = ReadDecision(ref reader, campaign.SupportsTrade);
            int turns = reader.ReadArrayHeader();
            if (turns > campaign.Snapshot.DurationMonths)
                throw new InvalidDataException("The save contains too many months.");

            for (int turn = 0; turn < turns; turn++)
                campaign.EndMonth(ReadDecision(ref reader, campaign.SupportsTrade));

            if (!reader.End)
                throw new InvalidDataException("The save contains unexpected data.");

            return new SavedCampaign(campaign, pendingDecision);
        }
        catch (Exception error) when (error is ZstdException or MessagePackSerializationException or EndOfStreamException or OverflowException)
        {
            throw new InvalidDataException("The save payload is damaged.", error);
        }
    }

    private static void WriteDecision(ref MessagePackWriter writer, CampaignDecision decision, bool includesTariff)
    {
        if (includesTariff)
            writer.WriteArrayHeader(2);
        writer.Write((int)decision.Tax);
        if (includesTariff)
            writer.Write((int)decision.Tariff);
    }

    private static CampaignDecision ReadDecision(ref MessagePackReader reader, bool includesTariff)
    {
        if (includesTariff && reader.ReadArrayHeader() != 2)
            throw new InvalidDataException("The save contains an invalid decision.");

        var tax = (TaxPolicy)reader.ReadInt32();
        var tariff = includesTariff ? (TariffPolicy)reader.ReadInt32() : TariffPolicy.Standard;
        if (!Enum.IsDefined(tax) || !Enum.IsDefined(tariff))
            throw new InvalidDataException("The save contains an unknown policy.");

        return new CampaignDecision(tax, tariff);
    }
}

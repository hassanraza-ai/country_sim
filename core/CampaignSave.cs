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
        campaign.ValidatePendingDecision(pendingDecision);

        var buffer = new ArrayBufferWriter<byte>();
        var writer = new MessagePackWriter(buffer);
        bool containsWorld = campaign.RulesVersion >= Campaign.WorldSaveVersion;
        bool containsOptions = campaign.RulesVersion >= Campaign.CampaignSetupRulesVersion;
        writer.WriteArrayHeader(containsOptions ? 6 : containsWorld ? 5 : 4);
        writer.Write(campaign.World.ScenarioId);
        writer.Write(campaign.Seed);
        if (containsOptions)
        {
            bool containsChallenge = campaign.RulesVersion >= Campaign.CampaignObjectiveRulesVersion;
            writer.WriteArrayHeader(containsChallenge ? 3 : 2);
            writer.Write((int)campaign.Options.Length);
            writer.Write((int)campaign.Options.Difficulty);
            if (containsChallenge)
                writer.Write((int)campaign.Options.Challenge);
        }
        WriteDecision(ref writer, pendingDecision, campaign.RulesVersion);
        writer.WriteArrayHeader(campaign.ResolvedDecisions.Count);
        foreach (CampaignDecision decision in campaign.ResolvedDecisions)
            WriteDecision(ref writer, decision, campaign.RulesVersion);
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
        bool containsOptions = rulesVersion >= Campaign.CampaignSetupRulesVersion;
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
            if (reader.ReadArrayHeader() != (containsOptions ? 6 : containsWorld ? 5 : 4))
                throw new InvalidDataException("The save scenario is not supported.");
            string? scenarioId = reader.ReadString();
            CampaignScenario? selection = null;
            foreach (var candidate in Enum.GetValues<CampaignScenario>())
            {
                if (Scenario.IsSupported(candidate, rulesVersion) && Scenario.Select(candidate).Id == scenarioId)
                {
                    selection = candidate;
                    break;
                }
            }
            var selectedScenario = selection ?? throw new InvalidDataException("The save scenario is not supported.");

            ulong seed = reader.ReadUInt64();
            CampaignOptions options = default;
            if (containsOptions)
            {
                bool containsChallenge = rulesVersion >= Campaign.CampaignObjectiveRulesVersion;
                if (reader.ReadArrayHeader() != (containsChallenge ? 3 : 2))
                    throw new InvalidDataException("The save contains invalid campaign settings.");
                options = new((CampaignLength)reader.ReadInt32(), (CampaignDifficulty)reader.ReadInt32(),
                    containsChallenge ? (CampaignChallenge)reader.ReadInt32() : CampaignChallenge.None, selectedScenario);
                if (!options.IsValid)
                    throw new InvalidDataException("The saved campaign settings are unsupported.");
            }
            var pendingDecision = ReadDecision(ref reader, rulesVersion);
            int turns = reader.ReadArrayHeader();
            if (turns > options.ResolveDuration(Scenario.Select(selectedScenario).DurationMonths))
                throw new InvalidDataException("The save contains too many months.");
            var history = new CampaignDecision[turns];
            for (int turn = 0; turn < turns; turn++)
                history[turn] = ReadDecision(ref reader, rulesVersion);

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
                campaign = new Campaign(seed, rulesVersion, world, history, options);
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
                campaign.ValidatePendingDecision(pendingDecision);
            }
            catch (ArgumentException error)
            {
                throw new InvalidDataException("The saved pending decision is invalid.", error);
            }

            return new SavedCampaign(campaign, pendingDecision);
        }
        catch (Exception error) when (error is JsonException or ZstdException or MessagePackSerializationException or EndOfStreamException or OverflowException)
        {
            throw new InvalidDataException("The save payload is damaged.", error);
        }
    }

    private static int DecisionFields(byte version) => version switch
    {
        >= Campaign.MonetaryPolicyRulesVersion => 10,
        >= Campaign.ConflictScheduleRulesVersion => 9,
        >= Campaign.CabinetRulesVersion => 8,
        >= Campaign.DiplomacyRulesVersion => 7,
        >= Campaign.ElectionCampaignRulesVersion => 6,
        >= Campaign.SliceContentRulesVersion => 5,
        >= Campaign.EventRulesVersion => 4,
        >= Campaign.ConflictRulesVersion => 3,
        >= Campaign.TradeRulesVersion => 2,
        _ => 1,
    };

    private static void WriteDecision(ref MessagePackWriter writer, CampaignDecision decision, byte version)
    {
        int fields = DecisionFields(version);
        if (fields > 1)
            writer.WriteArrayHeader(fields);
        writer.Write((int)decision.Tax);
        if (fields >= 2)
            writer.Write((int)decision.Tariff);
        if (fields >= 3)
            writer.Write((int)decision.Conflict);
        if (fields >= 4)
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
        if (fields >= 5)
            writer.Write(decision.PolicyId);
        if (fields >= 6)
            writer.Write((int)decision.Outreach);
        if (fields >= 7)
        {
            if (decision.Diplomacy is { } order)
            {
                writer.WriteArrayHeader(3);
                writer.Write(order.Target.Value);
                writer.Write((int)order.Action);
                writer.Write((int)order.Agreement);
            }
            else
                writer.WriteNil();
        }
        if (fields >= 8)
        {
            writer.WriteArrayHeader(3);
            writer.Write(decision.Ministers.Finance);
            writer.Write(decision.Ministers.Industry);
            writer.Write(decision.Ministers.PublicServices);
        }
        if (fields >= 9)
        {
            if (decision.DatedConflict is { } dated)
            {
                writer.WriteArrayHeader(2);
                writer.Write(dated.Date.DayNumber);
                writer.Write((int)dated.Order);
            }
            else
                writer.WriteNil();
        }
        if (fields >= 10)
            writer.Write((int)decision.Monetary);
    }

    private static CampaignDecision ReadDecision(ref MessagePackReader reader, byte version)
    {
        int fields = DecisionFields(version);
        if (fields > 1 && reader.ReadArrayHeader() != fields)
            throw new InvalidDataException("The save contains an invalid decision.");

        var tax = (TaxPolicy)reader.ReadInt32();
        var tariff = fields >= 2 ? (TariffPolicy)reader.ReadInt32() : TariffPolicy.Standard;
        var order = fields >= 3 ? (ConflictOrder)reader.ReadInt32() : ConflictOrder.Hold;
        if (!Enum.IsDefined(tax) || !Enum.IsDefined(tariff) || !Enum.IsDefined(order))
            throw new InvalidDataException("The save contains an unknown policy.");

        EventResponse? choice = null;
        if (fields >= 4 && !reader.TryReadNil())
        {
            if (reader.ReadArrayHeader() != 2)
                throw new InvalidDataException("The save contains an invalid event choice.");
            choice = new EventResponse(reader.ReadInt32(), reader.ReadInt32());
        }
        int policyId = fields >= 5 ? reader.ReadInt32() : 0;
        if (policyId < 0)
            throw new InvalidDataException("The save contains an invalid policy ID.");
        var outreach = fields >= 6 ? (CampaignAction)reader.ReadInt32() : CampaignAction.None;
        if (!Enum.IsDefined(outreach))
            throw new InvalidDataException("The save contains an unknown campaign action.");
        DiplomaticOrder? diplomacy = null;
        if (fields >= 7 && !reader.TryReadNil())
        {
            if (reader.ReadArrayHeader() != 3)
                throw new InvalidDataException("The save contains an invalid diplomatic order.");
            var target = new CountryId(reader.ReadInt32());
            var action = (DiplomaticAction)reader.ReadInt32();
            var agreement = (AgreementKind)reader.ReadInt32();
            if (target.Value <= 0 || !Enum.IsDefined(action) || !Enum.IsDefined(agreement))
                throw new InvalidDataException("The save contains an unknown partner or diplomatic action.");
            diplomacy = new DiplomaticOrder(target, action, agreement);
        }
        MinisterialOrders ministers = default;
        if (fields >= 8)
        {
            if (reader.ReadArrayHeader() != 3)
                throw new InvalidDataException("The save contains invalid ministerial orders.");
            ministers = new(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
        }
        ScheduledConflictOrder? datedConflict = null;
        if (fields >= 9 && !reader.TryReadNil())
        {
            if (reader.ReadArrayHeader() != 2)
                throw new InvalidDataException("The save contains an invalid dated West Ridge order.");
            int day = reader.ReadInt32();
            var datedOrder = (ConflictOrder)reader.ReadInt32();
            if (day < 0 || day > DateOnly.MaxValue.DayNumber || datedOrder is not (ConflictOrder.Resupply or ConflictOrder.SeekCeasefire))
                throw new InvalidDataException("The save contains an invalid dated West Ridge order.");
            datedConflict = new(DateOnly.FromDayNumber(day), datedOrder);
        }
        var monetary = fields >= 10 ? (MonetaryStance)reader.ReadInt32() : MonetaryStance.Maintain;
        if (!Enum.IsDefined(monetary))
            throw new InvalidDataException("The save contains an unknown monetary policy.");
        return new CampaignDecision(tax, tariff, order, choice, policyId, outreach, diplomacy, ministers, datedConflict, monetary);
    }
}

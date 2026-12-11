using System.Security.Cryptography;
using Sovereign.Core;

namespace Sovereign.Game;

internal enum CheckpointPhase : byte { BeforeTurn = 1, AfterTurn, Handover }

internal sealed record SlotRead(SavedCampaign Save, CheckpointPhase? Phase, bool RecoveredBackup, int Bytes);

internal sealed class SaveSlot(string path, bool automatic = false)
{
    private static ReadOnlySpan<byte> CheckpointMagic => "SVAC"u8;
    private const int CheckpointHeaderSize = 5;
    private const int CheckpointOverhead = CheckpointHeaderSize + SHA256.HashSizeInBytes;
    private string BackupPath => path + ".previous";

    public bool HasFiles => File.Exists(path) || File.Exists(BackupPath);

    public int Write(Campaign campaign, CampaignDecision pendingDecision, CheckpointPhase? phase = null)
    {
        if (automatic != phase.HasValue)
            throw new ArgumentException("The save type does not match this slot.", nameof(phase));

        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        byte[] contents = CampaignSave.Write(campaign, pendingDecision);
        if (phase is { } checkpoint)
        {
            byte[] envelope = new byte[contents.Length + CheckpointOverhead];
            CheckpointMagic.CopyTo(envelope);
            envelope[CheckpointMagic.Length] = (byte)checkpoint;
            contents.CopyTo(envelope, CheckpointHeaderSize);
            SHA256.HashData(envelope.AsSpan(0, envelope.Length - SHA256.HashSizeInBytes),
                envelope.AsSpan(envelope.Length - SHA256.HashSizeInBytes));
            contents = envelope;
        }
        string temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";

        try
        {
            using (var stream = new FileStream(temporaryPath, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                stream.Write(contents);
                stream.Flush(flushToDisk: true);
            }

            if (HasValidPrimary())
                File.Replace(temporaryPath, path, BackupPath);
            else
                File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
        return contents.Length;
    }

    public SlotRead Read(bool previousOnly = false)
    {
        if (previousOnly)
            return ReadFile(BackupPath);

        try
        {
            return ReadFile(path);
        }
        catch (Exception error) when (File.Exists(BackupPath) && error is (FileNotFoundException or InvalidDataException))
        {
            return ReadFile(BackupPath) with { RecoveredBackup = true };
        }
    }

    private bool HasValidPrimary()
    {
        try
        {
            ReadFile(path);
            return true;
        }
        catch (Exception error) when (error is FileNotFoundException or InvalidDataException)
        {
            return false;
        }
    }

    private SlotRead ReadFile(string file)
    {
        using var stream = File.OpenRead(file);
        if (stream.Length > CampaignSave.MaxFileSize + (automatic ? CheckpointOverhead : 0))
            throw new InvalidDataException("The save file is too large.");
        byte[] contents = new byte[stream.Length];
        try
        {
            stream.ReadExactly(contents);
        }
        catch (EndOfStreamException error)
        {
            throw new InvalidDataException("The save file is truncated.", error);
        }
        if (stream.ReadByte() != -1)
            throw new InvalidDataException("The save file changed while it was being read.");

        if (!automatic)
            return new SlotRead(CampaignSave.Read(contents), null, false, contents.Length);

        ReadOnlySpan<byte> bytes = contents;
        if (bytes.Length <= CheckpointOverhead || !bytes[..CheckpointMagic.Length].SequenceEqual(CheckpointMagic))
            throw new InvalidDataException("The automatic checkpoint header is damaged.");

        var phase = (CheckpointPhase)bytes[CheckpointMagic.Length];
        Span<byte> checksum = stackalloc byte[SHA256.HashSizeInBytes];
        SHA256.HashData(bytes[..^SHA256.HashSizeInBytes], checksum);
        if (!Enum.IsDefined(phase) || !checksum.SequenceEqual(bytes[^SHA256.HashSizeInBytes..]))
            throw new InvalidDataException("The automatic checkpoint checksum does not match.");

        var save = CampaignSave.Read(bytes[CheckpointHeaderSize..^SHA256.HashSizeInBytes]);
        if (phase == CheckpointPhase.BeforeTurn && save.Campaign.Snapshot.IsComplete ||
            phase == CheckpointPhase.AfterTurn && save.Campaign.Snapshot.LastReport is null ||
            phase == CheckpointPhase.Handover && save.Campaign.World.Government is null)
            throw new InvalidDataException("The automatic checkpoint does not match its phase.");

        return new SlotRead(save, phase, false, contents.Length);
    }
}

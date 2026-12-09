using Sovereign.Core;

namespace Sovereign.Game;

internal sealed class SaveSlot(string path)
{
    private string BackupPath => path + ".previous";

    public bool HasFiles => File.Exists(path) || File.Exists(BackupPath);

    public void Write(Campaign campaign, CampaignDecision pendingDecision)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        byte[] contents = CampaignSave.Write(campaign, pendingDecision);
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
    }

    public (SavedCampaign Save, bool RecoveredBackup) Read()
    {
        try
        {
            return (ReadFile(path), false);
        }
        catch (Exception error) when (File.Exists(BackupPath) && error is (FileNotFoundException or InvalidDataException))
        {
            return (ReadFile(BackupPath), true);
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

    private static SavedCampaign ReadFile(string file)
    {
        using var stream = File.OpenRead(file);
        if (stream.Length > CampaignSave.MaxFileSize)
            throw new InvalidDataException("The save file is too large.");
        byte[] contents = new byte[stream.Length];
        stream.ReadExactly(contents);
        if (stream.ReadByte() != -1)
            throw new InvalidDataException("The save file changed while it was being read.");
        return CampaignSave.Read(contents);
    }
}

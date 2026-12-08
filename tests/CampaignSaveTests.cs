using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class CampaignSaveTests
{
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
    public void RejectsCorruptAndTruncatedSaves()
    {
        byte[] file = CampaignSave.Write(new Campaign(2025), TaxPolicy.Baseline);
        file[^1] ^= 1;

        Assert.Throws<InvalidDataException>(() => CampaignSave.Read(file));
        Assert.Throws<InvalidDataException>(() => CampaignSave.Read(file.AsSpan(0, 8)));
        Assert.Throws<InvalidDataException>(() => CampaignSave.Read(new byte[CampaignSave.MaxFileSize + 1]));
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

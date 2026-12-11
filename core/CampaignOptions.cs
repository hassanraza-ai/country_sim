namespace Sovereign.Core;

public enum CampaignLength { Full, Short }

public enum CampaignDifficulty { Normal, Easy, Hard }

public enum CampaignChallenge { None, NoBorrowing }

public readonly record struct CampaignOptions(
    CampaignLength Length = CampaignLength.Full,
    CampaignDifficulty Difficulty = CampaignDifficulty.Normal,
    CampaignChallenge Challenge = CampaignChallenge.None)
{
    internal bool IsValid => Enum.IsDefined(Length) && Enum.IsDefined(Difficulty) && Enum.IsDefined(Challenge);

    internal int ResolveDuration(int fullDuration) => Length == CampaignLength.Short ? 6 : fullDuration;

    internal double DemandVolatility => Difficulty switch
    {
        CampaignDifficulty.Easy => 0.7,
        CampaignDifficulty.Hard => 1.3,
        _ => 1.0,
    };

    internal int? OpeningPoliticalCapital => Difficulty switch
    {
        CampaignDifficulty.Easy => 20,
        CampaignDifficulty.Hard => 5,
        _ => null,
    };
}

using Godot;
using Sovereign.Core;

namespace Sovereign.Game;

public partial class CampaignSetupPanel : ColorRect
{
    private OptionButton length = null!;
    private OptionButton difficulty = null!;
    private CheckButton noBorrowing = null!;
    private Label description = null!;

    public event Action<CampaignOptions>? StartRequested;

    public override void _Ready()
    {
        length = GetNode<OptionButton>("%CampaignLength");
        difficulty = GetNode<OptionButton>("%CampaignDifficulty");
        noBorrowing = GetNode<CheckButton>("%NoBorrowingChallenge");
        description = GetNode<Label>("%CampaignSetupDetails");
        length.AddItem("12 months", (int)CampaignLength.Full);
        length.AddItem("6 months", (int)CampaignLength.Short);
        foreach (var preset in new[] { CampaignDifficulty.Easy, CampaignDifficulty.Normal, CampaignDifficulty.Hard })
            difficulty.AddItem(preset.ToString(), (int)preset);
        length.ItemSelected += _ => ShowDetails();
        difficulty.ItemSelected += _ => ShowDetails();
        noBorrowing.Toggled += _ => ShowDetails();
        GetNode<Button>("%CancelCampaignSetup").Pressed += Hide;
        GetNode<Button>("%StartCampaign").Pressed += () => StartRequested?.Invoke(SelectedOptions);
    }

    public void Open(CampaignOptions options)
    {
        length.Select(length.GetItemIndex((int)options.Length));
        difficulty.Select(difficulty.GetItemIndex((int)options.Difficulty));
        noBorrowing.SetPressedNoSignal(options.Challenge == CampaignChallenge.NoBorrowing);
        ShowDetails();
        Show();
        length.GrabFocus();
    }

    private CampaignOptions SelectedOptions => new((CampaignLength)length.GetSelectedId(),
        (CampaignDifficulty)difficulty.GetSelectedId(), noBorrowing.ButtonPressed ? CampaignChallenge.NoBorrowing : CampaignChallenge.None);

    private void ShowDetails()
    {
        var options = SelectedOptions;
        string election = options.Length == CampaignLength.Short ? "The legislative vote is in June." : "The legislative vote is in December.";
        string challenge = options.Difficulty switch
        {
            CampaignDifficulty.Easy => "20 starting political capital and 30% smaller demand shocks.",
            CampaignDifficulty.Hard => "5 starting political capital and 30% larger demand shocks.",
            _ => "8 starting political capital and standard demand shocks.",
        };
        description.Text = $"{election}\n{challenge}";
        if (options.Challenge == CampaignChallenge.NoBorrowing)
            description.Text += "\nFinish with public debt at or below its opening level.";
    }
}

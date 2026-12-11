using Godot;
using Sovereign.Core;

namespace Sovereign.Game;

public partial class CampaignSetupPanel : ColorRect
{
    private OptionButton length = null!;
    private OptionButton difficulty = null!;
    private OptionButton scenario = null!;
    private CheckButton noBorrowing = null!;
    private Label description = null!;

    public event Action<CampaignOptions>? StartRequested;

    public override void _Ready()
    {
        length = GetNode<OptionButton>("%CampaignLength");
        difficulty = GetNode<OptionButton>("%CampaignDifficulty");
        scenario = GetNode<OptionButton>("%CampaignScenario");
        noBorrowing = GetNode<CheckButton>("%NoBorrowingChallenge");
        description = GetNode<Label>("%CampaignSetupDetails");
        length.AddItem("12 months", (int)CampaignLength.Full);
        length.AddItem("6 months", (int)CampaignLength.Short);
        foreach (var preset in new[] { CampaignDifficulty.Easy, CampaignDifficulty.Normal, CampaignDifficulty.Hard })
            difficulty.AddItem(preset.ToString(), (int)preset);
        foreach (var selection in Enum.GetValues<CampaignScenario>())
            scenario.AddItem(Campaign.ScenarioName(selection), (int)selection);
        length.ItemSelected += _ => ShowDetails();
        difficulty.ItemSelected += _ => ShowDetails();
        scenario.ItemSelected += _ => ShowDetails();
        noBorrowing.Toggled += _ => ShowDetails();
        GetNode<Button>("%CancelCampaignSetup").Pressed += Hide;
        GetNode<Button>("%StartCampaign").Pressed += () => StartRequested?.Invoke(SelectedOptions);
    }

    public void Open(CampaignOptions options)
    {
        length.Select(length.GetItemIndex((int)options.Length));
        difficulty.Select(difficulty.GetItemIndex((int)options.Difficulty));
        scenario.Select(scenario.GetItemIndex((int)options.Scenario));
        noBorrowing.SetPressedNoSignal(options.Challenge == CampaignChallenge.NoBorrowing);
        ShowDetails();
        Show();
        length.GrabFocus();
    }

    private CampaignOptions SelectedOptions
    {
        get
        {
            var selected = (CampaignScenario)scenario.GetSelectedId();
            var challenge = selected == CampaignScenario.HarborRecovery && noBorrowing.ButtonPressed
                ? CampaignChallenge.NoBorrowing : CampaignChallenge.None;
            return new((CampaignLength)length.GetSelectedId(), (CampaignDifficulty)difficulty.GetSelectedId(), challenge, selected);
        }
    }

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
        noBorrowing.Visible = options.Scenario == CampaignScenario.HarborRecovery;
        if (options.Scenario == CampaignScenario.DebtTrap)
            description.Text += "\nLydora opens with higher public debt and operating costs. Stabilize the budget before the vote.";
        if (options.Challenge == CampaignChallenge.NoBorrowing)
            description.Text += "\nFinish with public debt at or below its opening level.";
    }
}

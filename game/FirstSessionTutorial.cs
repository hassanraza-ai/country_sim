using Godot;
using Sovereign.Core;

namespace Sovereign.Game;

public partial class FirstSessionTutorial : ColorRect
{
    private const int CouncilEventId = 4;
    private const string PreferencesPath = "user://onboarding.cfg";

    private enum Step { Welcome, Tax, Program, JanuaryResults, Council, Settlement, FollowUp, Recap }

    private Step step;
    private Campaign campaign = null!;
    private CampaignDecision pending;
    private Label title = null!;
    private Label instructions = null!;
    private Label explanation = null!;
    private OptionButton choice = null!;
    private Button next = null!;
    private Button close = null!;

    public event Action<TaxPolicy>? TaxChosen;
    public event Action<int>? ProgramChosen;
    public event Action<EventResponse>? CouncilResponseChosen;
    public event Action? AdvanceRequested;

    public override void _Ready()
    {
        title = GetNode<Label>("%TutorialTitle");
        instructions = GetNode<Label>("%TutorialInstructions");
        explanation = GetNode<Label>("%TutorialExplanation");
        choice = GetNode<OptionButton>("%TutorialChoice");
        choice.AccessibilityName = Text("TUTORIAL_DECISION_ACCESSIBILITY");
        next = GetNode<Button>("%TutorialContinue");
        close = GetNode<Button>("%TutorialClose");
        choice.ItemSelected += _ => ExplainChoice();
        next.Pressed += Continue;
        close.Pressed += Dismiss;
    }

    public static bool ShouldOffer()
    {
        var preferences = new ConfigFile();
        return preferences.Load(PreferencesPath) != Error.Ok ||
            !preferences.GetValue("tutorial", "seen", false).AsBool();
    }

    public void Open(Campaign current, CampaignDecision decision, bool welcome = false)
    {
        campaign = current;
        pending = decision;
        Show();
        if (welcome)
        {
            SetStep(Step.Welcome, Text("TUTORIAL_WELCOME_TITLE"),
                Text("TUTORIAL_WELCOME_BODY"),
                Text("TUTORIAL_START"));
        }
        else
        {
            RememberChoice();
            ShowCurrentStep();
        }
    }

    public void RefreshIfOpen(Campaign current, CampaignDecision decision)
    {
        if (Visible)
        {
            campaign = current;
            pending = decision;
            ShowCurrentStep();
        }
    }

    public void Dismiss()
    {
        RememberChoice();
        Hide();
    }

    private static void RememberChoice()
    {
        var preferences = new ConfigFile();
        preferences.Load(PreferencesPath);
        preferences.SetValue("tutorial", "seen", true);
        if (preferences.Save(PreferencesPath) != Error.Ok)
            GD.PushWarning("Could not save the tutorial preference.");
    }

    private void ShowCurrentStep()
    {
        var world = campaign.World;
        if (world.Calendar.MonthsResolved == 0 && campaign.Briefings is not null)
        {
            SetStep(Step.Tax, Text("TUTORIAL_TAX_TITLE"),
                Text("TUTORIAL_TAX_BODY"),
                Text("TUTORIAL_KEEP_TAX"));
            choice.AddItem(Format("TUTORIAL_TAX_RELIEF_OPTION", $"{campaign.IncomeTaxRate(TaxPolicy.Relief):P0}"), (int)TaxPolicy.Relief);
            choice.AddItem(Format("TUTORIAL_TAX_BASELINE_OPTION", $"{campaign.IncomeTaxRate(TaxPolicy.Baseline):P0}"), (int)TaxPolicy.Baseline);
            choice.AddItem(Format("TUTORIAL_TAX_INCREASE_OPTION", $"{campaign.IncomeTaxRate(TaxPolicy.Increase):P0}"), (int)TaxPolicy.Increase);
            choice.Select(choice.GetItemIndex((int)pending.Tax));
            ExplainChoice();
        }
        else if (world.Calendar.MonthsResolved == 1 && campaign.Briefings is not null)
        {
            var report = campaign.Snapshot.LastReport!;
            string program = report.PolicyId == 0 ? Text("TUTORIAL_NO_PROGRAM_RESULT") :
                Format("TUTORIAL_PROGRAM_RESULTS", campaign.Policies.Single(item => item.Id == report.PolicyId).Title,
                    $"{report.PolicySpending:F2}");
            var agriculture = campaign.EconomySnapshot!.Sectors.Single(item => item.Id == "AGR");
            SetStep(Step.JanuaryResults, Text("TUTORIAL_JANUARY_RESULTS_TITLE"),
                Format("TUTORIAL_JANUARY_RESULTS_BODY", $"{report.TaxRate:P0}", $"{report.Revenue - report.TariffRevenue:F2}",
                    $"{report.BudgetBalance:+0.00;-0.00;0.00}", Points(report.TaxDemandEffect), program,
                    $"{agriculture.Output:F2}", $"{agriculture.Capacity:F2}"),
                Text("TUTORIAL_ADVANCE_COUNCIL"));
        }
        else if (!world.Calendar.IsComplete && campaign.Briefings is not null && CouncilInInbox() is { } item)
        {
            var council = campaign.GetEventDefinition(item.DefinitionId);
            SetStep(Step.Council, Text("TUTORIAL_COUNCIL_TITLE"),
                Format("TUTORIAL_COUNCIL_BODY", council.Briefing),
                Format("TUTORIAL_RESOLVE_MONTH", $"{world.Calendar.Month:MMMM}"));
            foreach (var option in council.Options)
                choice.AddItem(option.Label, option.Id);
            choice.Select(pending.Event is { } saved && saved.InstanceId == item.InstanceId ? choice.GetItemIndex(saved.OptionId) : 0);
            ExplainChoice();
        }
        else if (campaign.Briefings is not null && CouncilResponse() is { } response)
        {
            ShowCouncilOutcome(response.Month, response.Option);
        }
        else
        {
            SetStep(Step.Recap, Text("TUTORIAL_RECAP_TITLE"),
                Text("TUTORIAL_RECAP_BODY"),
                Text("TUTORIAL_RETURN_TO_CAMPAIGN"));
        }
    }

    private void ShowProgram()
    {
        SetStep(Step.Program, Text("TUTORIAL_PROGRAM_TITLE"),
            Text("TUTORIAL_PROGRAM_BODY"),
            Text("TUTORIAL_RESOLVE_JANUARY"));
        choice.AddItem(Text("TUTORIAL_NO_PROGRAM_OPTION"), 0);
        var repairs = campaign.Policies.Single(item => item.Id == 1);
        choice.AddItem(Format("TUTORIAL_PROGRAM_OPTION", repairs.Title, $"{repairs.Spending:F2}"), repairs.Id);
        choice.Select(1);
        ExplainChoice();
    }

    private void ShowCouncilOutcome(DateOnly month, EventOption response)
    {
        var approval = campaign.MetricHistory.First(item => !item.IsOpening && item.Month == month).Find(MetricId.Approval)!;
        string immediate = Format("TUTORIAL_COUNCIL_IMMEDIATE", response.Label.ToLowerInvariant(),
            $"{response.Effects.Where(effect => effect.DelayMonths == 0).Sum(effect => effect.Spending):F2}",
            Points(response.Effects.Where(effect => effect.DelayMonths == 0).Sum(effect => effect.DemandGrowth)),
            $"{month:MMMM}", $"{approval.Value:F1}");
        var followUp = response.Effects.First(effect => effect.FollowUpEventId != 0);
        DateOnly due = month.AddMonths(followUp.DelayMonths);
        string followUpTitle = campaign.GetEventDefinition(followUp.FollowUpEventId).Title;
        bool appeared = campaign.World.Events!.Newspaper.Any(edition => edition.Entries.Any(entry =>
            entry.Kind == NewsKind.Briefing && entry.Headline == followUpTitle));

        if (!campaign.World.Calendar.IsComplete && campaign.World.Calendar.Month <= due)
            SetStep(Step.Settlement, Text("TUTORIAL_SETTLEMENT_TITLE"),
                Format("TUTORIAL_SETTLEMENT_BODY", immediate, $"{due:MMMM}"),
                Format("TUTORIAL_RESOLVE_MONTH", $"{campaign.World.Calendar.Month:MMMM}"));
        else
            SetStep(Step.FollowUp, Text("TUTORIAL_FOLLOW_UP_TITLE"),
                appeared ? Format("TUTORIAL_FOLLOW_UP_BODY", immediate, followUpTitle)
                    : Format("TUTORIAL_FOLLOW_UP_UNAVAILABLE", immediate),
                Text("TUTORIAL_CONTINUE_PLAYING"));
    }

    private QueuedEvent? CouncilInInbox() => campaign.World.Events?.Inbox.FirstOrDefault(item => item.DefinitionId == CouncilEventId);

    private (DateOnly Month, EventOption Option)? CouncilResponse()
    {
        var council = campaign.GetEventDefinition(CouncilEventId);
        foreach (var edition in campaign.World.Events!.Newspaper)
        {
            var entry = edition.Entries.FirstOrDefault(item => item.Kind == NewsKind.Response && item.Headline == council.Title);
            if (entry is not null)
                return (edition.Month, council.Options.Single(option => option.Label == entry.Detail));
        }

        return null;
    }

    private void SetStep(Step screen, string heading, string body, string button)
    {
        step = screen;
        title.Text = heading;
        instructions.Text = body;
        next.Text = button;
        close.Text = screen == Step.Welcome ? Text("TUTORIAL_SKIP") : Text("TUTORIAL_CLOSE");
        choice.Clear();
        choice.Visible = screen is Step.Tax or Step.Program or Step.Council;
        explanation.Hide();
        next.GrabFocus();
    }

    private void ExplainChoice()
    {
        int id = choice.GetSelectedId();
        explanation.Text = step switch
        {
            Step.Tax when id == (int)TaxPolicy.Relief => Text("TUTORIAL_TAX_RELIEF_EFFECT"),
            Step.Tax when id == (int)TaxPolicy.Increase => Text("TUTORIAL_TAX_INCREASE_EFFECT"),
            Step.Tax => Text("TUTORIAL_TAX_BASELINE_EFFECT"),
            Step.Program when id == 0 => Text("TUTORIAL_NO_PROGRAM_EFFECT"),
            Step.Program => Format("TUTORIAL_REPAIRS_EFFECT",
                $"{campaign.Policies.Single(item => item.Id == id).CapacityChange:+0.0%}"),
            Step.Council => ExplainCouncilChoice(id),
            _ => "",
        };
        explanation.Show();
    }

    private string ExplainCouncilChoice(int id)
    {
        var option = campaign.GetEventDefinition(CouncilEventId).Options.Single(item => item.Id == id);
        var effects = option.Effects.Where(effect => effect.DelayMonths == 0).ToArray();
        return Format("TUTORIAL_COUNCIL_CHOICE_EFFECT", $"{effects.Sum(effect => effect.Spending):F2}", Points(effects.Sum(effect => effect.DemandGrowth)));
    }

    private void Continue()
    {
        switch (step)
        {
            case Step.Welcome:
                RememberChoice();
                ShowCurrentStep();
                break;
            case Step.Tax:
                TaxChosen?.Invoke((TaxPolicy)choice.GetSelectedId());
                ShowProgram();
                break;
            case Step.Program:
                ProgramChosen?.Invoke(choice.GetSelectedId());
                break;
            case Step.JanuaryResults:
            case Step.Settlement:
                AdvanceRequested?.Invoke();
                break;
            case Step.Council:
                CouncilResponseChosen?.Invoke(new EventResponse(CouncilInInbox()!.InstanceId, choice.GetSelectedId()));
                break;
            default:
                Dismiss();
                break;
        }
    }

    private static string Text(string key) => TranslationServer.Translate(key).ToString();

    private static string Format(string key, params object[] arguments) => string.Format(Text(key), arguments);

    private static string Points(double rate) => Format("TUTORIAL_DEMAND_POINTS", $"{rate * 100:+0.00;-0.00;0.00}");
}

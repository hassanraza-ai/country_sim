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
            SetStep(Step.Welcome, "Your first turns in Lydora",
                "Choose a tax rate, decide whether to fund repairs, and settle a dispute in Cedar Basin’s council. Your decisions become part of this campaign.",
                "Start tutorial");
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
            SetStep(Step.Tax, "1 of 3 · Choose income tax",
                "Lower taxes support demand but collect less from each unit of output. Higher taxes raise the rate and can weaken demand.",
                "Keep this rate");
            choice.AddItem($"Tax relief · {campaign.IncomeTaxRate(TaxPolicy.Relief):P0}", (int)TaxPolicy.Relief);
            choice.AddItem($"Baseline · {campaign.IncomeTaxRate(TaxPolicy.Baseline):P0}", (int)TaxPolicy.Baseline);
            choice.AddItem($"Tax increase · {campaign.IncomeTaxRate(TaxPolicy.Increase):P0}", (int)TaxPolicy.Increase);
            choice.Select(choice.GetItemIndex((int)pending.Tax));
            ExplainChoice();
        }
        else if (world.Calendar.MonthsResolved == 1 && campaign.Briefings is not null)
        {
            var report = campaign.Snapshot.LastReport!;
            string program = report.PolicyId == 0 ? "No program spending." :
                $"{campaign.Policies.Single(item => item.Id == report.PolicyId).Title} cost {report.PolicySpending:F2}.";
            var agriculture = campaign.EconomySnapshot!.Sectors.Single(item => item.Id == "AGR");
            SetStep(Step.JanuaryResults, "January results",
                $"Income tax {report.TaxRate:P0} collected {report.Revenue - report.TariffRevenue:F2}. " +
                $"The budget balance was {report.BudgetBalance:+0.00;-0.00;0.00}. " +
                $"Tax policy shifted demand growth by {Points(report.TaxDemandEffect)}.\n\n" +
                $"{program} Agriculture produced {agriculture.Output:F2} against a capacity of {agriculture.Capacity:F2}.",
                "Advance to the council briefing");
        }
        else if (!world.Calendar.IsComplete && campaign.Briefings is not null && CouncilInInbox() is { } item)
        {
            var council = campaign.GetEventDefinition(item.DefinitionId);
            SetStep(Step.Council, "3 of 3 · Cedar Basin’s council dispute",
                $"The council is split over how to pay for roof repairs. {council.Briefing}",
                $"Resolve {world.Calendar.Month:MMMM}");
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
            SetStep(Step.Recap, "The monthly decision cycle",
                "Choose an income tax rate, decide what to fund, and respond to a briefing. Budget and Why? explain the settled numbers. The Herald keeps earlier decisions and follow-ups.",
                "Back to the campaign");
        }
    }

    private void ShowProgram()
    {
        SetStep(Step.Program, "2 of 3 · Fund a program",
            "A program spends money this turn to change conditions in a sector. Compare grain dryer repairs with keeping the money in the budget.",
            "Resolve January");
        choice.AddItem("No additional program", 0);
        var repairs = campaign.Policies.Single(item => item.Id == 1);
        choice.AddItem($"{repairs.Title} · {repairs.Spending:F2}", repairs.Id);
        choice.Select(1);
        ExplainChoice();
    }

    private void ShowCouncilOutcome(DateOnly month, EventOption response)
    {
        var approval = campaign.MetricHistory.First(item => !item.IsOpening && item.Month == month).Find(MetricId.Approval)!;
        string immediate = $"You chose {response.Label.ToLowerInvariant()}. " +
            $"The decision cost {response.Effects.Where(effect => effect.DelayMonths == 0).Sum(effect => effect.Spending):F2} " +
            $"and moved demand growth by {Points(response.Effects.Where(effect => effect.DelayMonths == 0).Sum(effect => effect.DemandGrowth))}. " +
            $"That cost appears under event spending in Budget. Government approval closed {month:MMMM} at {approval.Value:F1}%.";
        var followUp = response.Effects.First(effect => effect.FollowUpEventId != 0);
        DateOnly due = month.AddMonths(followUp.DelayMonths);
        string followUpTitle = campaign.GetEventDefinition(followUp.FollowUpEventId).Title;
        bool appeared = campaign.World.Events!.Newspaper.Any(edition => edition.Entries.Any(entry =>
            entry.Kind == NewsKind.Briefing && entry.Headline == followUpTitle));

        if (!campaign.World.Calendar.IsComplete && campaign.World.Calendar.Month <= due)
            SetStep(Step.Settlement, "The council’s first result",
                $"{immediate}\n\nThe council will hear the follow-up after {due:MMMM} resolves.", $"Resolve {campaign.World.Calendar.Month:MMMM}");
        else
            SetStep(Step.FollowUp, "Your choice carries forward",
                appeared ? $"{immediate}\n\nThe Herald recorded the follow-up under “{followUpTitle}.” Read the new briefing in Inbox."
                    : $"{immediate}\n\nThe contract would bring a follow-up in a later turn. The remaining campaign calendar limits when it can appear.",
                "Continue playing");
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
        close.Text = screen == Step.Welcome ? "Skip tutorial" : "Close tutorial";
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
            Step.Tax when id == (int)TaxPolicy.Relief => "Tax relief adds demand pressure. Revenue still depends on the output businesses can produce.",
            Step.Tax when id == (int)TaxPolicy.Increase => "The higher rate reduces demand growth. Check collected revenue after the turn.",
            Step.Tax => "The baseline rate leaves demand growth unchanged by tax policy.",
            Step.Program when id == 0 => "Keep January spending unchanged by an additional program.",
            Step.Program => $"North Farms gets {campaign.Policies.Single(item => item.Id == id).CapacityChange:+0.0%} agriculture capacity for January.",
            Step.Council => ExplainCouncilChoice(id),
            _ => "",
        };
        explanation.Show();
    }

    private string ExplainCouncilChoice(int id)
    {
        var option = campaign.GetEventDefinition(CouncilEventId).Options.Single(item => item.Id == id);
        var effects = option.Effects.Where(effect => effect.DelayMonths == 0).ToArray();
        return $"This turn · {effects.Sum(effect => effect.Spending):F2} spending · {Points(effects.Sum(effect => effect.DemandGrowth))} demand growth";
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

    private static string Points(double rate) => $"{rate * 100:+0.00;-0.00;0.00} pp";
}

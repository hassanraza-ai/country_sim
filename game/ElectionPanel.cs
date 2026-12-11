using Godot;
using Sovereign.Core;

namespace Sovereign.Game;

public partial class ElectionPanel : ScrollContainer
{
    private Campaign campaign = null!;
    private Label heading = null!;
    private Label briefing = null!;
    private Label seats = null!;
    private OptionButton actionPicker = null!;
    private OptionButton agreementPicker = null!;
    private Label details = null!;
    private Label result = null!;
    private Label legacy = null!;
    private Button confirm = null!;
    private Button save = null!;
    private Label saveStatus = null!;

    public event Action<int>? GovernmentChosen;
    public event Action? SaveRequested;

    public CampaignAction SelectedAction => campaign.CanCampaign ? (CampaignAction)actionPicker.GetSelectedId() : CampaignAction.None;

    public override void _Ready()
    {
        heading = GetNode<Label>("%VoteHeading");
        briefing = GetNode<Label>("%VoteBriefing");
        seats = GetNode<Label>("%SeatResults");
        actionPicker = GetNode<OptionButton>("%CampaignAction");
        agreementPicker = GetNode<OptionButton>("%Agreement");
        details = GetNode<Label>("%VoteDetails");
        result = GetNode<Label>("%Handover");
        legacy = GetNode<Label>("%LegacyReport");
        confirm = GetNode<Button>("%ConfirmGovernment");
        save = GetNode<Button>("%SaveElection");
        saveStatus = GetNode<Label>("%ElectionSaveStatus");
        actionPicker.ItemSelected += _ => ShowCampaignAction();
        agreementPicker.ItemSelected += _ => ShowAgreement();
        confirm.Pressed += () => GovernmentChosen?.Invoke(agreementPicker.GetSelectedId());
        save.Pressed += () => SaveRequested?.Invoke();
    }

    public void SetCampaign(Campaign current, CampaignAction pending)
    {
        campaign = current;
        bool campaigning = campaign.CanCampaign;
        var election = campaign.PoliticsSnapshot?.Election;
        var government = campaign.World.Government;
        bool formation = election is not null && government is null && campaign.HasElectionCampaign;
        actionPicker.Visible = campaigning;
        seats.Visible = election is not null;
        agreementPicker.Visible = formation;
        confirm.Visible = formation;
        details.Visible = campaigning || formation;
        result.Visible = government is not null;
        var report = campaign.LegacyReport;
        legacy.Visible = report is not null;
        if (report is not null)
            legacy.Text = DescribeLegacy(report);
        save.Visible = campaigning || election is not null;
        saveStatus.Text = "";

        if (campaigning)
        {
            int remaining = campaign.Snapshot.DurationMonths - campaign.Snapshot.MonthsResolved;
            heading.Text = "Legislative campaign";
            briefing.Text = remaining == 1
                ? $"Voting this turn · {campaign.CampaignCredits} campaign credits"
                : $"{remaining} turns to the vote · {campaign.CampaignCredits} campaign credits";
            actionPicker.Clear();
            actionPicker.AddItem("No campaign action", (int)CampaignAction.None);
            foreach (var action in campaign.CampaignActions)
            {
                actionPicker.AddItem($"{action.Name} · {action.Cost} credits", (int)action.Id);
                actionPicker.SetItemDisabled(actionPicker.ItemCount - 1, action.Cost > campaign.CampaignCredits);
            }
            actionPicker.Select(actionPicker.GetItemIndex((int)pending));
            ShowCampaignAction();
        }
        else if (election is not null)
        {
            heading.Text = government is null ? "Election results" : "Government handover";
            briefing.Text = $"{campaign.Snapshot.Month.AddMonths(-1):MMMM yyyy} vote · {election.MajoritySeats} seats for a majority";
            seats.Text = string.Join("\n", election.Parties.OrderByDescending(party => party.Seats)
                .Select(party => $"{party.Name}  ·  {party.Seats} seats  ·  {party.VoteShare:P1}"));
            if (formation)
            {
                var options = campaign.GovernmentOptions;
                agreementPicker.Clear();
                if (options.Length > 1)
                {
                    agreementPicker.AddItem("Choose an agreement", -2);
                    agreementPicker.SetItemDisabled(0, true);
                }
                foreach (var option in options)
                {
                    string label = option.Outcome == GovernmentOutcome.Coalition ? $"Agree with {option.Partner}" :
                        election.Majority is not null ? "Accept the result" : "Stand aside";
                    agreementPicker.AddItem(label, option.ChosenPartner);
                }
                agreementPicker.Select(0);
                ShowAgreement();
            }
            else if (government is not null)
            {
                result.Text = $"{DescribeGovernment(government)}\n\n" +
                    $"{campaign.Snapshot.Month:MMMM yyyy} · The new term opens and {campaign.Snapshot.Scenario} ends.";
                if (campaign.Outcome is { } outcome)
                {
                    int achieved = outcome.Objectives.Count(item => item.Status == CampaignObjectiveStatus.Met);
                    result.Text += $"\n\nObjectives reached · {achieved} of {outcome.Objectives.Length}\n" +
                        DescribeObjectives(outcome.Objectives, finished: true);
                }
            }
        }
    }

    public void ShowSaveStatus(string text) => saveStatus.Text = text;

    private static string DescribeLegacy(CampaignLegacyReport report) =>
        $"Legacy Report · {report.Score:0.00} / 100 · {report.Grade}\n" +
        $"Six-dimension average {report.BaseScore:0.00} × difficulty {report.DifficultyMultiplier:0.00} " +
        $"+ objective bonus {report.ObjectiveBonus:0.00}\n\n" +
        string.Join("\n\n", report.Dimensions.Select(dimension =>
            $"{dimension.Dimension} · {dimension.Score:0.00} / 100\n" +
            string.Join("\n", dimension.Contributors.Select(item => $"{item.Name} · {item.Points:0.00} / {item.Maximum:0}"))));

    internal static string DescribeObjectives(IEnumerable<CampaignObjective> objectives, bool finished) =>
        string.Join("\n", objectives.Select(objective =>
        {
            string title = objective.Id switch
            {
                CampaignObjectiveId.OutputGrowth => $"Grow monthly output by {objective.Target:0.#}% · {objective.Value:+0.00;-0.00;0.00}%",
                CampaignObjectiveId.BalancedMonths => $"Balanced months · {objective.Value:0} of {objective.Target:0}",
                CampaignObjectiveId.UtilityCoverage => $"Cover {objective.Target:0.#}% of utility demand with domestic supply in the final month · {objective.Value:0.0}%",
                CampaignObjectiveId.Diversification => $"Grow output outside extraction by {objective.Target:0.#}% · {objective.Value:+0.00;-0.00;0.00}%",
                CampaignObjectiveId.FormGovernment => "Form the next government as the incumbent party",
                CampaignObjectiveId.NoBorrowing => $"No Borrowing · Debt {objective.Value:F2} / {objective.Target:F2}",
                _ => throw new ArgumentOutOfRangeException(nameof(objective)),
            };
            string status = objective.Status switch
            {
                CampaignObjectiveStatus.Met => finished ? "Reached" : "On target",
                CampaignObjectiveStatus.Missed => "Missed",
                _ => "In progress",
            };
            return $"{title} · {status}";
        }));

    private void ShowCampaignAction()
    {
        var action = campaign.CampaignActions.FirstOrDefault(item => item.Id == SelectedAction);
        if (action is null)
        {
            details.Text = $"Unused credits carry to the next turn. Opposition campaigning draws {campaign.OppositionPoints:F1} points from Civic support. Your actions can win support back before the vote.";
            return;
        }

        var effects = campaign.PoliticsSnapshot!.Groups.Where(group => action.GroupPoints[group.Id] != 0)
            .Select(group => $"{group.Name}  {action.GroupPoints[group.Id]:+0;-0} pp");
        details.Text = $"{action.Description}\n\nProjected vote shift by group\n{string.Join("\n", effects)}";
    }

    private void ShowAgreement()
    {
        int partner = agreementPicker.GetSelectedId();
        var option = campaign.GovernmentOptions.FirstOrDefault(item => item.ChosenPartner == partner);
        confirm.Disabled = option is null;
        details.Text = option is null ? "Hung parliament. Choose a coalition agreement or stand aside." : DescribeGovernment(option, proposed: true);
    }

    private static string DescribeGovernment(GovernmentTransition government, bool proposed = false) => government.Outcome switch
    {
        GovernmentOutcome.Majority => $"{government.LeadParty} {(proposed ? "would return" : "returns")} to office with {government.Seats} seats.",
        GovernmentOutcome.Coalition => $"{government.LeadParty} and {government.Partner} {(proposed ? "would govern" : "govern")} with {government.Seats} seats.\nAgreement · {government.Commitment}",
        GovernmentOutcome.Opposition => government.Partner is null
            ? $"{government.LeadParty} {(proposed ? "would take" : "takes")} office with {government.Seats} seats. Harbor Civic moves into opposition."
            : $"{government.LeadParty} and {government.Partner} {(proposed ? "would take" : "take")} office with {government.Seats} seats. Harbor Civic moves into opposition.",
        _ => $"{government.LeadParty} {(proposed ? "would remain" : "remains")} in office as caretaker. Neither side has agreed to a majority government.",
    };
}

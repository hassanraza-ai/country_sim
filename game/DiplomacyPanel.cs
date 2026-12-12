using Godot;
using Sovereign.Core;

namespace Sovereign.Game;

public partial class DiplomacyPanel : ScrollContainer
{
    private Campaign campaign = null!;
    private OptionButton partner = null!;
    private OptionButton action = null!;
    private OptionButton agreement = null!;
    private Label relations = null!;
    private Label preview = null!;
    private Label queueStatus = null!;
    private Label agreements = null!;
    private Label dispatch = null!;
    private Button queue = null!;
    private Button clear = null!;
    private Control schedule = null!;
    private OptionButton scheduleMonth = null!;
    private Button book = null!;
    private Button cancelBooking = null!;
    private Label bookingStatus = null!;

    public DiplomaticOrder? PendingOrder { get; private set; }
    public event Action? OrdersChanged;

    public override void _Ready()
    {
        partner = GetNode<OptionButton>("%DiplomaticPartner");
        action = GetNode<OptionButton>("%DiplomaticAction");
        agreement = GetNode<OptionButton>("%ProposedAgreement");
        relations = GetNode<Label>("%BilateralRelations");
        preview = GetNode<Label>("%DiplomaticPreview");
        queueStatus = GetNode<Label>("%DiplomacyQueue");
        agreements = GetNode<Label>("%SignedAgreements");
        dispatch = GetNode<Label>("%DiplomaticDispatch");
        queue = GetNode<Button>("%QueueDiplomacy");
        clear = GetNode<Button>("%ClearDiplomacy");
        schedule = GetNode<Control>("%DiplomaticSchedule");
        scheduleMonth = GetNode<OptionButton>("%DiplomaticMonth");
        book = GetNode<Button>("%ScheduleDiplomacy");
        cancelBooking = GetNode<Button>("%CancelScheduledDiplomacy");
        bookingStatus = GetNode<Label>("%DiplomaticBookingStatus");
        partner.ItemSelected += _ => ShowSelection();
        action.ItemSelected += _ => ShowSelection();
        agreement.ItemSelected += _ => ShowSelection();
        scheduleMonth.ItemSelected += _ => ShowBookingControls();
        book.Pressed += BookSelectedOrder;
        cancelBooking.Pressed += CancelBooking;
        queue.Pressed += () =>
        {
            var selected = SelectedOrder();
            if (campaign.PreviewDiplomacy(selected).BlockedReason is null)
            {
                PendingOrder = selected;
                ShowSelection();
                OrdersChanged?.Invoke();
            }
        };
        clear.Pressed += () =>
        {
            PendingOrder = null;
            ShowSelection();
            OrdersChanged?.Invoke();
        };
    }

    public void SetCampaign(Campaign current, DiplomaticOrder? pending)
    {
        campaign = current;
        PendingOrder = pending;
        if (campaign.World.Diplomacy is not { } state)
            return;

        var choice = pending ?? campaign.DiplomaticOrderDue;
        int target = choice?.Target.Value ?? partner.GetSelectedId();
        partner.Clear();
        foreach (var bilateral in state.Relations)
            partner.AddItem(PartnerName(bilateral.Partner), bilateral.Partner.Value);
        partner.Select(Math.Max(0, partner.GetItemIndex(target)));

        action.Clear();
        foreach (var item in campaign.DiplomaticActions)
            action.AddItem(item.Name, (int)item.Id);
        action.Select(choice is { } saved ? action.GetItemIndex((int)saved.Action) : 0);

        agreement.Clear();
        agreement.AddItem("Talks only", (int)AgreementKind.None);
        foreach (var item in campaign.DiplomaticAgreements)
            agreement.AddItem(item.Name, (int)item.Id);
        agreement.Select(agreement.GetItemIndex((int)(choice?.Agreement ?? AgreementKind.None)));
        RefreshSchedule();
        ShowSelection();
    }

    private DiplomaticOrder SelectedOrder()
    {
        var kind = (DiplomaticAction)action.GetSelectedId();
        var proposal = kind == DiplomaticAction.Summit ? (AgreementKind)agreement.GetSelectedId() : AgreementKind.None;
        return new(new CountryId(partner.GetSelectedId()), kind, proposal);
    }

    private void ShowSelection()
    {
        var world = campaign.World;
        var state = world.Diplomacy!;
        bool closed = world.Calendar.IsComplete;
        var selected = SelectedOrder();
        var selectedPartner = state.Relations.Single(item => item.Partner == selected.Target);
        relations.Text = $"Relation {selectedPartner.Relation:+0;-0;0} · Trust {selectedPartner.Trust}/100";
        action.Visible = !closed;
        agreement.Visible = !closed && selected.Action == DiplomaticAction.Summit;
        queue.Visible = !closed;
        clear.Visible = PendingOrder is not null;
        preview.Visible = !closed;
        queueStatus.Visible = !closed;

        var forecast = campaign.PreviewDiplomacy(selected);
        var actionInfo = campaign.DiplomaticActions.Single(item => item.Id == selected.Action);
        if (selected.Agreement != AgreementKind.None)
        {
            var terms = campaign.DiplomaticAgreements.Single(item => item.Id == selected.Agreement);
            preview.Text = $"{terms.Description}\n{actionInfo.Cost:F2} to host talks";
            if (terms.MonthlyCost > 0)
                preview.Text += $" · {terms.MonthlyCost:F2} monthly if ratified";
        }
        else
        {
            preview.Text = $"{actionInfo.Description}\n{actionInfo.Cost:F2} spending";
            if (forecast.BlockedReason is null)
                preview.Text += $" · Relation {actionInfo.Relation:+0;-0;0} · Trust {actionInfo.Trust:+0;-0;0}";
        }
        if ((forecast.BlockedReason ?? forecast.RefusalReason) is { } reason)
            preview.Text += $"\n{reason}";
        else if (selected.Agreement != AgreementKind.None)
            preview.Text += $"\nExpected to take effect in {world.Calendar.Month.AddMonths(1):MMMM}.";
        if (campaign.PreviewGovernance(new CampaignDecision(TaxPolicy.Baseline, Diplomacy: selected)) is { } governance)
            preview.Text += $"\n{governance.Diplomacy.PoliticalCapital} political capital · {governance.Diplomacy.AdministrativeCapacity} administrative capacity";

        queue.Disabled = forecast.BlockedReason is not null;
        var due = campaign.DiplomaticOrderDue;
        queue.Text = due is null ? "Queue order" : "Use this order this month";
        clear.Text = due is null ? "Clear order" : "Use booked order";
        queueStatus.Text = PendingOrder is { } pending ? $"Queued · {DescribeOrder(pending)}" :
            due is { } scheduled ? $"Due this month · {DescribeOrder(scheduled)}" : "One diplomatic order may be queued each turn.";
        if (PendingOrder is null && due is { } booked && campaign.PreviewDiplomacy(booked).BlockedReason is { } blocked)
            queueStatus.Text += $"\n{blocked} Replace or cancel the booking.";
        ShowBookingControls();
        var termsList = state.Agreements.Where(item => item.Partner is null || item.Partner == selected.Target).Select(item =>
        {
            string name = campaign.DiplomaticAgreements.Single(terms => terms.Id == item.Kind).Name;
            string status = item.Starts >= world.Calendar.Month ? $"Starts {item.Starts:MMMM}" : "In force";
            string through = item.Expires is { } expires ? $" · Through {expires.AddMonths(-1):MMMM}" : "";
            return $"{name} · {status}{through}";
        }).Concat(state.Sanctions.Where(item => item.Partner == selected.Target)
            .Select(item => $"Sanctions · Through {item.Expires.AddMonths(-1):MMMM}")).ToArray();
        agreements.Text = termsList.Length > 0 ? string.Join("\n", termsList) : "No agreements or sanctions with this partner.";
        dispatch.Visible = state.LastDispatch is not null;
        if (state.LastDispatch is { } last)
            dispatch.Text = $"{last.Month:MMMM} · {DescribeOrder(last.Order)}\n{last.Result}";
    }

    private void RefreshSchedule(DateOnly? selected = null)
    {
        var calendar = campaign.World.Calendar;
        bool due = campaign.DiplomaticOrderDue is not null;
        schedule.Visible = campaign.SupportsDiplomaticSchedule && !calendar.IsComplete && (due || calendar.MonthsRemaining > 1);
        if (!schedule.Visible)
            return;

        scheduleMonth.Clear();
        for (int offset = due ? 0 : 1; offset < calendar.MonthsRemaining; offset++)
        {
            var month = calendar.Month.AddMonths(offset);
            var booking = campaign.GetScheduledDiplomacy(month);
            string label = booking is null ? $"{month:MMMM yyyy}" : $"{month:MMMM yyyy} · {DescribeOrder(booking.Order)}";
            scheduleMonth.AddItem(label, month.DayNumber);
        }
        scheduleMonth.Select(selected is { } date ? Math.Max(0, scheduleMonth.GetItemIndex(date.DayNumber)) : 0);
    }

    private DateOnly SelectedBookingMonth => DateOnly.FromDayNumber(scheduleMonth.GetSelectedId());

    private void ShowBookingControls()
    {
        if (!schedule.Visible)
            return;

        var month = SelectedBookingMonth;
        var booking = campaign.GetScheduledDiplomacy(month);
        bool due = month == campaign.World.Calendar.Month;
        string? blocked = due ? null : campaign.DiplomacyBookingBlockedReason(month, SelectedOrder());
        book.Visible = !due;
        book.Disabled = blocked is not null;
        book.Text = booking is null ? "Schedule order" : "Replace booking";
        cancelBooking.Visible = booking is not null;
        bookingStatus.Text = blocked ?? "";
        bookingStatus.Visible = blocked is not null;
    }

    private void BookSelectedOrder()
    {
        var month = SelectedBookingMonth;
        campaign.ScheduleDiplomacy(month, SelectedOrder());
        RefreshSchedule(month);
        ShowSelection();
        OrdersChanged?.Invoke();
    }

    private void CancelBooking()
    {
        var month = SelectedBookingMonth;
        campaign.CancelScheduledDiplomacy(month);
        RefreshSchedule(month);
        ShowSelection();
        OrdersChanged?.Invoke();
    }

    private string PartnerName(CountryId id) => campaign.World.GetCountry(id).Name;

    internal string DescribeOrder(DiplomaticOrder order)
    {
        string name = order.Agreement == AgreementKind.None
            ? campaign.DiplomaticActions.Single(item => item.Id == order.Action).Name
            : campaign.DiplomaticAgreements.Single(item => item.Id == order.Agreement).Name;
        return $"{PartnerName(order.Target)} · {name}";
    }
}

using Godot;
using Sovereign.Core;

namespace Sovereign.Game;

public partial class CabinetPanel : ScrollContainer
{
    private Campaign campaign = null!;
    private OptionButton portfolio = null!;
    private OptionButton task = null!;
    private Label minister = null!;
    private Label forecast = null!;
    private Label queued = null!;
    private Label budget = null!;
    private Button assign = null!;
    private Button clear = null!;

    public MinisterialOrders PendingOrders { get; private set; }
    public event Action? PendingOrdersChanged;

    public override void _Ready()
    {
        portfolio = GetNode<OptionButton>("%CabinetPortfolio");
        task = GetNode<OptionButton>("%MinisterialTask");
        minister = GetNode<Label>("%MinisterDetails");
        forecast = GetNode<Label>("%MinisterialForecast");
        queued = GetNode<Label>("%MinisterialQueue");
        budget = GetNode<Label>("%CabinetBudget");
        assign = GetNode<Button>("%AssignMinisterialTask");
        clear = GetNode<Button>("%ClearMinisterialTask");
        portfolio.ItemSelected += _ => ShowPortfolio();
        task.ItemSelected += _ => ShowForecast();
        assign.Pressed += () => SetOrder(task.GetSelectedId());
        clear.Pressed += () => SetOrder(0);
    }

    public void SetCampaign(Campaign current, MinisterialOrders pending)
    {
        campaign = current;
        PendingOrders = pending;
        if (campaign.Ministers.IsEmpty)
            return;

        int selected = portfolio.GetSelectedId();
        portfolio.Clear();
        foreach (var member in campaign.Ministers)
            portfolio.AddItem(PortfolioName(member.Portfolio), (int)member.Portfolio);
        portfolio.Select(Math.Max(0, portfolio.GetItemIndex(selected)));
        ShowPortfolio();
    }

    public void ShowBudget(string summary) => budget.Text = summary;

    private MinisterPortfolio SelectedPortfolio => (MinisterPortfolio)portfolio.GetSelectedId();

    private void ShowPortfolio()
    {
        var member = campaign.Ministers.Single(item => item.Portfolio == SelectedPortfolio);
        minister.Text = $"{member.Name} · Competence {member.Competence}/100";
        task.Clear();
        foreach (var item in campaign.MinisterialTasks.Where(item => item.Portfolio == SelectedPortfolio))
            task.AddItem(item.Title, item.Id);
        task.Select(Math.Max(0, task.GetItemIndex(PendingOrders.TaskFor(SelectedPortfolio))));
        ShowForecast();
    }

    private void ShowForecast()
    {
        var selection = default(MinisterialOrders).Assign(SelectedPortfolio, task.GetSelectedId());
        var result = campaign.PreviewMinisterialTasks(selection).Single();
        var cost = result.Task.Cost;
        forecast.Text = $"{result.Task.Description}\n{cost.PoliticalCapital} political capital · " +
            $"{cost.AdministrativeCapacity} administrative capacity\n{DescribeEffect(campaign, result)}";
        int selectedTask = PendingOrders.TaskFor(SelectedPortfolio);
        assign.Text = selectedTask == 0 ? "Assign task" : "Replace task";
        assign.Disabled = selectedTask == result.Task.Id;
        clear.Visible = selectedTask != 0;

        var tasks = campaign.PreviewMinisterialTasks(PendingOrders);
        queued.Text = tasks.IsEmpty ? "One task per minister each month." : string.Join("\n",
            tasks.Select(item => $"{PortfolioName(item.Task.Portfolio)} · {item.Task.Title}"));
    }

    private void SetOrder(int id)
    {
        PendingOrders = PendingOrders.Assign(SelectedPortfolio, id);
        ShowForecast();
        PendingOrdersChanged?.Invoke();
    }

    private static string PortfolioName(MinisterPortfolio value) =>
        value == MinisterPortfolio.PublicServices ? "Public services" : value.ToString();

    public static string DescribeEffect(Campaign current, MinisterialTaskResult result)
    {
        string spending = result.NetSpending < 0 ? $"{-result.NetSpending:F2} net savings" : $"{result.NetSpending:F2} spending";
        if (result.Task.SectorId is not { } sectorId)
            return spending;

        string sector = current.EconomySnapshot!.Sectors.Single(item => item.Id == sectorId).Name;
        string effect = $"{spending} · {sector}";
        if (result.DemandGrowth != 0)
            effect += $" +{result.DemandGrowth * 100:0.##}% demand growth";
        if (result.CapacityChange != 0)
            effect += $" +{result.CapacityChange * 100:0.##}% capacity this month";
        return effect;
    }
}

using System.Collections.Immutable;
using Godot;
using Sovereign.Core;

namespace Sovereign.Game;

public partial class MetricPanel : ScrollContainer
{
    private static readonly (MetricId Id, string Name, string Unit, string Explanation)[] Metrics =
    [
        (MetricId.MonthlyOutput, "Monthly output", "Scenario units", "Sector output changes as demand and export orders meet capacity and staffing limits."),
        (MetricId.Employment, "Employment", "Thousand jobs", "Each sector hires in proportion to its output."),
        (MetricId.Unemployment, "Unemployment", "Percent of the labor force", "Gains in sector jobs lower unemployment. The labor force is fixed in this scenario."),
        (MetricId.ConsumerPrices, "Consumer prices", "Price index", "Each sector’s prices count according to its share of the consumer basket. Shortages and import costs can move prices."),
        (MetricId.Inflation, "Monthly inflation", "Percent", "Each sector’s weighted price change contributes to the monthly inflation rate."),
        (MetricId.Approval, "Government approval", "Percent", "Voter groups react to jobs, prices, the budget, and tax rates. Their population weights determine national approval."),
        (MetricId.Revenue, "Revenue", "Scenario units", "The government collects income tax on output and duties on imports."),
        (MetricId.Spending, "Spending", "Scenario units", "Operating costs, event responses, and extra conflict supplies make up spending."),
        (MetricId.BudgetBalance, "Budget balance", "Scenario units", "Revenue adds to the balance. Spending reduces it."),
        (MetricId.PublicDebt, "Public debt", "Scenario units", "Spending raises public debt. Revenue lowers it."),
    ];

    private ImmutableArray<MetricMonth> history = [];
    private OptionButton metricPicker = null!;
    private OptionButton monthPicker = null!;
    private Label value = null!;
    private Label change = null!;
    private Label historyHeading = null!;
    private Label breakdownHeading = null!;
    private Label explanation = null!;
    private Label contributorNames = null!;
    private Label contributorAmounts = null!;
    private Label demand = null!;
    private MetricHistoryChart chart = null!;
    private (MetricMonth Month, MetricReading Reading)[] series = [];

    public override void _Ready()
    {
        metricPicker = GetNode<OptionButton>("%MetricPicker");
        monthPicker = GetNode<OptionButton>("%MonthPicker");
        value = GetNode<Label>("%MetricValue");
        change = GetNode<Label>("%MetricChange");
        historyHeading = GetNode<Label>("%HistoryHeading");
        breakdownHeading = GetNode<Label>("%BreakdownHeading");
        explanation = GetNode<Label>("%MetricExplanation");
        contributorNames = GetNode<Label>("%ContributorNames");
        contributorAmounts = GetNode<Label>("%ContributorAmounts");
        demand = GetNode<Label>("%DemandDrivers");
        chart = GetNode<MetricHistoryChart>("%MetricChart");
        metricPicker.ItemSelected += _ => RefreshSeries();
        monthPicker.ItemSelected += _ => ShowMonth();
    }

    public void SetHistory(ImmutableArray<MetricMonth> months)
    {
        history = months;
        int previousId = metricPicker.GetSelectedId();
        metricPicker.Clear();
        foreach (var metric in Metrics)
        {
            if (history.Any(month => month.Find(metric.Id) is not null))
                metricPicker.AddItem(metric.Name, (int)metric.Id);
        }

        metricPicker.Select(Math.Max(0, metricPicker.GetItemIndex(previousId)));
        RefreshSeries();
    }

    public void SelectMetric(MetricId id)
    {
        int index = metricPicker.GetItemIndex((int)id);
        if (index >= 0)
        {
            metricPicker.Select(index);
            RefreshSeries();
        }
    }

    private void RefreshSeries()
    {
        var id = (MetricId)metricPicker.GetSelectedId();
        series = history.Select(month => (Month: month, Reading: month.Find(id)))
            .Where(point => point.Reading is not null)
            .Select(point => (point.Month, point.Reading!)).ToArray();
        monthPicker.Clear();
        foreach (var (month, _) in series)
            monthPicker.AddItem(month.IsOpening ? "Opening position" : $"{month.Month:MMMM yyyy}");

        monthPicker.Select(series.Length - 1);
        ShowMonth();
    }

    private void ShowMonth()
    {
        int index = monthPicker.Selected;
        var (month, reading) = series[index];
        var metric = Metrics.Single(item => item.Id == reading.Id);
        bool percent = reading.Id is MetricId.Unemployment or MetricId.Inflation or MetricId.Approval;
        string changeUnit = percent ? " pp" : "";
        value.Text = percent ? $"{reading.Value:F2}%" : $"{reading.Value:N2}";
        change.Text = reading.PreviousValue is { } previous
            ? $"Month change  {Signed(reading.Value - previous)}{changeUnit}"
            : month.IsOpening ? "Opening baseline" : "First recorded month";
        historyHeading.Text = $"Monthly history · {metric.Unit}";
        chart.SetSeries(series.Select(point =>
            (point.Month.IsOpening ? "Start" : $"{point.Month.Month:MMM}", point.Reading.Value)).ToArray(), index);
        explanation.Text = reading.Id == MetricId.MonthlyOutput && month.Find(MetricId.Employment) is null
            ? "Underlying growth, tax policy, and demand shocks change output under these campaign rules."
            : metric.Explanation;

        var contributors = reading.Contributors.Where(item => Math.Abs(item.Amount) >= 0.005)
            .OrderByDescending(item => Math.Abs(item.Amount)).ToArray();
        breakdownHeading.Text = reading.ExplainsLevel || reading.PreviousValue is null
            ? "Contributors to this value"
            : "Contributors to the change";
        breakdownHeading.Visible = !month.IsOpening;
        contributorNames.Visible = !month.IsOpening;
        contributorAmounts.Visible = !month.IsOpening;
        contributorNames.Text = contributors.Length == 0 ? "No contributions at this precision" :
            string.Join("\n", contributors.Select(item => item.Name));
        contributorAmounts.Text = string.Join("\n", contributors.Select(item => Signed(item.Amount) + changeUnit));

        demand.Visible = reading.Id == MetricId.MonthlyOutput && month.Find(MetricId.Employment) is not null && !month.IsOpening;
        if (demand.Visible)
        {
            demand.Text = "Domestic demand drivers\n" + string.Join("  ·  ", month.DemandDrivers
                .Where(driver => Math.Abs(driver.Amount) >= 0.005)
                .Select(driver => $"{driver.Name} {Signed(driver.Amount)} pp"));
        }
    }

    private static string Signed(double value) => Math.Abs(value) < 0.005 ? "0.00" : $"{value:+0.00;-0.00;0.00}";
}

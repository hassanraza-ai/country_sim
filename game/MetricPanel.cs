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
        (MetricId.Unemployment, "Unemployment", "Percent of the labor force", "Gains in sector jobs lower unemployment. A larger labor force raises it if hiring stays the same."),
        (MetricId.ConsumerPrices, "Consumer prices", "Price index", "Each sector’s prices count according to its share of the consumer basket. Shortages and import costs can move prices."),
        (MetricId.Inflation, "Monthly inflation", "Percent", "Each sector’s weighted price change contributes to the monthly inflation rate."),
        (MetricId.Approval, "Government approval", "Percent", "Voter groups react to jobs, prices, the budget, and tax rates. Their population weights determine national approval."),
        (MetricId.Revenue, "Revenue", "Scenario units", "The government collects income tax on output and duties on imports."),
        (MetricId.Spending, "Spending", "Scenario units", "The accounts combine operations, programs, diplomacy, events, extra supplies, and ministerial work."),
        (MetricId.BudgetBalance, "Budget balance", "Scenario units", "Revenue adds to the balance. Spending reduces it."),
        (MetricId.PublicDebt, "Public debt", "Scenario units", "Spending raises public debt. Revenue lowers it."),
        (MetricId.DomesticUtilityCoverage, "Domestic utility coverage", "Percent",
            "Domestic utility output divided by utility demand, capped at 100%. Imports can satisfy additional demand."),
        (MetricId.NonExtractionOutputGrowth, "Growth outside extraction", "Percent",
            "Combined output in the other seven sectors relative to the opening month."),
        (MetricId.PrimaryBalance, "Primary balance", "Scenario units",
            "Revenue minus all spending except interest. It shows whether current policy would balance the budget before debt costs."),
        (MetricId.AnnualDebtInterestRate, "Annual debt interest rate", "Percent",
            "The base annual rate plus the risk premium on the opening debt ratio. The budget charges one twelfth of this annual rate on opening public debt."),
        (MetricId.BankDeposits, "Bank deposits", "Scenario units", "Deposits fund lending. Higher policy rates attract more deposits in this scenario."),
        (MetricId.BankLoans, "Bank loans", "Scenario units", "Lower rates stimulate lending. Deposits determine how much banks can lend."),
        (MetricId.LoanToDepositRatio, "Loans to deposits", "Percent", "Loans divided by deposits. Banks restrict lending when they reach the funding limit."),
        (MetricId.NominalWages, "Nominal wages", "Wage index", "Sector pay adjusts gradually to prior inflation and hiring. Opening job shares determine the national index."),
        (MetricId.RealWages, "Real wages", "Wage index", "Nominal wages adjusted for consumer prices. Changes in purchasing power influence demand the following month."),
        (MetricId.CoreInflation, "Core inflation", "Percent", "Monthly price change in the consumer basket excluding agriculture and food, and utilities."),
        (MetricId.MonthlyEmissions, "Monthly emissions", "Scenario units",
            "Modeled emissions from fuel burned for power, manufacturing, and agriculture."),
        (MetricId.EmissionsPerMillionResidents, "Emissions per million residents", "Scenario units per million residents",
            "Monthly emissions divided by Lydora’s population in millions."),
        (MetricId.EmissionsPerHundredOutputUnits, "Emissions per 100 output units", "Scenario units per 100 units of output",
            "Monthly emissions per 100 units of domestic economic output."),
        (MetricId.AirPollution, "Air pollution", "Scenario units",
            "Local pollution from thermal power and manufacturing. A share disperses each month. The remaining stock affects farm and factory output in the following month."),
        (MetricId.DomesticFoodCoverage, "Food demand covered", "Percent",
            "Share of domestic food demand supplied by local farms and market imports."),
        (MetricId.AgriculturalReservoir, "Agricultural reservoir", "Scenario units",
            "Seasonal recharge and rainfall anomalies change the water available. Spill and farm withdrawals reduce the amount left at the end of a month."),
        (MetricId.DomesticGeneration, "Domestic power generation", "Scenario units",
            "Electricity supplied by wind, solar, hydro, and fuel-fired plants within available grid capacity."),
        (MetricId.PowerFuelStock, "Power plant fuel", "Scenario units",
            "Fuel imports and domestic extraction replenish the stock. Thermal generation draws down the available fuel."),
        (MetricId.RenewableGenerationShare, "Renewable electricity share", "Percent",
            "Wind, solar, hydro, and wind power released from storage as a share of electricity supplied domestically."),
        (MetricId.GridStorage, "Grid battery charge", "Scenario units",
            "Stored wind energy rises when the batteries charge. Conversion losses and power sent back to the grid lower the stored balance."),
        (MetricId.GrainReserves, "Grain reserve stock", "Scenario units",
            "Surplus purchases build up the food reserve. Releases and spoilage reduce the stock."),
        (MetricId.UnmetUtilityDemand, "Unmet utility demand", "Scenario units",
            "Electricity demand that remains after domestic power and electricity imports."),
        (MetricId.PowerFuelImports, "Power plant fuel imports", "Scenario units",
            "Fuel brought in for thermal power plants this month, broken down by supplier."),
    ];

    private ImmutableArray<MetricMonth> history = [];
    private OptionButton metricPicker = null!;
    private OptionButton monthPicker = null!;
    private Label value = null!;
    private Label change = null!;
    private Label historyHeading = null!;
    private Label breakdownHeading = null!;
    private Label explanation = null!;
    private Label provenance = null!;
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
        provenance = GetNode<Label>("%MetricProvenance");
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
            var requiredBaseline = metric.Id switch
            {
                MetricId.Revenue or MetricId.Spending or MetricId.BudgetBalance => MetricId.PublicDebt,
                MetricId.Inflation => MetricId.ConsumerPrices,
                _ => metric.Id,
            };
            var availability = metric.Id is MetricId.PrimaryBalance or MetricId.AnnualDebtInterestRate or MetricId.CoreInflation
                or MetricId.MonthlyEmissions or MetricId.AirPollution or MetricId.DomesticFoodCoverage or MetricId.DomesticGeneration
                or MetricId.RenewableGenerationShare or MetricId.EmissionsPerMillionResidents or MetricId.EmissionsPerHundredOutputUnits
                or MetricId.UnmetUtilityDemand or MetricId.PowerFuelImports
                ? history[^1] : history[0];
            if (availability.Find(requiredBaseline) is not null)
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

        monthPicker.Disabled = series.Length == 0;
        if (monthPicker.Disabled)
            monthPicker.AddItem("No settled month");
        monthPicker.Select(monthPicker.ItemCount - 1);
        ShowMonth();
    }

    private void ShowMonth()
    {
        var metric = Metrics.Single(item => item.Id == (MetricId)metricPicker.GetSelectedId());
        historyHeading.Text = $"Monthly history · {metric.Unit}";
        historyHeading.Visible = chart.Visible = series.Length > 0;
        provenance.Visible = series.Length > 0;
        if (series.Length == 0)
        {
            value.Text = "—";
            change.Text = "Available after the first turn";
            explanation.Text = metric.Explanation;
            breakdownHeading.Visible = contributorNames.Visible = contributorAmounts.Visible = demand.Visible = false;
            return;
        }

        int index = monthPicker.Selected;
        var (month, reading) = series[index];
        bool percent = metric.Unit.StartsWith("Percent", StringComparison.Ordinal);
        string changeUnit = percent ? " pp" : "";
        value.Text = percent ? $"{reading.Value:F2}%" : $"{reading.Value:N2}";
        change.Text = reading.PreviousValue is { } previous
            ? $"Month change  {Signed(reading.Value - previous)}{changeUnit}"
            : month.IsOpening ? "Opening baseline" : "First recorded month";
        chart.SetSeries(series.Select(point =>
            (point.Month.IsOpening ? "Start" : $"{point.Month.Month:MMM}", point.Reading.Value)).ToArray(), index);
        explanation.Text = reading.Id == MetricId.MonthlyOutput && month.Find(MetricId.Employment) is null
            ? "Underlying growth, tax policy, and demand shocks change output under these campaign rules."
            : metric.Explanation;
        var source = reading.Provenance;
        string basis = source.Confidence switch
        {
            MetricConfidence.AuthoredBaseline => "Opening scenario values",
            MetricConfidence.Reconciled => "Settled turn · Contributors reconcile",
            _ => "Settled turn · Contributors differ from the total",
        };
        provenance.Text = $"{source.Owner} · {source.Month:MMMM yyyy} · Rules v{source.RulesVersion}\n{basis}";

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

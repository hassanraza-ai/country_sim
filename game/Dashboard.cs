using Godot;
using Sovereign.Core;

namespace Sovereign.Game;

public partial class Dashboard : Control
{
    private const ulong ScenarioSeed = 2025;
    private Campaign campaign = new(ScenarioSeed);
    private Label heading = null!;
    private Label overview = null!;
    private Label report = null!;
    private Label economyDetails = null!;
    private OptionButton taxPolicy = null!;
    private Button endMonth = null!;
    private Label saveStatus = null!;
    private SaveSlot saveSlot = null!;

    public override void _Ready()
    {
        heading = GetNode<Label>("%Heading");
        overview = GetNode<Label>("%Overview");
        report = GetNode<Label>("%Report");
        economyDetails = GetNode<Label>("%EconomyDetails");
        taxPolicy = GetNode<OptionButton>("%TaxPolicy");
        endMonth = GetNode<Button>("%EndMonth");
        saveStatus = GetNode<Label>("%SaveStatus");
        saveSlot = new SaveSlot(ProjectSettings.GlobalizePath("user://harbor-recovery.svrn"));

        taxPolicy.AddItem("Tax relief", (int)TaxPolicy.Relief);
        taxPolicy.AddItem("Baseline", (int)TaxPolicy.Baseline);
        taxPolicy.AddItem("Tax increase", (int)TaxPolicy.Increase);
        taxPolicy.Select(1);
        endMonth.Pressed += ResolveMonth;
        GetNode<Button>("%Save").Pressed += Save;
        GetNode<Button>("%Load").Pressed += Load;
        GetNode<Button>("%Restart").Pressed += Restart;
        Refresh(campaign.Snapshot);
    }

    private void ResolveMonth()
    {
        var policy = (TaxPolicy)taxPolicy.GetSelectedId();
        Refresh(campaign.EndMonth(policy));
        taxPolicy.Select(1);
        saveStatus.Text = "";
    }

    private void Save()
    {
        try
        {
            saveSlot.Write(campaign, (TaxPolicy)taxPolicy.GetSelectedId());
            saveStatus.Text = "Campaign saved.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning(error.Message);
            saveStatus.Text = "Could not write the save file.";
        }
    }

    private void Load()
    {
        try
        {
            var (save, recoveredBackup) = saveSlot.Read();
            campaign = save.Campaign;
            taxPolicy.Select(taxPolicy.GetItemIndex((int)save.PendingPolicy));
            Refresh(campaign.Snapshot);
            saveStatus.Text = recoveredBackup ? "Loaded the previous save." : "Campaign loaded.";
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            saveStatus.Text = "No saved campaign yet.";
        }
        catch (InvalidDataException error)
        {
            saveStatus.Text = error.Message;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            saveStatus.Text = "Could not read the save file.";
        }
    }

    private void Restart()
    {
        campaign = new Campaign(ScenarioSeed);
        saveStatus.Text = "";
        taxPolicy.Select(1);
        Refresh(campaign.Snapshot);
    }

    private void Refresh(CampaignSnapshot snapshot)
    {
        heading.Text = snapshot.Country;
        string turn = snapshot.IsComplete
            ? "Campaign complete"
            : $"{snapshot.Month:MMMM yyyy} · Month {snapshot.MonthsResolved + 1} of {snapshot.DurationMonths}";
        overview.Text = $"""
            {snapshot.Scenario} · {turn}
            Monthly output  {snapshot.MonthlyOutput:F2}
            Public debt  {snapshot.PublicDebt:F2}
            """;

        report.Text = snapshot.LastReport is { } month
            ? $"""
                {month.Month:MMMM yyyy} · Income tax {month.TaxRate:P0}
                Revenue {month.Revenue:F2} · Spending {month.Spending:F2}
                Budget balance {month.BudgetBalance:+0.00;-0.00;0.00}

                What moved demand
                Underlying growth  {PercentagePoints(month.BaseGrowthRate)}
                Tax effect on demand  {PercentagePoints(month.TaxDemandEffect)}
                Demand shock  {PercentagePoints(month.DemandShock)}
                """
            : "Tax relief supports demand. Higher taxes raise revenue. Choose a policy and end the month to see the effects.";

        var economy = campaign.EconomySnapshot;
        economyDetails.Visible = economy is not null;
        if (economy is not null)
        {
            string sectorOutput = string.Join("\n", economy.Sectors.Select(
                sector => $"{sector.Name}  {sector.Output:F2} / {sector.Capacity:F2}"));
            economyDetails.Text = $"""
                Employment  {economy.EmploymentThousands:F1} thousand
                Unemployment  {economy.UnemploymentRate:P1}
                Consumer price index  {economy.ConsumerPriceIndex:F2}
                Monthly inflation  {economy.MonthlyInflation:P2}
                Unmet demand  {economy.TotalDemand - economy.Output:F2}

                Sector output / capacity
                {sectorOutput}
                """;
        }

        taxPolicy.Disabled = snapshot.IsComplete;
        endMonth.Disabled = snapshot.IsComplete;
    }

    private static string PercentagePoints(double rate) => $"{rate * 100:+0.00;-0.00;0.00} pp";
}

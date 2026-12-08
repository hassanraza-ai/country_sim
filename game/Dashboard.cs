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
    private Label politicsDetails = null!;
    private Label tradeDetails = null!;
    private Label provinceDetails = null!;
    private OptionButton taxPolicy = null!;
    private OptionButton tariffPolicy = null!;
    private Button endMonth = null!;
    private Label saveStatus = null!;
    private SaveSlot saveSlot = null!;

    public override void _Ready()
    {
        heading = GetNode<Label>("%Heading");
        overview = GetNode<Label>("%Overview");
        report = GetNode<Label>("%Report");
        economyDetails = GetNode<Label>("%EconomyDetails");
        politicsDetails = GetNode<Label>("%PoliticsDetails");
        tradeDetails = GetNode<Label>("%TradeDetails");
        provinceDetails = GetNode<Label>("%ProvinceDetails");
        tariffPolicy = GetNode<OptionButton>("%TariffPolicy");
        taxPolicy = GetNode<OptionButton>("%TaxPolicy");
        endMonth = GetNode<Button>("%EndMonth");
        saveStatus = GetNode<Label>("%SaveStatus");
        saveSlot = new SaveSlot(ProjectSettings.GlobalizePath("user://harbor-recovery.svrn"));

        taxPolicy.AddItem("Tax relief", (int)TaxPolicy.Relief);
        taxPolicy.AddItem("Baseline", (int)TaxPolicy.Baseline);
        taxPolicy.AddItem("Tax increase", (int)TaxPolicy.Increase);
        taxPolicy.Select(1);
        tariffPolicy.AddItem("Standard import tariff", (int)TariffPolicy.Standard);
        tariffPolicy.AddItem("Reduced import tariff", (int)TariffPolicy.Reduced);
        tariffPolicy.AddItem("Raised import tariff", (int)TariffPolicy.Raised);
        tariffPolicy.Select(0);
        endMonth.Pressed += ResolveMonth;
        GetNode<Button>("%Save").Pressed += Save;
        GetNode<Button>("%Load").Pressed += Load;
        GetNode<Button>("%Restart").Pressed += Restart;
        Refresh(campaign.World);

        if (OS.IsDebugBuild())
            GD.Print("SOVEREIGN dashboard ready.");
    }

    private void ResolveMonth()
    {
        Refresh(campaign.AdvanceMonth(SelectedDecision()));
        taxPolicy.Select(1);
        saveStatus.Text = "";
    }

    private void Save()
    {
        try
        {
            saveSlot.Write(campaign, SelectedDecision());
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
            taxPolicy.Select(taxPolicy.GetItemIndex((int)save.PendingDecision.Tax));
            tariffPolicy.Select(tariffPolicy.GetItemIndex((int)save.PendingDecision.Tariff));
            Refresh(campaign.World);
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
        tariffPolicy.Select(0);
        taxPolicy.Select(1);
        Refresh(campaign.World);
    }

    private void Refresh(WorldSnapshot snapshot)
    {
        var calendar = snapshot.Calendar;
        var player = snapshot.PlayerCountry;
        var systems = player.Systems!;
        heading.Text = player.Name;
        string turn = calendar.IsComplete
            ? "Campaign complete"
            : $"{calendar.Month:MMMM yyyy} · Month {calendar.MonthsResolved + 1} of {calendar.DurationMonths}";
        overview.Text = $"""
            {snapshot.Scenario} · {turn}
            Monthly output  {systems.MonthlyOutput:F2}
            Public debt  {systems.PublicDebt:F2}
            """;

        report.Text = systems.LastReport is { } month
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

        var economy = systems.Economy;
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
                Unmet domestic demand  {(systems.Trade?.UnmetDomesticDemand ?? economy.TotalDemand - economy.Output):F2}

                Sector output / capacity
                {sectorOutput}
                """;
        }

        RefreshPolitics(systems.Politics);
        RefreshTrade(systems.Trade);
        string provinces = string.Join("\n", snapshot.Provinces.Where(province => province.CountryId == player.Id)
            .Select(province => $"{province.Name}  {province.Population:N0}"));
        provinceDetails.Text = $"Provinces · Population\n{provinces}";
        tariffPolicy.Visible = campaign.SupportsTrade;
        tariffPolicy.Disabled = calendar.IsComplete;
        taxPolicy.Disabled = calendar.IsComplete;
        endMonth.Disabled = calendar.IsComplete;
    }

    private CampaignDecision SelectedDecision() => new(
        (TaxPolicy)taxPolicy.GetSelectedId(), (TariffPolicy)tariffPolicy.GetSelectedId());

    private void RefreshTrade(TradeSnapshot? trade)
    {
        tradeDetails.Visible = campaign.SupportsTrade;
        if (trade is null)
        {
            tradeDetails.Text = "Trade with Northshore and Eastmark begins after the first month.";
            return;
        }

        string partners = string.Join("\n", trade.Flows.GroupBy(flow => flow.Partner).Select(partner =>
            $"{partner.Key}  Exports {partner.Sum(flow => flow.ExportValue):F2} · Imports {partner.Sum(flow => flow.ImportValue):F2}"));
        tradeDetails.Text = $"""
            Bilateral trade
            Import tariff {trade.TariffRate:P0} · Duties collected {trade.TariffRevenue:F2}
            Exports {trade.Exports:F2} · Imports {trade.Imports:F2} · Balance {trade.Balance:+0.00;-0.00;0.00}
            {partners}
            """;
    }

    private void RefreshPolitics(PoliticsSnapshot? politics)
    {
        politicsDetails.Visible = politics is not null;
        if (politics is null)
            return;

        string groups = string.Join("\n", politics.Groups.Select(GroupApprovalLine));
        politicsDetails.Text = $"Government approval  {politics.NationalApproval:F1}%\n\n{groups}";

        if (politics.Election is { } election)
        {
            string headline = election.Majority is { } majority ? $"{majority.Name} majority" : "Hung parliament";
            overview.Text += $"\nElection · {headline}";
            string seats = string.Join("\n", election.Parties.Select(
                party => $"{party.Name}  {party.Seats} seats · {party.VoteShare:P1}"));
            report.Text += $"\n\nLegislative election · {election.MajoritySeats} seats for a majority\n{seats}";
        }
    }

    private static string GroupApprovalLine(GroupApproval group)
    {
        (string Source, double Points)[] effects =
        [
            ("Jobs", group.JobsEffect),
            ("Prices", group.PricesEffect),
            ("Budget", group.BudgetEffect),
            ("Tax policy", group.TaxEffect),
        ];
        var strongest = effects.MaxBy(effect => Math.Abs(effect.Points));
        string approval = $"{group.Name}  {group.Approval:F1}%";
        return strongest.Points == 0
            ? approval
            : $"{approval}\n{strongest.Source}  {PercentagePoints(strongest.Points / 100)}";
    }

    private static string PercentagePoints(double rate) => $"{rate * 100:+0.00;-0.00;0.00} pp";
}

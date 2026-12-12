using System.Diagnostics;
using Godot;
using Sovereign.Core;

namespace Sovereign.Game;

public partial class Dashboard : Control
{
    [Signal]
    public delegate void TurnFinishedEventHandler(
        bool advanced, double elapsedMilliseconds, double workerMilliseconds, double simulationMilliseconds,
        double publicationMilliseconds);

    private enum TurnPhase { BeforeCheckpoint, Simulation, AfterCheckpoint }

    private const ulong ScenarioSeed = 2025;
    private const string UnavailableDecision = "A queued decision is unavailable. Review your choices and try again.";
    private Campaign campaign = new(ScenarioSeed);
    private WorldSnapshot? displayedWorld;
    private Label heading = null!;
    private Label overview = null!;
    private Label report = null!;
    private Label objectives = null!;
    private Label economyDetails = null!;
    private Label politicsDetails = null!;
    private Label tradeDetails = null!;
    private Label conflictDetails = null!;
    private OptionButton conflictOrder = null!;
    private Control conflictSchedule = null!;
    private OptionButton conflictDate = null!;
    private OptionButton datedConflictOrder = null!;
    private Button bookConflict = null!;
    private Button cancelConflictBooking = null!;
    private Label conflictScheduleInfo = null!;
    private OptionButton eventPicker = null!;
    private OptionButton eventChoice = null!;
    private Label eventBriefing = null!;
    private Control eventSpeaker = null!;
    private TextureRect eventPortrait = null!;
    private Label eventSource = null!;
    private Label eventImpact = null!;
    private Label newspaper = null!;
    private TabContainer screens = null!;
    private MetricPanel metricPanel = null!;
    private ElectionPanel electionPanel = null!;
    private int electionTab;
    private DiplomacyPanel diplomacyPanel = null!;
    private CabinetPanel cabinetPanel = null!;
    private Button openCabinet = null!;
    private int cabinetTab;
    private GuidePanel guidePanel = null!;
    private FirstSessionTutorial tutorial = null!;
    private int diplomacyTab;
    private ProvinceMap provinceMap = null!;
    private Label mapLegend = null!;
    private Label budgetSummary = null!;
    private Button previewSpending = null!;
    private Label spendingPreview = null!;
    private Label budgetGovernance = null!;
    private Label policyGovernance = null!;
    private Label governmentAgenda = null!;
    private Label inboxStatus = null!;
    private Label eventTitle = null!;
    private Button openEvent = null!;
    private ColorRect decisionOverlay = null!;
    private EventResponse? queuedEvent;
    private Label provinceDetails = null!;
    private Label countryDetails = null!;
    private OptionButton provincePicker = null!;
    private OptionButton countryPicker = null!;
    private OptionButton taxPolicy = null!;
    private Button previewTrade = null!;
    private Label tradePreview = null!;
    private Control monetaryPolicy = null!;
    private OptionButton monetaryStance = null!;
    private Label monetaryBriefing = null!;
    private OptionButton tariffPolicy = null!;
    private Control programPanel = null!;
    private OptionButton programPicker = null!;
    private Label programDetails = null!;
    private Control programSchedule = null!;
    private OptionButton scheduleMonth = null!;
    private Button scheduleProgram = null!;
    private Button cancelSchedule = null!;
    private Label scheduleStatus = null!;
    private Label seasonalOutlook = null!;
    private Button endMonth = null!;
    private Button latestReport = null!;
    private Label saveStatus = null!;
    private Label checkpointNotice = null!;
    private ColorRect turnResolution = null!;
    private Label resolutionStatus = null!;
    private CampaignSaveFiles saveFiles = null!;
    private SavePanel savePanel = null!;
    private CampaignSetupPanel campaignSetup = null!;

    public override void _Ready()
    {
        GetWindow().GoBackRequested += NavigateBack;
        heading = GetNode<Label>("%Heading");
        overview = GetNode<Label>("%Overview");
        report = GetNode<Label>("%Report");
        objectives = GetNode<Label>("%ScenarioObjectives");
        economyDetails = GetNode<Label>("%EconomyDetails");
        politicsDetails = GetNode<Label>("%PoliticsDetails");
        tradeDetails = GetNode<Label>("%TradeDetails");
        conflictDetails = GetNode<Label>("%ConflictDetails");
        conflictOrder = GetNode<OptionButton>("%ConflictOrder");
        conflictOrder.AddItem("Hold positions", (int)ConflictOrder.Hold);
        conflictOrder.AddItem("Fund extra supplies", (int)ConflictOrder.Resupply);
        conflictOrder.AddItem("Seek ceasefire", (int)ConflictOrder.SeekCeasefire);
        conflictOrder.Select(0);
        conflictSchedule = GetNode<Control>("%ConflictSchedule");
        conflictDate = GetNode<OptionButton>("%ConflictBookingDate");
        datedConflictOrder = GetNode<OptionButton>("%DatedConflictOrder");
        bookConflict = GetNode<Button>("%BookConflictOrder");
        cancelConflictBooking = GetNode<Button>("%CancelConflictBooking");
        conflictScheduleInfo = GetNode<Label>("%ConflictScheduleInfo");
        datedConflictOrder.AddItem(ConflictOrderName(ConflictOrder.Resupply), (int)ConflictOrder.Resupply);
        datedConflictOrder.AddItem(ConflictOrderName(ConflictOrder.SeekCeasefire), (int)ConflictOrder.SeekCeasefire);
        datedConflictOrder.Select(0);
        conflictDate.ItemSelected += _ => ShowConflictSchedule();
        datedConflictOrder.ItemSelected += _ => ShowConflictSchedule();
        bookConflict.Pressed += BookConflictOrder;
        cancelConflictBooking.Pressed += CancelConflictBooking;
        eventPicker = GetNode<OptionButton>("%EventPicker");
        eventChoice = GetNode<OptionButton>("%EventChoice");
        eventBriefing = GetNode<Label>("%EventBriefing");
        eventSpeaker = GetNode<Control>("%EventSpeaker");
        eventPortrait = GetNode<TextureRect>("%EventPortrait");
        eventSource = GetNode<Label>("%EventSource");
        eventImpact = GetNode<Label>("%EventImpact");
        eventChoice.ItemSelected += _ => RefreshEventImpact();
        newspaper = GetNode<Label>("%Newspaper");
        screens = GetNode<TabContainer>("%Screens");
        metricPanel = GetNode<MetricPanel>("%Why");
        screens.SetTabTitle(screens.GetTabIdxFromControl(metricPanel), "Why?");
        var navigation = GetNode<MenuButton>("%OpenScreens");
        var menu = navigation.GetPopup();
        navigation.AboutToPopup += () => UpdateScreenMenu(menu);
        menu.IdPressed += tab => screens.CurrentTab = (int)tab;
        electionPanel = GetNode<ElectionPanel>("%Vote");
        electionTab = screens.GetTabIdxFromControl(electionPanel);
        diplomacyPanel = GetNode<DiplomacyPanel>("%Foreign");
        diplomacyTab = screens.GetTabIdxFromControl(diplomacyPanel);
        cabinetPanel = GetNode<CabinetPanel>("%Cabinet");
        cabinetTab = screens.GetTabIdxFromControl(cabinetPanel);
        openCabinet = GetNode<Button>("%OpenCabinet");
        openCabinet.Pressed += () => screens.CurrentTab = cabinetTab;
        guidePanel = GetNode<GuidePanel>("%GuidePanel");
        _ = new ReadingSize(guidePanel.GetNode<OptionButton>("%ReadingSizePicker"),
            guidePanel.GetNode<Label>("%ReadingSizeStatus"), screens, guidePanel);
        tutorial = GetNode<FirstSessionTutorial>("%Tutorial");
        GetNode<Button>("%OpenGuide").Pressed += () => guidePanel.Open(campaign);
        GetNode<Button>("%OpenHerald").Pressed += () => guidePanel.Open(campaign, herald: true);
        electionPanel.GovernmentChosen += CompleteGovernment;
        electionPanel.SaveRequested += () =>
        {
            Save();
            electionPanel.ShowSaveStatus(saveStatus.Text);
        };
        provinceMap = GetNode<ProvinceMap>("%ProvinceMap");
        GetNode<Button>("%ZoomMapIn").Pressed += () => provinceMap.ZoomBy(1.25f);
        GetNode<Button>("%ZoomMapOut").Pressed += () => provinceMap.ZoomBy(0.8f);
        GetNode<Button>("%FitMap").Pressed += provinceMap.ResetView;
        mapLegend = GetNode<Label>("%MapLegend");
        budgetSummary = GetNode<Label>("%BudgetSummary");
        previewSpending = GetNode<Button>("%PreviewSpending");
        spendingPreview = GetNode<Label>("%SpendingPreview");
        monetaryPolicy = GetNode<Control>("%MonetaryPolicy");
        monetaryStance = GetNode<OptionButton>("%MonetaryStance");
        monetaryBriefing = GetNode<Label>("%MonetaryBriefing");
        monetaryStance.AddItem("Maintain current rate", (int)MonetaryStance.Maintain);
        monetaryStance.AddItem("Ease credit", (int)MonetaryStance.Ease);
        monetaryStance.AddItem("Return to neutral", (int)MonetaryStance.Neutral);
        monetaryStance.AddItem("Tighten credit", (int)MonetaryStance.Tighten);
        monetaryStance.Select(0);
        monetaryStance.ItemSelected += _ =>
        {
            spendingPreview.Hide();
            RefreshMonetaryPolicy();
        };
        budgetGovernance = GetNode<Label>("%BudgetGovernance");
        policyGovernance = GetNode<Label>("%PolicyGovernance");
        previewSpending.Pressed += ShowSpendingPreview;
        governmentAgenda = GetNode<Label>("%GovernmentAgenda");
        screens.TabChanged += _ =>
        {
            spendingPreview.Hide();
            RefreshAgenda();
        };
        inboxStatus = GetNode<Label>("%InboxStatus");
        eventTitle = GetNode<Label>("%EventTitle");
        openEvent = GetNode<Button>("%OpenEvent");
        decisionOverlay = GetNode<ColorRect>("%DecisionOverlay");

        var mapMode = GetNode<OptionButton>("%MapMode");
        mapMode.AddItem("Political map", (int)ProvinceMapMode.Political);
        mapMode.AddItem("Population map", (int)ProvinceMapMode.Population);
        mapMode.AddItem("Terrain map", (int)ProvinceMapMode.Terrain);
        mapMode.AddItem("Resource map", (int)ProvinceMapMode.Resources);
        mapMode.Select(0);
        mapMode.ItemSelected += _ =>
        {
            provinceMap.SetMode((ProvinceMapMode)mapMode.GetSelectedId());
            mapLegend.Text = provinceMap.DescribeMode();
            ShowProvince();
        };
        provinceMap.ProvinceSelected += SelectProvince;
        GetNode<Button>("%BudgetPolicies").Pressed += () => screens.CurrentTab = 3;
        GetNode<Button>("%BudgetMetrics").Pressed += () => OpenMetrics(MetricId.BudgetBalance);
        GetNode<Button>("%NationMetrics").Pressed += () => OpenMetrics(MetricId.MonthlyOutput);
        openEvent.Pressed += OpenEvent;
        GetNode<Button>("%CancelEvent").Pressed += CloseEvent;
        GetNode<Button>("%QueueEvent").Pressed += QueueEvent;

        provinceDetails = GetNode<Label>("%ProvinceDetails");
        countryDetails = GetNode<Label>("%CountryDetails");
        provincePicker = GetNode<OptionButton>("%ProvincePicker");
        countryPicker = GetNode<OptionButton>("%CountryPicker");
        provincePicker.ItemSelected += _ => ShowProvince();
        countryPicker.ItemSelected += _ => ShowCountry();
        tariffPolicy = GetNode<OptionButton>("%TariffPolicy");
        taxPolicy = GetNode<OptionButton>("%TaxPolicy");
        previewTrade = GetNode<Button>("%PreviewTrade");
        tradePreview = GetNode<Label>("%TradePreview");
        previewTrade.Pressed += ShowTradePreview;
        tariffPolicy.ItemSelected += _ => tradePreview.Hide();
        taxPolicy.ItemSelected += _ => tradePreview.Hide();
        programPanel = GetNode<Control>("%ProgramPanel");
        programPicker = GetNode<OptionButton>("%ProgramPicker");
        programDetails = GetNode<Label>("%ProgramDetails");
        programSchedule = GetNode<Control>("%ProgramSchedule");
        scheduleMonth = GetNode<OptionButton>("%ScheduleMonth");
        scheduleProgram = GetNode<Button>("%ScheduleProgram");
        cancelSchedule = GetNode<Button>("%CancelScheduledProgram");
        scheduleStatus = GetNode<Label>("%ScheduleStatus");
        scheduleMonth.ItemSelected += _ => RefreshScheduleButtons();
        scheduleProgram.Pressed += ScheduleSelectedProgram;
        cancelSchedule.Pressed += CancelSelectedSchedule;
        seasonalOutlook = GetNode<Label>("%SeasonalOutlook");
        programPicker.ItemSelected += _ =>
        {
            ShowProgram();
            RefreshGovernancePreview();
            RefreshScheduleButtons();
        };
        conflictOrder.ItemSelected += _ =>
        {
            ShowConflictSchedule();
            RefreshGovernancePreview();
        };
        diplomacyPanel.PendingOrderChanged += RefreshGovernancePreview;
        cabinetPanel.PendingOrdersChanged += RefreshGovernancePreview;
        endMonth = GetNode<Button>("%EndMonth");
        latestReport = GetNode<Button>("%LatestReport");
        var nation = GetNode<ScrollContainer>("%Nation");
        latestReport.Pressed += () =>
        {
            screens.CurrentTab = screens.GetTabIdxFromControl(nation);
            nation.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, 0);
        };
        saveStatus = GetNode<Label>("%SaveStatus");
        checkpointNotice = GetNode<Label>("%CheckpointNotice");
        turnResolution = GetNode<ColorRect>("%TurnResolution");
        resolutionStatus = GetNode<Label>("%ResolutionStatus");
        saveFiles = new CampaignSaveFiles(ProjectSettings.GlobalizePath("user://"));
        savePanel = GetNode<SavePanel>("%SavePanel");
        campaignSetup = GetNode<CampaignSetupPanel>("%CampaignSetup");
        campaignSetup.StartRequested += StartNewCampaign;
        savePanel.NewCampaignRequested += OpenCampaignSetup;
        GetNode<Button>("%NewCampaign").Pressed += OpenCampaignSetup;
        GetNode<Button>("%OpenSaves").Pressed += () => savePanel.Open(saveFiles);
        savePanel.SaveRequested += location =>
        {
            if (location.CanWrite)
                savePanel.ReportStatus(WriteManual(location.Slot), refresh: true);
        };
        savePanel.LoadRequested += location =>
        {
            if (!LoadFrom(location.Slot, location.PreviousOnly))
                savePanel.ReportStatus(saveStatus.Text, refresh: true);
        };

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
        GetNode<Button>("%OpenTutorial").Pressed += () => tutorial.Open(campaign, SelectedDecision());
        tutorial.TaxChosen += tax => taxPolicy.Select(taxPolicy.GetItemIndex((int)tax));
        tutorial.ProgramChosen += id =>
        {
            programPicker.Select(programPicker.GetItemIndex(id));
            ResolveMonth();
        };
        tutorial.CouncilResponseChosen += response =>
        {
            queuedEvent = response;
            ResolveMonth();
        };
        tutorial.AdvanceRequested += ResolveMonth;
        PopulatePrograms();
        Refresh(campaign.World);
        if (saveFiles.HasFiles)
        {
            savePanel.Open(saveFiles, atLaunch: true);
        }
        else
        {
            if (!TryCheckpoint(CheckpointPhase.BeforeTurn, SelectedDecision()))
                ShowCheckpointNotice("The opening autosave could not be written.");
            if (FirstSessionTutorial.ShouldOffer())
                tutorial.Open(campaign, SelectedDecision(), welcome: true);
        }

        if (OS.IsDebugBuild())
        {
            GD.Print("SOVEREIGN dashboard ready.");
            if (OS.HasFeature("android"))
            {
                RenderingServer.Singleton.Connect(
                    RenderingServer.SignalName.FramePostDraw,
                    Callable.From(() => GD.Print("SOVEREIGN dashboard frame drawn.")),
                    (uint)ConnectFlags.OneShot);
            }
        }
    }

    private async void ResolveMonth()
    {
        var calendar = campaign.World.Calendar;
        if (calendar.IsComplete || turnResolution.Visible)
            return;

        long started = Stopwatch.GetTimestamp();
        var pending = SelectedDecision();
        var activeCampaign = campaign;
        resolutionStatus.Text = $"Resolving {calendar.Month:MMMM yyyy}…";
        turnResolution.Show();
        var viewport = GetViewport();
        bool inputWasDisabled = viewport.GuiDisableInput;
        viewport.GuiDisableInput = true;

        (bool advanced, double workerMs, double simulationMs, double publicationMs) = (false, 0, 0, 0);
        try
        {
            (advanced, workerMs, simulationMs, publicationMs) = await CommitMonth(activeCampaign, pending);
        }
        finally
        {
            if (IsInstanceValid(viewport))
                viewport.GuiDisableInput = inputWasDisabled;
            if (IsInstanceValid(turnResolution))
                turnResolution.Hide();
        }

        if (!IsInstanceValid(this) || !IsInsideTree())
            return;
        double elapsed = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
        if (advanced && OS.IsDebugBuild())
        {
            GD.Print(FormattableString.Invariant($"SOVEREIGN turn resolved in {elapsed:F2} ms."));
            GD.Print(FormattableString.Invariant(
                $"SOVEREIGN turn worker {workerMs:F2} ms, including {simulationMs:F2} ms simulation. Dashboard update {publicationMs:F2} ms."));
        }
        EmitSignal(SignalName.TurnFinished, advanced, elapsed, workerMs, simulationMs, publicationMs);
    }

    private async Task<(bool Advanced, double WorkerMs, double SimulationMs, double PublicationMs)> CommitMonth(
        Campaign activeCampaign, CampaignDecision pending)
    {
        bool campaignWasOpen = activeCampaign.CanCampaign;
        var automatic = saveFiles.Automatic;
        DateOnly resolvingMonth = activeCampaign.World.Calendar.Month;
        int phase = (int)TurnPhase.BeforeCheckpoint;
        var nextDecision = new CampaignDecision(TaxPolicy.Baseline, pending.Tariff);
        Exception? beforeError;
        Exception? afterError;
        WorldSnapshot next;
        double workerMs;
        double simulationMs;
        try
        {
            var worker = Task.Run(() =>
            {
                long workerStarted = Stopwatch.GetTimestamp();
                var before = WriteCheckpoint(automatic, activeCampaign, CheckpointPhase.BeforeTurn, pending);
                Volatile.Write(ref phase, (int)TurnPhase.Simulation);
                long simulationStarted = Stopwatch.GetTimestamp();
                var settled = activeCampaign.AdvanceMonth(pending);
                double simulationTime = Stopwatch.GetElapsedTime(simulationStarted).TotalMilliseconds;
                Volatile.Write(ref phase, (int)TurnPhase.AfterCheckpoint);
                var after = WriteCheckpoint(automatic, activeCampaign, CheckpointPhase.AfterTurn, nextDecision);
                return (before, settled, after, Stopwatch.GetElapsedTime(workerStarted).TotalMilliseconds, simulationTime);
            });

            var tree = GetTree();
            // Start the worker immediately and publish on the next scene frame or later.
            await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            TurnPhase? displayedPhase = null;
            while (!worker.IsCompleted)
            {
                var currentPhase = (TurnPhase)Volatile.Read(ref phase);
                if (displayedPhase != currentPhase && IsInstanceValid(this) && IsInsideTree())
                {
                    resolutionStatus.Text = currentPhase switch
                    {
                        TurnPhase.BeforeCheckpoint => $"Saving before {resolvingMonth:MMMM}…",
                        TurnPhase.AfterCheckpoint => $"Saving {resolvingMonth:MMMM} results…",
                        _ => $"Resolving {resolvingMonth:MMMM yyyy}…",
                    };
                    displayedPhase = currentPhase;
                }
                await ToSignal(tree, SceneTree.SignalName.ProcessFrame);
            }
            (beforeError, next, afterError, workerMs, simulationMs) = worker.GetAwaiter().GetResult();
        }
        catch (ArgumentException error) when (error is GovernanceBudgetException or ScheduledDiplomacyException)
        {
            if (IsInstanceValid(this) && IsInsideTree())
                ShowCheckpointNotice(error.Message);
            return default;
        }
        catch (ArgumentException)
        {
            if (IsInstanceValid(this) && IsInsideTree())
                ShowCheckpointNotice(UnavailableDecision);
            return default;
        }
        if (!IsInstanceValid(this) || !IsInsideTree())
            return default;

        long publicationStarted = Stopwatch.GetTimestamp();
        queuedEvent = null;
        programPicker.Select(0);
        taxPolicy.Select(1);
        conflictOrder.Select(0);
        Refresh(next, nextDecision);
        if (campaign.HasElectionCampaign && (next.Calendar.IsComplete || campaign.CanCampaign && !campaignWasOpen))
            screens.CurrentTab = electionTab;
        saveStatus.Text = "";
        LogCheckpointError(beforeError);
        LogCheckpointError(afterError);
        ShowCheckpointNotice((beforeError is null, afterError is null) switch
        {
            (false, false) => "Neither turn checkpoint could be written. Use Saves to retry manually.",
            (false, true) => "The before-turn checkpoint could not be written. The result was autosaved.",
            (true, false) => "The result could not be autosaved. The before-turn checkpoint is available.",
            _ => "",
        });
        tutorial.RefreshIfOpen(campaign, nextDecision);
        return (true, workerMs, simulationMs, Stopwatch.GetElapsedTime(publicationStarted).TotalMilliseconds);
    }

    private void CompleteGovernment(int partner)
    {
        Refresh(campaign.CompleteGovernment(partner));
        ShowCheckpointNotice(TryCheckpoint(CheckpointPhase.Handover, SelectedDecision())
            ? "" : "The handover autosave could not be written. Use Saves to retry manually.");
    }

    private void Save() => saveStatus.Text = WriteManual(saveFiles.Quicksave);

    private string WriteManual(SaveSlot slot)
    {
        try
        {
            int bytesWritten = slot.Write(campaign, SelectedDecision());
            if (OS.IsDebugBuild())
                GD.Print($"SOVEREIGN manual save wrote {bytesWritten} bytes.");
            return "Campaign saved.";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            GD.PushWarning(error.Message);
            return "Could not write the save file.";
        }
        catch (ArgumentException error) when (error is GovernanceBudgetException or ScheduledDiplomacyException)
        {
            return error.Message;
        }
        catch (ArgumentException)
        {
            return UnavailableDecision;
        }
    }

    private void Load() => LoadFrom(saveFiles.Quicksave);

    private bool LoadFrom(SaveSlot slot, bool previousOnly = false)
    {
        try
        {
            var (save, phase, recoveredBackup, _) = slot.Read(previousOnly);
            campaign = save.Campaign;
            PopulatePrograms(save.PendingDecision.PolicyId);
            taxPolicy.Select(taxPolicy.GetItemIndex((int)save.PendingDecision.Tax));
            tariffPolicy.Select(tariffPolicy.GetItemIndex((int)save.PendingDecision.Tariff));
            conflictOrder.Select(conflictOrder.GetItemIndex((int)save.PendingDecision.Conflict));
            queuedEvent = save.PendingDecision.Event;
            decisionOverlay.Hide();
            guidePanel.Hide();
            tutorial.Hide();
            savePanel.Hide();
            Refresh(campaign.World, save.PendingDecision);
            if (campaign.CanCampaign || campaign.HasElectionCampaign && campaign.World.Calendar.IsComplete)
                screens.CurrentTab = electionTab;
            saveStatus.Text = recoveredBackup ? "Loaded the previous save." : "Campaign loaded.";
            ShowCheckpointNotice(phase is not null
                ? recoveredBackup ? "Recovered the previous automatic checkpoint." : "Automatic checkpoint loaded."
                : "");
            return true;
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
        return false;
    }

    private bool TryCheckpoint(CheckpointPhase phase, CampaignDecision decision)
    {
        var error = WriteCheckpoint(saveFiles.Automatic, campaign, phase, decision);
        LogCheckpointError(error);
        return error is null;
    }

    private static Exception? WriteCheckpoint(SaveSlot slot, Campaign activeCampaign, CheckpointPhase phase, CampaignDecision decision)
    {
        try
        {
            slot.Write(activeCampaign, decision, phase);
            return null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return error;
        }
    }

    private static void LogCheckpointError(Exception? error)
    {
        if (error is not null)
            GD.PushWarning(error.Message);
    }

    private void ShowCheckpointNotice(string message)
    {
        checkpointNotice.Text = message;
        checkpointNotice.Visible = message.Length > 0;
    }

    private void OpenCampaignSetup() => campaignSetup.Open(campaign.Options);

    private void Restart() => StartNewCampaign(campaign.Options);

    private void StartNewCampaign(CampaignOptions options)
    {
        campaign = new Campaign(ScenarioSeed, options);
        PopulatePrograms();
        queuedEvent = null;
        decisionOverlay.Hide();
        guidePanel.Hide();
        tutorial.Hide();
        savePanel.Hide();
        campaignSetup.Hide();
        ShowCheckpointNotice("");
        saveStatus.Text = "";
        tariffPolicy.Select(0);
        conflictOrder.Select(0);
        taxPolicy.Select(1);
        screens.CurrentTab = 0;
        Refresh(campaign.World);
    }

    private void Refresh(WorldSnapshot snapshot, CampaignDecision pending = default)
    {
        var calendar = snapshot.Calendar;
        var player = snapshot.PlayerCountry;
        var systems = player.Systems!;
        heading.Text = player.Name;
        string turn = calendar.IsComplete
            ? campaign.HasElectionCampaign && snapshot.Government is null ? "Vote settled · Handover pending" : "Campaign complete"
            : $"{calendar.Month:MMMM yyyy} · Month {calendar.MonthsResolved + 1} of {calendar.DurationMonths}";
        string difficulty = campaign.Options.Difficulty == CampaignDifficulty.Normal ? "" : $" · {campaign.Options.Difficulty}";
        overview.Text = $"""
            {snapshot.Scenario} · {turn}{difficulty}
            Monthly output  {systems.MonthlyOutput:F2} · Public debt  {systems.PublicDebt:F2}
            """;
        endMonth.TooltipText = calendar.IsComplete ? "" :
            $"Resolve {calendar.Month:MMMM d}–{calendar.LastDayOfMonth.Day}.";
        latestReport.Visible = systems.LastReport is not null;
        latestReport.Text = systems.LastReport is { } latest ? $"{latest.Month:MMMM} report" : "";
        var targets = campaign.Objectives;
        objectives.Visible = !targets.IsEmpty;
        if (objectives.Visible)
            objectives.Text = $"{snapshot.Scenario} objectives\n{ElectionPanel.DescribeObjectives(targets, campaign.Outcome is not null)}";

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

        if (systems.LastReport is { } eventReport &&
            (eventReport.EventSpending != 0 || eventReport.EventDemandEffect != 0))
        {
            report.Text += $"\nEvents · Spending {eventReport.EventSpending:F2} · Demand {PercentagePoints(eventReport.EventDemandEffect)}";
        }
        if (systems.LastReport?.Financing is { WriteDown: > 0 } restructuring)
            report.Text += $"\nDebt restructuring · {restructuring.WriteDown:F2} written down · Approval penalty {restructuring.ApprovalLoss:F1} pp";
        if (systems.LastReport?.Monetary is { } monetary)
            report.Text += $"\nCentral bank · Opening rate {monetary.OpeningRate:0.0%} · Announced {monetary.AnnouncedRate:0.0%}" +
                $" · Demand {PercentagePoints(monetary.DemandEffect)}";
        if (systems.LastReport?.Banking is { CreditRestricted: > 0 } credit)
            report.Text += $"\nBank lending restrictions · {credit.CreditRestricted:F2} of credit withheld · Demand {PercentagePoints(credit.DemandEffect)}";
        if (systems.LastReport is { PolicyId: > 0 } settledProgram)
        {
            var program = campaign.Policies.Single(item => item.Id == settledProgram.PolicyId);
            report.Text += $"\nProgram · {program.Title} · Spending {settledProgram.PolicySpending:F2}";
        }
        if (systems.LastReport is { } cabinetReport)
        {
            foreach (var task in campaign.PreviewMinisterialTasks(cabinetReport.Ministers))
                report.Text += $"\n{task.Task.Title} · {CabinetPanel.DescribeEffect(campaign, task)}";
        }
        if (systems.LastReport is not null && snapshot.Governance is { } governance)
        {
            report.Text += $"\nPolitical capital · {governance.LastCapitalSpent} spent · {governance.LastCapitalRecovered} recovered" +
                $"\nAdministrative capacity · {governance.LastCapacityUsed} used";
        }

        var economy = systems.Economy;
        economyDetails.Visible = economy is not null;
        if (economy is not null)
        {
            var season = systems.LastReport is { } settled ? campaign.GetSeasonalAdjustments(settled.Month) : [];
            string sectorOutput = string.Join("\n", economy.Sectors.Select(
                sector =>
                {
                    var adjustment = season.FirstOrDefault(effect => effect.SectorId == sector.Id);
                    string effect = adjustment is null ? "" : $" · seasonal {DescribeSeasonalAdjustment(adjustment)}";
                    string wages = sector.NominalWageIndex is { } index ? $" · Wage index {index:F2}" : "";
                    string investment = sector.NextCapacityBonus > 0 ? $" · Restored capacity next month {sector.NextCapacityBonus:+0.0%}" : "";
                    string skills = sector.Skills is { } pool
                        ? $"\nQualified workers {pool.QualifiedThousands:F1} thousand" +
                            (pool.ConstrainsOutput ? $" · Skills limit output to {pool.OutputLimit:F2}" : "") : "";
                    string reserves = sector.Reserve is { } reserve
                        ? $"\nExtractable reserve {reserve.Remaining:F2} units" +
                            (reserve.ConstrainsOutput ? " · Reserve limits extraction" : "") : "";
                    return $"{sector.Name}  {sector.Output:F2} / {sector.Capacity:F2}{effect}{wages}{investment}{skills}{reserves}{DescribeInventory(sector.Inventory)}";
                }));
            economyDetails.Text = $"""
                Employment  {economy.EmploymentThousands:F1} thousand
                Unemployment  {economy.UnemploymentRate:P1}{(economy.Labor is { } labor
                    ? $"\nLabor force {labor.LaborForceThousands:F1} thousand · Participation {labor.ParticipationRate:0.0%}" : "")}
                Consumer price index  {economy.ConsumerPriceIndex:F2}
                Monthly inflation  {economy.MonthlyInflation:P2}{(economy.CorePrices is { } core ? $"\nCore inflation  {core.MonthlyInflation:0.00%}" : "")}
                Unmet domestic demand  {(systems.Trade?.UnmetDomesticDemand ?? economy.TotalDemand - economy.Output):F2}

                Sector output / capacity
                {sectorOutput}
                """;
            if (economy.Power is { } power)
                economyDetails.Text += "\n\n" + DescribePower(power, economy, systems.Trade);
            if (economy.Emissions is { } emissions)
                economyDetails.Text += "\n\n" + DescribeEmissions(emissions);
            if (economy.Air is { } air)
                economyDetails.Text += "\n\n" + DescribeAirPollution(air);
            if (economy.Land is { } land)
                economyDetails.Text += "\n\n" + DescribeLand(land);
            if (economy.Water is { } water)
            {
                economyDetails.Text += "\n\n" + DescribeWater(water);
                if (systems.Trade is { } settledTrade)
                    economyDetails.Text += "\n\n" + DescribeFood(FoodSupply.Account(economy, settledTrade));
            }
            if (economy.Wages is { } pay)
                economyDetails.Text += $"\n\nNominal wage index {pay.NominalIndex:F2} · Real wage index {pay.RealIndex:F2}" +
                    $"\nPurchasing power this month {pay.RealGrowth:+0.00%;-0.00%;0.00%}";
            var wageIncome = campaign.DescribeHouseholdWages();
            if (!wageIncome.IsEmpty)
                economyDetails.Text += "\n\nReal wage income by household group · Opening = 100\n" + string.Join("\n",
                    wageIncome.Select(group => $"{group.Group}  " + (group.RealIncomeIndex is { } income
                        ? $"{income:F2}" : "No wage income in this model")));
        }
        var upcomingSeason = calendar.IsComplete ? [] : campaign.GetSeasonalAdjustments(calendar.Month);
        var drought = campaign.ForecastDrought();
        provinceMap.SetWaterWarning(drought.FirstOrDefault(month => month.DryShortfall > 0)?.Month);
        var windLull = campaign.ForecastWindLull();
        seasonalOutlook.Visible = economy is not null && (upcomingSeason.Length > 0 || !drought.IsEmpty || windLull is not null);
        if (seasonalOutlook.Visible && economy is not null)
        {
            string seasonal = upcomingSeason.Length == 0 ? "" : $"Seasonal outlook for {calendar.Month:MMMM}\n" +
                string.Join("\n", upcomingSeason.Select(adjustment =>
                    $"{economy.Sectors.Single(sector => sector.Id == adjustment.SectorId).Name} · {DescribeSeasonalAdjustment(adjustment)}"));
            string waterOutlook = drought.IsEmpty ? "" : "Drought outlook at current farm demand\n" +
                string.Join("\n", drought.Select(month =>
                    $"{month.Month:MMMM}{DescribeRainfall(month.RechargeMultiplier)} · Reservoir {month.DryClosingStock:F2}–{month.WetClosingStock:F2}" +
                    (month.DryShortfall > 0 ? $" · Unmet water {month.WetShortfall:F2}–{month.DryShortfall:F2}" : "") +
                    (month.HydroCapacity is { } hydro ? $" · Hydro capacity {hydro.Dry:F2}–{hydro.Wet:F2}" : "")));
            string windOutlook = windLull is { } wind
                ? $"Wind lull expected in {wind.Month:MMMM} · {wind.WindShare:P0} of usual wind capacity"
                : "";
            seasonalOutlook.Text = string.Join("\n\n", new[] { seasonal, waterOutlook, windOutlook }.Where(text => text.Length > 0));
        }

        RefreshPolitics(systems.Politics);
        RefreshTrade(systems.Trade, systems.Economy);
        RefreshWorldPickers(snapshot);
        RefreshConflict(snapshot);
        RefreshEvents(snapshot);
        RefreshBudget(systems);
        monetaryStance.Select(monetaryStance.GetItemIndex((int)pending.Monetary));
        RefreshMonetaryPolicy();
        previewSpending.Disabled = calendar.IsComplete;
        spendingPreview.Hide();
        metricPanel.SetHistory(campaign.MetricHistory);
        electionPanel.SetCampaign(campaign, pending.Outreach);
        screens.SetTabHidden(electionTab, !campaign.HasElectionCampaign || (!campaign.CanCampaign && !calendar.IsComplete));
        diplomacyPanel.SetCampaign(campaign, pending.Diplomacy);
        cabinetPanel.SetCampaign(campaign, pending.Ministers);
        openCabinet.Visible = !campaign.Ministers.IsEmpty && !calendar.IsComplete;
        screens.SetTabHidden(cabinetTab, !openCabinet.Visible);
        scheduleStatus.Text = "";
        RefreshProgramSchedule();
        RefreshGovernancePreview();
        screens.SetTabHidden(diplomacyTab, snapshot.Diplomacy is null);
        tariffPolicy.Visible = campaign.SupportsTrade;
        previewTrade.Visible = campaign.SupportsTrade;
        previewTrade.Disabled = calendar.IsComplete;
        GetNode<Label>("%TariffHeading").Visible = campaign.SupportsTrade;
        GetNode<Label>("%TariffHelp").Visible = campaign.SupportsTrade;
        tariffPolicy.Disabled = calendar.IsComplete;
        taxPolicy.Disabled = calendar.IsComplete;
        programPicker.Disabled = calendar.IsComplete;
        endMonth.Disabled = calendar.IsComplete;
        endMonth.Visible = !calendar.IsComplete || !campaign.HasElectionCampaign;
    }

    private void RefreshBudget(CountrySystems systems)
    {
        if (systems.LastReport is not { } month)
        {
            budgetSummary.Text = $"Opening public debt  {systems.PublicDebt:F2}\nMonthly accounts open after the first turn.";
            return;
        }

        double operating = month.Spending - month.EventSpending - month.ConflictSpending -
            month.PolicySpending - month.DiplomaticSpending - month.MinisterialSpending - month.DebtService;
        string ministerial = month.Ministers == default ? "" : $"\nMinisterial actions  {month.MinisterialSpending:F2}";
        string debtService = month.DebtService == 0 ? "" : $"\nDebt service  {month.DebtService:F2}";
        string primaryBalance = month.DebtService == 0 ? "" :
            $"\nPrimary balance (before interest)  {month.PrimaryBalance:+0.00;-0.00;0.00}";
        budgetSummary.Text = $"""
            {month.Month:MMMM yyyy}
            Income tax  {month.Revenue - month.TariffRevenue:F2}{DescribeTaxCollection(month.IncomeTaxCollection)}
            Import duties  {month.TariffRevenue:F2}
            Total revenue  {month.Revenue:F2}

            Operating spending  {operating:F2}{debtService}{DescribeDebtPricing(month.DebtPricing)}
            Policy spending  {month.PolicySpending:F2}
            Diplomatic spending  {month.DiplomaticSpending:F2}
            Event spending  {month.EventSpending:F2}
            Extra supply spending  {month.ConflictSpending:F2}{ministerial}
            Total spending  {month.Spending:F2}

            Budget balance  {month.BudgetBalance:+0.00;-0.00;0.00}{primaryBalance}
            Public debt  {systems.PublicDebt:F2}{DescribeFinancing(month.Financing, forecast: false)}
            """;
    }

    private void RefreshMonetaryPolicy()
    {
        monetaryPolicy.Visible = campaign.SupportsMonetaryPolicy;
        bool complete = campaign.World.Calendar.IsComplete;
        monetaryStance.Disabled = complete;
        if (!monetaryPolicy.Visible)
            return;
        if (complete)
        {
            monetaryBriefing.Text = "Rate decisions resume with a new campaign.";
            return;
        }

        var quote = campaign.PreviewMonetaryPolicy((MonetaryStance)monetaryStance.GetSelectedId())!;
        monetaryBriefing.Text = $"Current annual rate {quote.OpeningRate:0.0%} · This month’s demand {PercentagePoints(quote.DemandEffect)}\n" +
            $"If announced, the {quote.AnnouncedRate:0.0%} rate affects demand next month by {PercentagePoints(quote.NextMonthDemandEffect)}.";
        if (campaign.ForecastBanking() is { } banking)
        {
            string limit = banking.Capital?.ConstrainsLending == true ? "Capital requirement" : "Deposit funding limit";
            monetaryBriefing.Text += $"\nExpected bank deposits {banking.Deposits:F2} · Loans {banking.Loans:F2}" +
                $" · Loans to deposits {banking.LoanToDepositRatio:0.0%}" +
                (banking.CreditRestricted > 0
                    ? $"\n{limit} withholds {banking.CreditRestricted:F2} of credit · Demand {PercentagePoints(banking.DemandEffect)}"
                    : "");
            if (banking.Capital is { } capital)
                monetaryBriefing.Text += $"\nExpected bank equity {capital.Equity:F2} · Loan write-offs {capital.LoanLosses:F2}";
        }
    }

    private void RefreshGovernancePreview()
    {
        spendingPreview.Hide();
        tradePreview.Hide();
        RefreshAgenda();
        var decision = SelectedDecision();
        var governance = campaign.PreviewGovernance(decision);
        policyGovernance.Visible = budgetGovernance.Visible = governance is not null;
        if (governance is null)
            return;

        var total = governance.Total;
        string summary = $"Political capital · {governance.PoliticalCapital} of {governance.PoliticalCapitalCap} available · {total.PoliticalCapital} committed\n" +
            $"Administrative capacity · {total.AdministrativeCapacity} of {governance.AdministrativeCapacity} committed this month";
        if (governance.BlockedReason is { } reason)
            summary += $"\n{reason}";
        if (decision.Diplomacy is null && campaign.DiplomaticOrderDue is { } booked &&
            campaign.PreviewDiplomacy(booked).BlockedReason is { } blocked)
            summary += $"\nScheduled diplomatic order blocked. {blocked}";
        policyGovernance.Text = budgetGovernance.Text = summary;
        cabinetPanel.ShowBudget(summary);
    }

    private void RefreshAgenda()
    {
        var world = campaign.World;
        var entries = new List<(DateOnly Date, string Row)>();
        if (!world.ProgramSchedule.IsDefaultOrEmpty)
            foreach (var booking in world.ProgramSchedule)
            {
                var program = campaign.Policies.Single(item => item.Id == booking.PolicyId);
                entries.Add((booking.Month, $"{booking.Month:MMMM yyyy} · Program · {program.Title}"));
            }
        if (!world.DiplomaticSchedule.IsDefaultOrEmpty)
            foreach (var booking in world.DiplomaticSchedule)
                entries.Add((booking.Month, $"{booking.Month:MMMM yyyy} · Diplomacy · {diplomacyPanel.DescribeOrder(booking.Order)}"));
        if (!world.ConflictSchedule.IsDefaultOrEmpty)
            foreach (var booking in world.ConflictSchedule)
                entries.Add((booking.Date, $"{booking.Date:MMMM d, yyyy} · West Ridge · {ConflictOrderName(booking.Order)}"));

        governmentAgenda.Visible = entries.Count > 0;
        governmentAgenda.Text = entries.Count == 0 ? "" :
            "Government agenda\n" + string.Join("\n", entries.OrderBy(entry => entry.Date).Select(entry => entry.Row));
    }

    private void ShowSpendingPreview()
    {
        if (campaign.World.Calendar.IsComplete)
            return;

        try
        {
            var forecast = campaign.ForecastBudget(SelectedDecision());
            var spending = forecast.Spending;
            string ministerial = cabinetPanel.PendingOrders == default ? "" : $"\nMinisterial actions  {spending.Ministerial:F2}";
            string debtService = spending.DebtService == 0 ? "" : $"\nDebt service  {spending.DebtService:F2}";
            string primaryBalance = spending.DebtService == 0 ? "" :
                $"\nExpected primary balance (before interest)  {forecast.PrimaryBalance:+0.00;-0.00;0.00}";
            spendingPreview.Text = $"""
                {campaign.World.Calendar.Month:MMMM} budget forecast
                Income tax  {forecast.IncomeTax:F2}{DescribeTaxCollection(forecast.IncomeTaxCollection)}
                Import duties  {forecast.ImportDuties:F2}
                Expected revenue  {forecast.Revenue:F2}

                Operations  {spending.Operating:F2}{debtService}{DescribeDebtPricing(spending.DebtPricing)}
                Program  {spending.Program:F2}
                Diplomacy  {spending.Diplomacy:F2}
                Events  {spending.Events:F2}
                Extra supplies  {spending.Supplies:F2}{ministerial}
                Total spending  {spending.Total:F2}

                Expected balance  {forecast.Balance:+0.00;-0.00;0.00}{primaryBalance}
                Expected public debt  {forecast.PublicDebt:F2}{DescribeFinancing(forecast.Financing, forecast: true)}
                Revenue and debt estimates exclude next turn’s demand shock.
                """;
        }
        catch (ArgumentException error) when (error is GovernanceBudgetException or ScheduledDiplomacyException)
        {
            spendingPreview.Text = error.Message;
        }
        catch (ArgumentException)
        {
            spendingPreview.Text = UnavailableDecision;
        }
        spendingPreview.Show();
    }

    private void ShowTradePreview()
    {
        if (!campaign.SupportsTrade || campaign.World.Calendar.IsComplete)
            return;

        try
        {
            var forecast = campaign.ForecastTrade(SelectedDecision());
            var trade = forecast.Trade;
            var routes = trade.Flows.ToLookup(flow => flow.SectorId, StringComparer.Ordinal);
            var supply = forecast.Economy.Sectors.Select(sector => SectorSupplyLine(sector, routes[sector.Id]));
            tradePreview.Text = $"{campaign.World.Calendar.Month:MMMM} trade forecast before the demand shock\n" +
                $"Exports {trade.Exports:F2} · Imports {trade.Imports:F2} · Duties {trade.TariffRevenue:F2}\n" +
                $"Unmet domestic demand {trade.UnmetDomesticDemand:F2} units\n\n" + string.Join("\n", supply);
            if (forecast.Economy.Power is { } power)
                tradePreview.Text += "\n\n" + DescribePower(power, forecast.Economy, trade);
            if (forecast.Economy.Emissions is { } emissions)
                tradePreview.Text += "\n\n" + DescribeEmissions(emissions);
            if (forecast.Economy.Air is { } air)
                tradePreview.Text += "\n\n" + DescribeAirPollution(air);
            if (forecast.Economy.Land is { } land)
                tradePreview.Text += "\n\n" + DescribeLand(land);
            if (forecast.Economy.Water is { } water)
                tradePreview.Text += "\n\n" + DescribeWater(water) + "\n\n" + DescribeFood(FoodSupply.Account(forecast.Economy, trade));
        }
        catch (ArgumentException error) when (error is GovernanceBudgetException or ScheduledDiplomacyException)
        {
            tradePreview.Text = error.Message;
        }
        catch (ArgumentException)
        {
            tradePreview.Text = UnavailableDecision;
        }
        tradePreview.Show();
    }

    private static string DescribeTaxCollection(IncomeTaxCollection? collection) => collection is null ? "" :
        $"\nIncome tax assessed  {collection.Assessed:F2} · Collected {collection.Compliance:0.0%} · Uncollected {collection.Uncollected:F2}" +
        "\nCompliance falls with low opening approval and when you select Tax increase.";

    private static string DescribeFinancing(DebtFinancing? financing, bool forecast)
    {
        if (financing is null)
            return "";

        string limit = $"\nBorrowing limit  {financing.BorrowingLimit:F2}";
        if (financing.WriteDown == 0)
            return limit + $" · Headroom {financing.BorrowingLimit - financing.DebtBeforeRestructuring:F2}";

        string action = forecast ? "Expected restructuring" : "Debt restructuring";
        return limit + $"\n{action} · Debt before restructuring {financing.DebtBeforeRestructuring:F2}" +
            $" · Write-down {financing.WriteDown:F2} · Approval penalty {financing.ApprovalLoss:F1} pp";
    }

    private static string DescribeDebtPricing(DebtInterestQuote? pricing) => pricing is null ? "" :
        $"\nAnnual interest rate  {pricing.AnnualRate:0.00%} ({pricing.AnnualBaseRate:0.00%} base + {pricing.AnnualRiskPremium * 100:F2} pp premium)" +
        $"\nOpening debt  {pricing.OpeningDebtRatio:0.0%} of annualized output · Premium starts above {pricing.PremiumThreshold:0%}";

    private static string DescribeSeasonalAdjustment(SeasonalAdjustment adjustment)
    {
        if (adjustment.CapacityChange == 0)
            return $"demand {adjustment.DemandChange:+0%;-0%}";
        string capacity = $"capacity {adjustment.CapacityChange:+0%;-0%}";
        return adjustment.DemandChange == 0 ? capacity : $"{capacity} · demand {adjustment.DemandChange:+0%;-0%}";
    }

    private void UpdateScreenMenu(PopupMenu menu)
    {
        menu.Clear();
        for (int tab = 0; tab < screens.GetTabCount(); tab++)
        {
            if (screens.IsTabHidden(tab) || screens.IsTabDisabled(tab))
                continue;

            menu.AddRadioCheckItem(screens.GetTabTitle(tab), tab);
            menu.SetItemChecked(menu.ItemCount - 1, tab == screens.CurrentTab);
        }
    }

    private void OpenMetrics(MetricId id)
    {
        metricPanel.SelectMetric(id);
        screens.CurrentTab = screens.GetTabIdxFromControl(metricPanel);
        metricPanel.ScrollVertical = 0;
    }

    private void PopulatePrograms(int pendingId = 0)
    {
        programPanel.Visible = !campaign.Policies.IsEmpty;
        programPicker.Clear();
        programPicker.AddItem("No additional program", 0);
        foreach (var category in campaign.Policies.GroupBy(item => item.Category))
        {
            programPicker.AddSeparator(category.Key == PolicyCategory.PublicServices ? "Public services" : category.Key.ToString());
            programPicker.SetItemId(programPicker.ItemCount - 1, -2 - (int)category.Key);
            foreach (var program in category)
                programPicker.AddItem(program.Title, program.Id);
        }
        programPicker.Select(programPicker.GetItemIndex(pendingId));
        ShowProgram();
    }

    private void ShowProgram()
    {
        int id = programPicker.GetSelectedId();
        var program = id == 0 ? campaign.ProgramDue : campaign.Policies.FirstOrDefault(item => item.Id == id);
        if (program is null)
        {
            programDetails.Text = "Select one program to fund for this turn.";
            return;
        }

        string sector = campaign.EconomySnapshot!.Sectors.Single(item => item.Id == program.SectorId).Name;
        var changes = new List<string> { $"{program.Spending:F2} spending · {sector}" };
        if (campaign.PreviewSolarInvestment(program.Id) is { } solar)
            changes.Add(solar > 0 ? $"{solar:F2} additional installed solar capacity from next month" : "Planned solar capacity is fully installed");
        if (campaign.PreviewGovernance(new CampaignDecision(TaxPolicy.Baseline, PolicyId: program.Id)) is { } governance)
            changes.Add($"{governance.Program.PoliticalCapital} political capital · {governance.Program.AdministrativeCapacity} administrative capacity");
        if (program.DemandGrowth != 0)
            changes.Add($"{PercentagePoints(program.DemandGrowth)} demand growth");
        if (program.CapacityChange != 0)
            changes.Add($"{program.CapacityChange:+0.0%;-0.0%} capacity");
        double investment = campaign.PreviewCapacityInvestment(program);
        if (investment > 0)
            changes.Add($"{investment:+0.0%} restored capacity from next month");
        double training = campaign.PreviewTraining(program);
        if (training > 0)
            changes.Add($"{training:F1} thousand additional qualified workers from next month");
        if (campaign.PreviewIrrigationInvestment(program.Id) is { } irrigation)
            changes.Add(irrigation > 0
                ? $"{irrigation:0.0%} additional water savings per unit from next month"
                : "Installed conservation is at its capacity limit");
        decimal waterSavings = campaign.PreviewWaterConservation(program.Id);
        if (waterSavings > 0)
            changes.Add($"{waterSavings:0%} less water per unit of agricultural output");
        if (campaign.PreviewFuelImportPriority(program.Id) is { } fuelPriority)
            changes.Add($"{fuelPriority:P0} of shared extraction import allowance reserved for power plant fuel");
        if (campaign.PreviewGrainPurchase(program.Id) is { } grain)
            changes.Add($"Buys up to {grain:F2} units of surplus grain for storage");
        if (campaign.PreviewStorageCharge(program.Id) is { } charge)
            changes.Add($"Stores up to {charge:F2} units of this month's wind output");
        if (campaign.PreviewEmissionsStandard(program.Id) is { } emissionsLimit)
            changes.Add($"{emissionsLimit:F2} units maximum thermal emissions this month");
        if (program.ImportSupplyChange != 0)
            changes.Add($"{program.ImportSupplyChange:+0.0%;-0.0%} import availability");
        string gridEffect = investment > 0 && program.SectorId == "UTL"
            ? "\nWind, water, and fuel availability still affect generation. Use Preview trade to check how much demand the grid can serve."
            : "";
        programDetails.Text = $"{program.Description}\n{string.Join(" · ", changes)}{gridEffect}";
    }

    private void RefreshProgramSchedule(bool preserveSelection = false)
    {
        var calendar = campaign.World.Calendar;
        var due = campaign.ProgramDue;
        programPicker.SetItemText(0, due is null ? "No additional program" : $"Scheduled · {due.Title}");
        ShowProgram();
        programSchedule.Visible = campaign.SupportsProgramSchedule && !calendar.IsComplete &&
            (calendar.MonthsRemaining > 1 || due is not null);
        if (!programSchedule.Visible)
            return;

        int selectedDate = preserveSelection ? scheduleMonth.GetSelectedId() : -1;
        scheduleMonth.Clear();
        var schedule = campaign.World.ProgramSchedule;
        for (int offset = due is null ? 1 : 0; offset < calendar.MonthsRemaining; offset++)
        {
            var month = calendar.Month.AddMonths(offset);
            int id = schedule.FirstOrDefault(item => item.Month == month).PolicyId;
            string title = id == 0 ? "" : $" · {campaign.Policies.Single(policy => policy.Id == id).Title}";
            scheduleMonth.AddItem($"{month:MMMM yyyy}{title}", month.DayNumber);
        }
        scheduleMonth.Select(Math.Max(0, scheduleMonth.GetItemIndex(selectedDate)));
        RefreshScheduleButtons();
    }

    private void RefreshScheduleButtons()
    {
        if (!programSchedule.Visible)
            return;

        var month = DateOnly.FromDayNumber(scheduleMonth.GetSelectedId());
        bool booked = campaign.World.ProgramSchedule.Any(item => item.Month == month);
        scheduleProgram.Text = booked ? "Replace scheduled program" : "Schedule selected program";
        scheduleProgram.Disabled = programPicker.GetSelectedId() <= 0 || month <= campaign.World.Calendar.Month;
        cancelSchedule.Visible = booked;
    }

    private void ScheduleSelectedProgram()
    {
        var month = DateOnly.FromDayNumber(scheduleMonth.GetSelectedId());
        int id = programPicker.GetSelectedId();
        campaign.ScheduleProgram(month, id);
        programPicker.Select(0);
        RefreshProgramSchedule(preserveSelection: true);
        RefreshGovernancePreview();
        scheduleStatus.Text = $"{campaign.Policies.Single(policy => policy.Id == id).Title} scheduled for {month:MMMM}.";
    }

    private void CancelSelectedSchedule()
    {
        var month = DateOnly.FromDayNumber(scheduleMonth.GetSelectedId());
        campaign.CancelScheduledProgram(month);
        RefreshProgramSchedule(preserveSelection: true);
        RefreshGovernancePreview();
        scheduleStatus.Text = $"Program cancelled for {month:MMMM}.";
    }

    private void RefreshEvents(WorldSnapshot snapshot)
    {
        var events = snapshot.Events;
        bool showInbox = events is not null && !events.Inbox.IsEmpty && !snapshot.Calendar.IsComplete;
        eventPicker.Visible = showInbox;
        openEvent.Visible = showInbox;
        if (showInbox)
        {
            var entries = events!.Inbox.Select(item => (Item: item, Crisis: campaign.Briefings?.Crisis(item.DefinitionId) is not null))
                .OrderByDescending(entry => entry.Crisis).ToArray();
            PopulatePicker(eventPicker, entries.Select(entry => (entry.Item.InstanceId, entry.Crisis
                ? $"Crisis · {campaign.GetEventDefinition(entry.Item.DefinitionId).Title}"
                : campaign.GetEventDefinition(entry.Item.DefinitionId).Title)));
            var selection = queuedEvent is { } response
                ? events.Inbox.FirstOrDefault(item => item.InstanceId == response.InstanceId)
                : null;
            inboxStatus.Text = selection is not null ? $"Queued for the next turn · {campaign.GetEventDefinition(selection.DefinitionId).Title}" :
                entries[0].Crisis ? $"Urgent crisis · {events.Inbox.Length} decisions pending" :
                $"Pending decisions  {events.Inbox.Length}";
        }
        else
        {
            inboxStatus.Text = snapshot.Calendar.IsComplete ? "Campaign complete" : "No decisions pending";
        }

        var edition = events?.Newspaper.LastOrDefault();
        newspaper.Visible = edition is not null;
        if (edition is not null)
        {
            string stories = string.Join("\n\n", edition.Entries.Select(HarborBriefings.V1.FormatNews));
            newspaper.Text = $"Lydora Herald · {edition.Month:MMMM yyyy}\n\n{stories}";
        }
    }

    private void OpenEvent()
    {
        int id = eventPicker.GetSelectedId();
        var item = campaign.World.Events!.Inbox.Single(queued => queued.InstanceId == id);
        var definition = campaign.GetEventDefinition(item.DefinitionId);
        eventTitle.Text = definition.Title;
        eventBriefing.Text = definition.Briefing;
        var crisis = campaign.Briefings?.Crisis(definition.Id);
        eventSpeaker.Visible = crisis is not null;
        if (crisis is not null)
        {
            var person = campaign.Briefings!.Character(crisis.CharacterId);
            eventPortrait.Texture = GuidePanel.Portrait(person);
            eventSource.Text = $"{person.Name}\n{person.Role}";
        }
        eventChoice.Clear();
        eventChoice.AddItem("Leave in inbox", 0);
        foreach (var option in definition.Options)
            eventChoice.AddItem(option.Label, option.Id);
        eventChoice.Select(queuedEvent is { } response && response.InstanceId == id
            ? eventChoice.GetItemIndex(response.OptionId) : 0);
        RefreshEventImpact();
        decisionOverlay.Show();
        eventChoice.GrabFocus();
    }

    private void RefreshEventImpact()
    {
        var optionId = eventChoice.GetSelectedId();
        if (optionId == 0)
        {
            eventImpact.Text = "The decision stays in the inbox.";
            return;
        }

        var world = campaign.World;
        var item = world.Events!.Inbox.Single(queued => queued.InstanceId == eventPicker.GetSelectedId());
        var option = campaign.GetEventDefinition(item.DefinitionId).Options.Single(choice => choice.Id == optionId);
        var utilityResponse = campaign.PreviewUtilityResponse(item.DefinitionId, optionId);
        int monthsRemaining = world.Calendar.DurationMonths - world.Calendar.MonthsResolved;
        var details = option.Effects.Where(effect => effect.DelayMonths < monthsRemaining)
            .GroupBy(effect => effect.DelayMonths).OrderBy(group => group.Key).Select(group =>
            {
                string timing = group.Key == 0 ? "This turn" : $"{world.Calendar.Month.AddMonths(group.Key):MMMM}";
                double spending = group.Sum(effect => effect.Spending);
                double demand = group.Sum(effect => effect.DemandGrowth);
                var changes = new List<string>();
                if (spending != 0)
                    changes.Add($"{spending:F2} spending");
                if (demand != 0)
                    changes.Add($"{PercentagePoints(demand)} demand growth");
                if (group.Key == 0 && utilityResponse is { StandbyCapacity: > 0 } rent)
                    changes.Add($"{rent.StandbyCapacity:F2} units of standby thermal capacity");
                if (group.Key == 0 && utilityResponse is { DemandReduction: > 0 } conserve)
                    changes.Add($"{conserve.DemandReduction:0%} less utility demand");
                if (group.Any(effect => effect.FollowUpEventId != 0) && group.Key < monthsRemaining - 1)
                    changes.Add("follow-up briefing");
                return changes.Count == 0 ? null : $"{timing} · {string.Join(" · ", changes)}";
            }).OfType<string>();
        eventImpact.Text = string.Join("\n", details);
    }

    private void QueueEvent()
    {
        int option = eventChoice.GetSelectedId();
        int instanceId = eventPicker.GetSelectedId();
        if (option > 0)
            queuedEvent = new EventResponse(instanceId, option);
        else if (queuedEvent?.InstanceId == instanceId)
            queuedEvent = null;
        CloseEvent();
        RefreshEvents(campaign.World);
    }

    private void CloseEvent()
    {
        decisionOverlay.Hide();
        openEvent.GrabFocus();
    }

    public override void _ExitTree() => GetWindow().GoBackRequested -= NavigateBack;

    public override void _UnhandledKeyInput(InputEvent input)
    {
        if (input is InputEventKey { Keycode: Key.Escape, Pressed: true, Echo: false } && DismissTopPanel())
            GetViewport().SetInputAsHandled();
    }

    private void NavigateBack()
    {
        if (!IsVisibleInTree() || DismissTopPanel())
            return;

        screens.CurrentTab = 0;
    }

    private bool DismissTopPanel()
    {
        if (turnResolution.Visible)
            return true;
        if (campaignSetup.Visible)
            campaignSetup.Hide();
        else if (savePanel.Visible)
            savePanel.Hide();
        else if (tutorial.Visible)
            tutorial.Dismiss();
        else if (guidePanel.Visible)
            guidePanel.Hide();
        else if (decisionOverlay.Visible)
            CloseEvent();
        else
            return false;
        return true;
    }

    private void RefreshConflict(WorldSnapshot snapshot)
    {
        var conflict = snapshot.PlayerCountry.Systems!.Conflict;
        conflictDetails.Visible = conflict is not null;
        conflictOrder.Visible = campaign.CanIssueSupplyOrder;
        RefreshConflictSchedule();
        GetNode<Label>("%ConflictHeading").Visible = conflictOrder.Visible || conflictSchedule.Visible;
        if (conflict is null)
            return;

        string rival = snapshot.GetCountry(conflict.RivalId).Name;
        if (conflict.LastReport is not { } last)
        {
            string opening = new DateOnly(snapshot.Calendar.Month.Year, campaign.ConflictOpeningMonth, 1).ToString("MMMM");
            conflictDetails.Text = $"{conflict.Name} · {rival}\nThe dispute opens in {opening}.";
            return;
        }

        string outcome = conflict.Settlement switch
        {
            SettlementTerms.MutualWithdrawal => "Ceasefire · Mutual withdrawal",
            SettlementTerms.MonitoredTruce => "Ceasefire · Monitored truce",
            _ => last.CeasefireDeclined ? "Ceasefire proposal declined" : "Dispute active",
        };
        string units = string.Join("\n", conflict.Units.Select(unit => $"{unit.Name} · Readiness {unit.Readiness}%"));
        conflictDetails.Text = $"""
            {conflict.Name} · {rival}
            {outcome}
            Morale {conflict.Morale}% · Supply stock {conflict.SupplyStock}
            {last.Month:MMMM} · {last.DaysResolved} days resolved
            Supply delivered {last.SupplyDelivered} / {last.SupplyNeeded}
            Readiness lost · Pressure {last.PressureLoss} · Shortages {last.ShortageLoss}
            Extra supply spending {last.Cost:F2}

            {units}
            """;
        if (last.ScheduledOrder is { } scheduled)
        {
            string outcomeText = scheduled.Applied ? "applied" : "skipped after settlement";
            conflictDetails.Text += $"\nBooked order · {scheduled.Booking.Date:MMMM d} · {ConflictOrderName(scheduled.Booking.Order)} · {outcomeText}";
        }
    }

    private void RefreshConflictSchedule(DateOnly? selected = null)
    {
        var dates = campaign.ConflictBookingDates().ToArray();
        conflictSchedule.Visible = dates.Length > 0;
        if (!conflictSchedule.Visible)
            return;

        conflictDate.Clear();
        foreach (var date in dates)
            conflictDate.AddItem($"{date:MMMM d, yyyy}", date.DayNumber);
        var due = campaign.ConflictOrderBookedFor(campaign.World.Calendar.Month);
        int selectedId = (selected ?? due?.Date ?? dates[0]).DayNumber;
        conflictDate.Select(Math.Max(0, conflictDate.GetItemIndex(selectedId)));
        ShowConflictSchedule();
    }

    private static string ConflictOrderName(ConflictOrder order) =>
        order == ConflictOrder.Resupply ? "Fund extra supplies" : "Seek ceasefire";

    private DateOnly SelectedConflictDate => DateOnly.FromDayNumber(conflictDate.GetSelectedId());

    private void ShowConflictSchedule()
    {
        if (!conflictSchedule.Visible)
            return;

        var month = SelectedConflictDate;
        var booked = campaign.ConflictOrderBookedFor(month);
        bookConflict.Text = booked is null ? "Book dated order" : "Replace booked order";
        cancelConflictBooking.Visible = booked is not null;
        conflictOrder.SetItemText(0, campaign.ConflictOrderBookedFor(campaign.World.Calendar.Month) is null
            ? "Hold positions" : "Follow this month's booking");

        var order = (ConflictOrder)datedConflictOrder.GetSelectedId();
        var cost = campaign.ConflictOrderCost(order);
        double spending = order == ConflictOrder.Resupply ? campaign.ExtraSupplySpending : 0;
        string summary = $"{cost.PoliticalCapital} political capital · {cost.AdministrativeCapacity} administrative capacity · {spending:F2} spending when applied";
        foreach (var entry in campaign.World.ConflictSchedule)
            summary += $"\nBooked · {entry.Date:MMMM d} · {ConflictOrderName(entry.Order)}";

        var current = (ConflictOrder)conflictOrder.GetSelectedId();
        if (campaign.PreviewScheduledConflictOrder(current) is { Applied: false })
            summary += "\nThis month's booking is expected to be skipped after settlement.";
        else if (current != ConflictOrder.Hold && campaign.ConflictOrderBookedFor(campaign.World.Calendar.Month) is not null)
            summary += "\nThe immediate order will replace this month's booking.";
        conflictScheduleInfo.Text = summary;
    }

    private void BookConflictOrder()
    {
        var date = SelectedConflictDate;
        campaign.ScheduleConflictOrder(date, (ConflictOrder)datedConflictOrder.GetSelectedId());
        RefreshConflictSchedule(date);
        RefreshGovernancePreview();
    }

    private void CancelConflictBooking()
    {
        var date = SelectedConflictDate;
        campaign.CancelScheduledConflictOrder(date);
        RefreshConflictSchedule(date);
        RefreshGovernancePreview();
    }

    private void RefreshWorldPickers(WorldSnapshot snapshot)
    {
        var previous = displayedWorld;
        if (previous is null || previous.PlayerCountryId != snapshot.PlayerCountryId ||
            previous.Provinces != snapshot.Provinces && !previous.Provinces.SequenceEqual(snapshot.Provinces))
        {
            var provinces = snapshot.Provinces.Where(province => province.CountryId == snapshot.PlayerCountryId).ToArray();
            provinceMap.SetProvinces(provinces);
            PopulatePicker(provincePicker, provinces.Select(province => (province.Id.Value, province.Name)));
        }
        mapLegend.Text = provinceMap.DescribeMode();
        ShowProvince();
        var countries = snapshot.Countries.Select(country => (country.Id.Value, country.Name));
        if (previous is null || !countries.SequenceEqual(previous.Countries.Select(country => (country.Id.Value, country.Name))))
            PopulatePicker(countryPicker, countries);
        displayedWorld = snapshot;
        ShowCountry();
    }

    private static void PopulatePicker(OptionButton picker, IEnumerable<(int Id, string Name)> choices)
    {
        int previousId = picker.GetSelectedId();
        picker.Clear();
        foreach (var (id, name) in choices)
            picker.AddItem(name, id);
        picker.Select(Math.Max(0, picker.GetItemIndex(previousId)));
    }

    private void ShowProvince()
    {
        var province = campaign.World.GetProvince(new ProvinceId(provincePicker.GetSelectedId()));
        provinceMap.SelectProvince(province.Id.Value);
        provinceDetails.Text = $"{province.Name} · {provinceMap.TerrainName(province.Id.Value)} · Population {province.Population:N0}";
        string resources = provinceMap.DescribeResource(province.Id.Value);
        if (resources.Length > 0)
            provinceDetails.Text += $"\n{resources}";
    }

    private void SelectProvince(int provinceId)
    {
        provincePicker.Select(provincePicker.GetItemIndex(provinceId));
        ShowProvince();
    }

    private void ShowCountry()
    {
        var world = campaign.World;
        var country = world.GetCountry(new CountryId(countryPicker.GetSelectedId()));
        if (country.Id == world.PlayerCountryId)
        {
            var dossier = campaign.Dossier;
            var reference = dossier.Reference;
            var government = campaign.World.Government;
            string leadership = government is null
                ? $"Prime Minister {dossier.PrimeMinister}\nOpposition leader {dossier.OppositionLeader}\n{dossier.Summary}"
                : government.Partner is { } partner
                    ? $"{government.LeadParty} governs with {partner}."
                    : government.Outcome == GovernmentOutcome.Caretaker
                        ? $"{government.LeadParty} serves as caretaker."
                        : $"{government.LeadParty} leads the government.";
            countryDetails.Text = $"""
                {country.Name} · Population {country.Population:N0}
                {dossier.Capital} · {dossier.Government}
                Detailed simulation · Provinces, sectors, budget, and politics
                {leadership}

                Real-world reference · {reference.Country}, {reference.Year}
                Population {reference.Population:N0} · GDP US${reference.NominalGdpUsDollars / 1_000_000_000m:F2} billion
                {reference.Dataset} · {reference.License}
                """;
        }
        else if (country.AiEconomy is { } economy)
        {
            var briefing = campaign.GetForeignEconomicPolicy(country.Id)!;
            string estimateDate = world.Calendar.MonthsResolved == 0
                ? "Opening estimates"
                : $"Estimates for {world.Calendar.Month.AddMonths(-1):MMMM yyyy}";
            bool hasRelations = world.Diplomacy?.Relations.Any(relation => relation.Partner == country.Id) ?? false;
            string coverage = hasRelations
                ? "National economy and bilateral relations"
                : "National economy";
            string priority = briefing.Priority switch
            {
                AiPolicyPriority.Growth => "Economic growth",
                AiPolicyPriority.Debt => "Lower public debt",
                AiPolicyPriority.Prices => "Price stability",
                _ => "Balanced",
            };
            (string policy, string driver) = briefing.Policy switch
            {
                AiEconomicPolicy.Invest => ("Invest", "Inflation and debt were below their thresholds at the start of the month."),
                AiEconomicPolicy.ReduceDeficit => ("Reduce deficit",
                    $"Debt was at least {briefing.DebtToMonthlyOutputTarget:F2} times monthly output at the start of the month."),
                AiEconomicPolicy.LowerInflation => ("Lower inflation",
                    $"Monthly inflation was at or above {briefing.InflationTarget:P2} at the start of the month."),
                _ => ("Maintain budget", "This is the opening budget."),
            };
            countryDetails.Text = $"""
                {country.Name} · Population {country.Population:N0}
                {coverage} · {estimateDate}
                Monthly output {economy.MonthlyOutput:F2} · Public debt {economy.PublicDebt:F2}
                Monthly inflation {economy.MonthlyInflation:P2}
                Economic priority · {priority}
                AI policy · {policy}
                {driver}
                """;
            if (briefing.Policy != AiEconomicPolicy.MaintainBudget)
            {
                countryDetails.Text += $"\nBefore shocks · growth {PercentagePoints(briefing.Growth)}" +
                    $" · Fiscal balance {briefing.BalanceRate:P2} of output · Price pressure {PercentagePoints(briefing.PricePressure)}";
            }
        }
        else
        {
            countryDetails.Text = $"{country.Name} · Population {country.Population:N0}\nPopulation record";
        }
    }

    private CampaignDecision SelectedDecision() => new(
        (TaxPolicy)taxPolicy.GetSelectedId(), (TariffPolicy)tariffPolicy.GetSelectedId(),
        (ConflictOrder)conflictOrder.GetSelectedId(), queuedEvent, programPicker.GetSelectedId(), electionPanel.SelectedAction,
        diplomacyPanel.PendingOrder, cabinetPanel.PendingOrders,
        Monetary: (MonetaryStance)monetaryStance.GetSelectedId());

    private void RefreshTrade(TradeSnapshot? trade, EconomySnapshot? economy)
    {
        tradeDetails.Visible = campaign.SupportsTrade;
        if (trade is null)
        {
            tradeDetails.Text = "Trade with Northshore and Eastmark begins after the first month.";
            return;
        }

        var partners = trade.Flows.GroupBy(flow => flow.Partner).Select(partner => new
        {
            Name = partner.Key,
            Exports = partner.Sum(flow => flow.ExportValue),
            Imports = partner.Sum(flow => flow.ImportValue),
        }).OrderByDescending(partner => partner.Imports).ThenBy(partner => partner.Name, StringComparer.Ordinal);
        string partnerLines = string.Join("\n", partners.Select(partner =>
        {
            double importShare = trade.Imports > 0 ? partner.Imports / trade.Imports : 0;
            return $"{partner.Name}  Exports {partner.Exports:F2} · Imports {partner.Imports:F2} ({importShare:P0} of import value)";
        }));
        if (partnerLines.Length == 0)
            partnerLines = "No trade settled this month.";

        tradeDetails.Text = $"""
            Bilateral trade
            Import tariff {trade.TariffRate:P0} base · Duties collected {trade.TariffRevenue:F2}
            Exports {trade.Exports:F2} · Imports {trade.Imports:F2} · Balance {trade.Balance:+0.00;-0.00;0.00}
            {partnerLines}
            """;

        if (economy is not null)
        {
            var flowsBySector = trade.Flows.ToLookup(flow => flow.SectorId, StringComparer.Ordinal);
            string sectors = string.Join("\n", economy.Sectors.Select(sector =>
                SectorSupplyLine(sector, flowsBySector[sector.Id])));
            tradeDetails.Text += $"\n\nSupply and shortages\nUnmet domestic demand {trade.UnmetDomesticDemand:F2} units\n{sectors}";
        }
    }

    private static string SectorSupplyLine(SectorSnapshot sector, IEnumerable<TradeFlow> flows)
    {
        double imports = flows.Sum(flow => flow.MarketImportQuantity);
        double demandShare = sector.Demand > 0 ? Math.Clamp(imports / sector.Demand, 0, 1) : 0;
        double unmet = Math.Max(0, sector.Demand - sector.MarketOutput - imports);
        var supplier = flows.Where(flow => flow.MarketImportQuantity > 0)
            .OrderByDescending(flow => flow.MarketImportQuantity)
            .ThenBy(flow => flow.PartnerId.Value)
            .FirstOrDefault();
        string concentration = supplier is null ? "" :
            $" · Main supplier {supplier.Partner} ({supplier.MarketImportQuantity / imports:P0} of imports)";
        return $"{sector.Name}  Imports {demandShare:P0} of demand · Unmet {unmet:F2} units{concentration}";
    }

    private static string DescribePower(PowerGeneration power, EconomySnapshot economy, TradeSnapshot? trade)
    {
        string electricity = "";
        if (trade is not null)
        {
            var supply = UtilitySupply.Account(economy, trade);
            electricity = $"\nElectricity demand {supply.Demand:F2} · Domestic {supply.Domestic:F2} · Imported {supply.Imports:F2} · Unmet {supply.Unmet:F2}";
        }
        double unusedGridCapacity = Math.Max(0, power.GridCapacity - power.TotalOutput);
        string shortage = power.FuelLimited ? "\nFuel shortage limited thermal generation." : "";
        string solar = power.SolarCapacity > 0 ? $" · Solar {power.SolarOutput:F2} / {power.SolarCapacity:F2}" : "";
        string hydro = power.HydroCapacity > 0 ? $" · Hydro {power.HydroOutput:F2} / {power.HydroCapacity:F2}" : "";
        string wind = power.WindLullShare is { } share ? $"\nWind lull reduced available wind capacity to {share:P0} of usual." : "";
        string response = power.Response switch
        {
            { StandbyCapacity: > 0 } action => $"\nReserve rental added {action.StandbyCapacity:F2} units of thermal capacity.",
            { DemandReduction: > 0 } action => $"\nVoluntary conservation reduced utility demand by {action.DemandReduction:P0}.",
            _ => "",
        };
        string solarInvestment = power.SolarBonusNextMonth > 0
            ? $"\nSolar capacity funded by grants next month {power.SolarBonusNextMonth:F2} units." : "";
        string emissionsLimit = power.ThermalEmissionsLimit is { } limit
            ? $"\nThermal emissions standard limits emissions to {limit:F2} units this month." : "";
        string storage = power.Storage is { } battery
            ? $"\nGrid batteries {battery.Closing:F2} / {battery.Capacity:F2} units · Charged {battery.Charged:F2} · Loss {battery.Loss:F2} · Supplied {battery.Discharged:F2}"
            : "";
        return $"Power generation · Grid capacity {power.GridCapacity:F2} units · Unused grid capacity {unusedGridCapacity:F2}{electricity}\n" +
            $"Wind {power.WindOutput:F2} / {power.WindCapacity:F2}{solar}{hydro}\n" +
            $"Thermal {power.ThermalOutput:F2} / {power.ThermalCapacity:F2}\n" +
            $"Fuel on hand {power.ClosingFuel:F2} · Imported {power.ImportedFuel:F2} · Burned {power.FuelBurned:F2}" +
            $" · Reserved from extraction {power.FuelReservedForNextMonth:F2}{shortage}{wind}{response}{solarInvestment}{emissionsLimit}{storage}";
    }

    private static string DescribeEmissions(EmissionsReport emissions) =>
        $"Modeled emissions {emissions.Total:F2} units\n" +
        $"Thermal power {emissions.Power:F2} · Manufacturing {emissions.Manufacturing:F2} · Agriculture {emissions.Agriculture:F2}";

    private static string DescribeAirPollution(AirPollution air) =>
        $"Air pollution · Closing stock {air.ClosingStock:F2} units · Dispersed {air.Dispersed:F2}" +
        $"\nAdded by thermal power {air.Power:F2} · Manufacturing {air.Manufacturing:F2}" +
        $"\nOutput penalty from opening pollution · Farms {air.AgricultureOutputLoss:P1} · Factories {air.ManufacturingOutputLoss:P1}";

    private static string DescribeLand(CultivableLand land) =>
        $"Cultivable land · {land.AvailableArea:F2} area units · Converted for construction {land.ConvertedArea:F3}" +
        $"\nMarketable yield {land.YieldPerArea:F2} per area unit · Land can support {land.OutputLimit:F2} output" +
        (land.ConstrainsOutput ? "\nAvailable land limits planned farm output." : "");

    private static string DescribeFood(FoodSupply food) =>
        $"Food supply · {food.Coverage:P1} of demand met · {food.Unmet:F2} units unmet" +
        $"\nDomestic {food.Domestic:F2} · Imported {food.Imports:F2} · Exported {food.Exports:F2}" +
        $"\nFood price index {food.PriceIndex:F2}" +
        (food.WagePurchasingPower is { } purchasingPower ? $" · What wages buy {purchasingPower:F2} (opening = 100)" : "") +
        (food.Reserve is { } grain
            ? $"\nGrain reserves {grain.Closing:F2} / {grain.Capacity:F2} units · Stored {grain.Stored:F2} · Released {grain.Released:F2} · Spoiled {grain.Spoiled:F2}"
            : "");

    private static string DescribeRainfall(decimal multiplier) => multiplier switch
    {
        < 1 => " · Dry spell",
        > 1 => " · Rainfall recovery",
        _ => "",
    };

    private static string DescribeWater(AgriculturalWater water)
    {
        string shortage = water.ConstrainsOutput ? $"\nWater limits agricultural output to {water.OutputLimit:F2} units." : "";
        string weather = water.Anomaly is { } anomaly
            ? $"{DescribeRainfall(anomaly.Multiplier)} ({anomaly.Multiplier:P0} of seasonal recharge)"
            : "";
        string conservation = water.ConservationNextMonth > 0
            ? $"\nInstalled conservation reduces water per unit by {water.ConservationNextMonth:P1} next month"
            : "";
        return $"Agricultural water · Reservoir {water.ClosingStock:F2} units · Recharged {water.Recharge:F2}{weather}" +
            $" · Used {water.Used:F2}{shortage}{conservation}";
    }

    private string DescribeInventory(IndustrialInventory? inventory)
    {
        if (inventory is null)
            return "";

        string details = inventory.Used > 0 || inventory.Added > 0
            ? $"\nStock {inventory.ClosingStock:F2} · Used {inventory.Used:F2} · Reserved from output {inventory.Added:F2}" : "";
        if (inventory.Imported > 0)
            details += $" · Industrial imports {inventory.Imported:F2}";
        if (inventory.Bottleneck is { } id)
        {
            string source = campaign.EconomySnapshot!.Sectors.Single(sector => sector.Id == id).Name;
            details += $"\nProduction limited by {source.ToLowerInvariant()} inputs";
        }
        return details;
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

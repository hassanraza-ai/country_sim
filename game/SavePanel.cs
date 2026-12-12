using Godot;
using Sovereign.Core;

namespace Sovereign.Game;

public partial class SavePanel : ColorRect
{
    private const string SlotNamesPath = "user://save-slot-names.cfg";
    private const string SlotNamesSection = "slots";
    private CampaignSaveFiles files = null!;
    private OptionButton picker = null!;
    private Label title = null!;
    private Label details = null!;
    private Label message = null!;
    private Button load = null!;
    private Button save = null!;
    private Button close = null!;
    private Button newCampaign = null!;
    private Control renameRow = null!;
    private LineEdit slotName = null!;
    private ConfigFile slotNames = new();
    private SlotRead?[] previews = [];
    private string[] slotStates = [];
    private string[] descriptions = [];
    private bool atLaunch;

    internal event Action<SaveLocation>? SaveRequested;
    internal event Action<SaveLocation>? LoadRequested;
    internal event Action? NewCampaignRequested;

    public override void _Ready()
    {
        picker = GetNode<OptionButton>("%SavePicker");
        title = GetNode<Label>("%SavesTitle");
        details = GetNode<Label>("%SaveDetails");
        message = GetNode<Label>("%SavePanelStatus");
        load = GetNode<Button>("%LoadSelected");
        save = GetNode<Button>("%SaveSelected");
        close = GetNode<Button>("%CloseSaves");
        newCampaign = GetNode<Button>("%CreateFromSaves");
        renameRow = GetNode<Control>("%RenameSlot");
        slotName = GetNode<LineEdit>("%SlotName");
        picker.ItemSelected += _ =>
        {
            message.Text = "";
            ShowSelection();
        };
        load.Pressed += () => LoadRequested?.Invoke(files.Locations[picker.Selected]);
        save.Pressed += () => SaveRequested?.Invoke(files.Locations[picker.Selected]);
        close.Pressed += Hide;
        newCampaign.Pressed += () => NewCampaignRequested?.Invoke();
        GetNode<Button>("%ExportSaveDiagnostics").Pressed += ExportDiagnostics;
        GetNode<Button>("%ApplySlotName").Pressed += RenameSlot;
        slotName.TextSubmitted += _ => RenameSlot();
    }

    internal void Open(CampaignSaveFiles saveFiles, bool atLaunch = false)
    {
        files = saveFiles;
        this.atLaunch = atLaunch;
        slotNames = ReadSlotNames();
        Reload();
        int firstAvailable = Array.FindIndex(previews, item => item is not null);
        picker.Select(Math.Max(0, firstAvailable));
        title.Text = atLaunch ? "Resume a campaign" : "Campaign saves";
        message.Text = atLaunch && firstAvailable < 0
            ? "No readable save was found. You can start a new campaign." : "";
        ShowSelection();
        Show();
        if (!load.Disabled)
            load.GrabFocus();
        else if (atLaunch)
            newCampaign.GrabFocus();
        else
            picker.GrabFocus();
    }

    internal void ReportStatus(string status, bool refresh)
    {
        if (refresh)
            Reload();
        message.Text = status;
        ShowSelection();
    }

    private void Reload()
    {
        int current = picker.Selected;
        picker.Clear();
        previews = new SlotRead?[files.Locations.Count];
        slotStates = new string[previews.Length];
        descriptions = new string[previews.Length];
        for (int index = 0; index < files.Locations.Count; index++)
        {
            var location = files.Locations[index];
            string tag;
            try
            {
                var result = location.Slot.Read(location.PreviousOnly);
                previews[index] = result;
                var campaign = result.Save.Campaign;
                var currentMonth = campaign.Snapshot.Month;
                string date = result.Phase switch
                {
                    CheckpointPhase.BeforeTurn => $"Before {currentMonth:MMMM yyyy}",
                    CheckpointPhase.AfterTurn => $"After {campaign.Snapshot.LastReport!.Month:MMMM yyyy}",
                    CheckpointPhase.Handover => $"Handover · {currentMonth:MMMM yyyy}",
                    _ => $"{currentMonth:MMMM yyyy}",
                };
                string recovery = result.RecoveredBackup ? "\nThe current file is unavailable. Loading will use its previous copy." : "";
                string challenge = campaign.Options.Challenge == CampaignChallenge.NoBorrowing ? " · No Borrowing" : "";
                tag = result.RecoveredBackup ? "Recovery available" : date;
                slotStates[index] = result.RecoveredBackup ? "backup" : "ready";
                descriptions[index] = $"{campaign.Snapshot.Scenario} · {campaign.Snapshot.Country}\n" +
                    $"{campaign.Snapshot.DurationMonths} months · {campaign.Options.Difficulty}{challenge}\n{date}{recovery}";
            }
            catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
            {
                tag = "Empty";
                slotStates[index] = "empty";
                descriptions[index] = "No campaign has been saved here.";
            }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                tag = "Unavailable";
                slotStates[index] = "unreadable";
                descriptions[index] = "This save could not be read. Choose another slot or checkpoint.";
            }
            picker.AddItem($"{DisplayName(location)} · {tag}");
        }
        picker.Select(Math.Max(0, current));
    }

    private void ExportDiagnostics()
    {
        Reload();
        var slots = new Godot.Collections.Array<Godot.Collections.Dictionary>();
        for (int index = 0; index < previews.Length; index++)
        {
            var row = new Godot.Collections.Dictionary
            {
                ["location"] = files.Locations[index].Name,
                ["state"] = slotStates[index],
            };
            if (previews[index] is { } preview)
            {
                var campaign = preview.Save.Campaign;
                row["scenario"] = campaign.World.ScenarioId;
                row["rulesVersion"] = campaign.RulesVersion;
                row["month"] = campaign.Snapshot.Month.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
                row["monthsResolved"] = campaign.Snapshot.MonthsResolved;
                row["durationMonths"] = campaign.Snapshot.DurationMonths;
                row["phase"] = preview.Phase?.ToString() ?? "Manual";
                row["bytes"] = preview.Bytes;
            }
            slots.Add(row);
        }
        string report = Json.Stringify(new Godot.Collections.Dictionary
        {
            ["schemaVersion"] = 1,
            ["platform"] = OS.GetName(),
            ["slots"] = slots,
        }, "  ");
        const string file = "user://save-diagnostics.json";
        try
        {
            File.WriteAllText(ProjectSettings.GlobalizePath(file), report);
            DisplayServer.ClipboardSet(report);
            ReportStatus("Save diagnostics exported to save-diagnostics.json.", refresh: false);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            ReportStatus("Could not export save diagnostics.", refresh: false);
        }
    }

    private void ShowSelection()
    {
        int index = picker.Selected;
        details.Text = descriptions[index];
        load.Disabled = previews[index] is null;
        var location = files.Locations[index];
        load.Text = atLaunch && previews[index] is { } resume
            ? resume.RecoveredBackup || location.PreviousOnly ? "Recover campaign" : "Continue campaign"
            : "Load selected";
        save.Visible = !atLaunch && location.CanWrite;
        save.Text = previews[index] is not null ? "Replace this save" : "Save here";
        renameRow.Visible = !atLaunch && location.CanRename;
        slotName.Text = location.CanRename ? DisplayName(location) : "";
    }

    private string DisplayName(SaveLocation location) => location.CanRename
        ? slotNames.GetValue(SlotNamesSection, location.Name, location.Name).AsString() : location.Name;

    private static ConfigFile ReadSlotNames()
    {
        var stored = new ConfigFile();
        if (stored.Load(SlotNamesPath) != Error.Ok)
            stored.Clear();
        return stored;
    }

    private void RenameSlot()
    {
        var location = files.Locations[picker.Selected];
        if (!location.CanRename)
            return;

        string name = slotName.Text.Trim();
        if (name.Any(char.IsControl))
        {
            message.Text = "Use a single line for the slot name.";
            return;
        }
        var updated = ReadSlotNames();
        updated.SetValue(SlotNamesSection, location.Name, name.Length == 0 ? location.Name : name);
        string temporary = SlotNamesPath + ".tmp";
        try
        {
            if (updated.Save(temporary) != Error.Ok)
            {
                message.Text = "Could not save the slot name.";
                return;
            }
            File.Move(ProjectSettings.GlobalizePath(temporary), ProjectSettings.GlobalizePath(SlotNamesPath), overwrite: true);
            slotNames = updated;
            ReportStatus("Slot name saved.", refresh: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            message.Text = "Could not save the slot name.";
        }
    }
}

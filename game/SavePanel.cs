using Godot;
using Sovereign.Core;

namespace Sovereign.Game;

public partial class SavePanel : ColorRect
{
    private CampaignSaveFiles files = null!;
    private OptionButton picker = null!;
    private Label details = null!;
    private Label message = null!;
    private Button load = null!;
    private Button save = null!;
    private Button close = null!;
    private SlotRead?[] previews = [];
    private string[] descriptions = [];

    internal event Action<SaveLocation>? SaveRequested;
    internal event Action<SaveLocation>? LoadRequested;
    internal event Action? NewCampaignRequested;

    public override void _Ready()
    {
        picker = GetNode<OptionButton>("%SavePicker");
        details = GetNode<Label>("%SaveDetails");
        message = GetNode<Label>("%SavePanelStatus");
        load = GetNode<Button>("%LoadSelected");
        save = GetNode<Button>("%SaveSelected");
        close = GetNode<Button>("%CloseSaves");
        picker.ItemSelected += _ =>
        {
            message.Text = "";
            ShowSelection();
        };
        load.Pressed += () => LoadRequested?.Invoke(files.Locations[picker.Selected]);
        save.Pressed += () => SaveRequested?.Invoke(files.Locations[picker.Selected]);
        close.Pressed += Hide;
        GetNode<Button>("%CreateFromSaves").Pressed += () => NewCampaignRequested?.Invoke();
    }

    internal void Open(CampaignSaveFiles saveFiles)
    {
        files = saveFiles;
        Reload();
        int firstAvailable = Array.FindIndex(previews, item => item is not null);
        picker.Select(Math.Max(0, firstAvailable));
        message.Text = "";
        ShowSelection();
        Show();
        if (load.Disabled)
            picker.GrabFocus();
        else
            load.GrabFocus();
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
                descriptions[index] = $"{campaign.Snapshot.Scenario} · {campaign.Snapshot.Country}\n" +
                    $"{campaign.Snapshot.DurationMonths} months · {campaign.Options.Difficulty}{challenge}\n{date}{recovery}";
            }
            catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
            {
                tag = "Empty";
                descriptions[index] = "No campaign has been saved here.";
            }
            catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                tag = "Unavailable";
                descriptions[index] = "This save could not be read. Choose another slot or checkpoint.";
            }
            picker.AddItem($"{location.Name} · {tag}");
        }
        picker.Select(Math.Max(0, current));
    }

    private void ShowSelection()
    {
        int index = picker.Selected;
        details.Text = descriptions[index];
        load.Disabled = previews[index] is null;
        save.Visible = files.Locations[index].CanWrite;
        save.Text = previews[index] is not null ? "Replace this save" : "Save here";
    }
}

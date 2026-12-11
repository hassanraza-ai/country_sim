namespace Sovereign.Game;

internal sealed record SaveLocation(string Name, SaveSlot Slot, bool CanWrite, bool PreviousOnly = false, bool CanRename = false);

internal sealed class CampaignSaveFiles
{
    public CampaignSaveFiles(string directory)
    {
        Quicksave = new SaveSlot(Path.Combine(directory, "harbor-recovery.svrn"));
        Automatic = new SaveSlot(Path.Combine(directory, "harbor-recovery-auto.svrn"), automatic: true);
        Locations =
        [
            new("Latest autosave", Automatic, CanWrite: false),
            new("Previous autosave", Automatic, CanWrite: false, PreviousOnly: true),
            new("Slot 1", new SaveSlot(Path.Combine(directory, "harbor-recovery-slot-1.svrn")), CanWrite: true, CanRename: true),
            new("Slot 2", new SaveSlot(Path.Combine(directory, "harbor-recovery-slot-2.svrn")), CanWrite: true, CanRename: true),
            new("Slot 3", new SaveSlot(Path.Combine(directory, "harbor-recovery-slot-3.svrn")), CanWrite: true, CanRename: true),
            new("Quicksave", Quicksave, CanWrite: true),
        ];
    }

    public SaveSlot Quicksave { get; }
    public SaveSlot Automatic { get; }
    public IReadOnlyList<SaveLocation> Locations { get; }
    public bool HasFiles => Locations.Any(location => location.Slot.HasFiles);
}

using Godot;
using Sovereign.Diagnostics;

namespace Sovereign.Game;

public partial class SavePayloadCheck : RefCounted
{
    public bool Run()
    {
        const int samples = 3;
        try
        {
            var (bytes, saves, loads) = SavePayloadProbe.Measure(ProjectSettings.GlobalizePath("user://"), samples);
            GD.Print(FormattableString.Invariant(
                $"Synthetic 8 MiB save: {samples} samples, {bytes} bytes, slowest save {saves.Max():F2} ms, slowest load {loads.Max():F2} ms."));
            return true;
        }
        catch (Exception error)
        {
            GD.PushError($"The synthetic save round trip failed. {error.Message}");
            return false;
        }
    }
}

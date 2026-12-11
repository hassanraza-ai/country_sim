using Godot;

namespace Sovereign.Game;

internal sealed class ReadingSize
{
    private const string SettingsPath = "user://display.cfg";
    private const string Section = "reading";
    private const string Setting = "percent";
    private static readonly int[] Sizes = [100, 125, 150];

    private readonly ConfigFile settings = new();
    private readonly List<(Label Label, int OriginalSize, bool HasOverride)> labels = [];
    private readonly Label status;

    public ReadingSize(OptionButton picker, Label status, params Control[] areas)
    {
        this.status = status;
        foreach (Control area in areas)
            CollectLabels(area, insideScroll: false);

        foreach (int percent in Sizes)
            picker.AddItem($"{percent}%", percent);

        int percentSaved = settings.Load(SettingsPath) == Error.Ok
            ? settings.GetValue(Section, Setting, 100).AsInt32()
            : 100;
        int index = Array.IndexOf(Sizes, percentSaved);
        picker.Select(Math.Max(0, index));
        Apply(picker.GetSelectedId());
        picker.ItemSelected += _ => ChangeSize(picker.GetSelectedId());
    }

    private void CollectLabels(Node node, bool insideScroll)
    {
        insideScroll |= node is ScrollContainer;
        if (insideScroll && node is Label label && label.AutowrapMode != TextServer.AutowrapMode.Off)
            labels.Add((label, label.GetThemeFontSize("font_size"), label.HasThemeFontSizeOverride("font_size")));

        foreach (Node child in node.GetChildren())
            CollectLabels(child, insideScroll);
    }

    private void ChangeSize(int percent)
    {
        Apply(percent);
        settings.SetValue(Section, Setting, percent);
        status.Visible = settings.Save(SettingsPath) != Error.Ok;
        status.Text = status.Visible ? "Text size could not be saved for next time." : "";
    }

    private void Apply(int percent)
    {
        foreach (var (label, originalSize, hasOverride) in labels)
        {
            if (percent == 100 && !hasOverride)
                label.RemoveThemeFontSizeOverride("font_size");
            else
                label.AddThemeFontSizeOverride("font_size", (int)Math.Round(originalSize * percent / 100.0, MidpointRounding.AwayFromZero));
        }
    }
}

using Godot;

namespace Sovereign.Game;

public partial class MetricHistoryChart : Control
{
    private static readonly Color Background = new("#10252e");
    private static readonly Color Grid = new("#3b5260");
    private static readonly Color Text = new("#c3d5d9");
    private static readonly Color Series = new("#80d8be");
    private static readonly Color Selected = new("#ffdf88");
    private (string Label, double Value)[] points = [];
    private int selected;

    public override void _Ready() => Resized += QueueRedraw;

    internal void SetSeries((string Label, double Value)[] series, int selectedIndex)
    {
        points = series;
        selected = selectedIndex;
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Background);
        if (points.Length == 0 || Size.X < 150)
            return;

        var font = GetThemeDefaultFont();
        float left = 61;
        float right = Size.X - 23;
        float top = 16;
        float bottom = Size.Y - 33;
        double minimum = points.Min(point => point.Value);
        double maximum = points.Max(point => point.Value);
        double padding = Math.Max(0.005, (maximum - minimum) * 0.1);
        minimum -= padding;
        maximum += padding;

        for (int tick = 0; tick < 3; tick++)
        {
            float fraction = tick / 2f;
            float y = Mathf.Lerp(top, bottom, fraction);
            double value = maximum - (maximum - minimum) * fraction;
            DrawLine(new(left, y), new(right, y), Grid);
            DrawString(font, new Vector2(4, y + 4), $"{value:F2}", HorizontalAlignment.Right, left - 12, 12, Text);
        }

        var positions = new Vector2[points.Length];
        for (int index = 0; index < points.Length; index++)
        {
            float x = points.Length == 1 ? (left + right) / 2 : Mathf.Lerp(left, right, (float)index / (points.Length - 1));
            float y = Mathf.Lerp(bottom, top, (float)((points[index].Value - minimum) / (maximum - minimum)));
            positions[index] = new Vector2(x, y);
        }

        if (positions.Length > 1)
            DrawPolyline(positions, Series, 2.5f, true);
        foreach (Vector2 position in positions)
            DrawCircle(position, 3, Series, antialiased: true);

        var active = positions[selected];
        DrawLine(new Vector2(active.X, top), new Vector2(active.X, bottom), Selected, 1);
        DrawCircle(active, 5, Selected, antialiased: true);

        DrawPeriod(0);
        if (positions.Length > 4)
            DrawPeriod(positions.Length / 2);
        if (positions.Length > 1)
            DrawPeriod(positions.Length - 1);

        void DrawPeriod(int index) => DrawString(font, new Vector2(positions[index].X - 22, bottom + 21),
            points[index].Label, HorizontalAlignment.Center, 44, 12, Text);
    }
}

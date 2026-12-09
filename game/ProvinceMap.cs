using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using Sovereign.Core;

namespace Sovereign.Game;

public enum ProvinceMapMode
{
    Political,
    Population,
    Terrain,
}

public partial class ProvinceMap : Control
{
    [Signal]
    public delegate void ProvinceSelectedEventHandler(int provinceId);

    private static readonly Vector2 MapSize = new(455, 312);
    private static readonly Color Water = new("#102b3b");
    private static readonly Color Grid = new("#234252");
    private static readonly Color Border = new("#142e2c");
    private static readonly Color SelectedBorder = new("#ffdf88");
    private readonly Dictionary<int, ProvinceSnapshot> provinces = [];
    private MapShape[] shapes = [];
    private ProvinceMapMode mode;
    private int selectedId;
    private int minPopulation;
    private int maxPopulation;

    public override void _Ready()
    {
        string data = Godot.FileAccess.GetFileAsString("res://maps/lydora.json");
        var geometry = JsonSerializer.Deserialize(data, MapJsonContext.Default.ProvinceGeometryArray)
            ?? throw new InvalidDataException("Lydora map geometry is missing.");
        shapes = geometry.Select(province =>
        {
            var vertices = province.Points.Select(point => new Vector2(point[0], point[1])).ToArray();
            var center = vertices.Aggregate(Vector2.Zero, (sum, point) => sum + point) / vertices.Length;
            return new MapShape(province.Id, province.Label, province.Terrain, vertices, center);
        }).ToArray();
        Resized += QueueRedraw;
    }

    public void SetProvinces(IEnumerable<ProvinceSnapshot> entries)
    {
        provinces.Clear();
        foreach (var province in entries)
            provinces.Add(province.Id.Value, province);

        minPopulation = provinces.Values.Min(province => province.Population);
        maxPopulation = provinces.Values.Max(province => province.Population);
        QueueRedraw();
    }

    public void SetMode(ProvinceMapMode next)
    {
        mode = next;
        QueueRedraw();
    }

    public void SelectProvince(int id)
    {
        selectedId = id;
        QueueRedraw();
    }

    public string TerrainName(int id) => shapes.Single(shape => shape.Id == id).Terrain;

    public string DescribeMode() => mode switch
    {
        ProvinceMapMode.Population => $"Population · {minPopulation:N0} light to {maxPopulation:N0} dark",
        ProvinceMapMode.Terrain => "Terrain · Coast teal, plains green, highlands ochre",
        _ => "Political · Lydora’s provincial boundaries",
    };

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Water);
        for (int column = 1; column < 8; column++)
        {
            float x = Size.X * column / 8;
            DrawLine(new Vector2(x, 0), new Vector2(x, Size.Y), Grid);
        }
        for (int row = 1; row < 6; row++)
        {
            float y = Size.Y * row / 6;
            DrawLine(new Vector2(0, y), new Vector2(Size.X, y), Grid);
        }

        float scale = MapScale();
        Vector2 origin = MapOrigin(scale);
        var font = GetThemeDefaultFont();
        MapShape? selected = null;
        foreach (var shape in shapes)
        {
            var points = ScreenPoints(shape, origin, scale);
            if (!provinces.TryGetValue(shape.Id, out var province))
            {
                DrawColoredPolygon(points, new Color("#284744"));
                DrawPolyline([.. points, points[0]], Border, 1.5f, true);
                continue;
            }

            DrawColoredPolygon(points, Fill(shape, province));
            DrawPolyline([.. points, points[0]], Border, 1.5f, true);
            if (shape.Id == selectedId)
                selected = shape;
        }

        if (selected is not null)
        {
            var outline = ScreenPoints(selected, origin, scale);
            DrawPolyline([.. outline, outline[0]], SelectedBorder, 3, true);
        }

        foreach (var shape in shapes.Where(shape => provinces.ContainsKey(shape.Id)))
        {
            Vector2 labelPosition = origin + shape.Center * scale + new Vector2(-47, 4);
            DrawString(font, labelPosition, shape.Label, HorizontalAlignment.Center,
                94, 12, new Color("#f4f6ed"));
        }
    }

    public override void _GuiInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } click)
            return;

        int id = ProvinceAt(click.Position);
        if (id < 0)
            return;

        EmitSignal(SignalName.ProvinceSelected, id);
        AcceptEvent();
    }

    public int ProvinceAt(Vector2 localPosition)
    {
        float scale = MapScale();
        Vector2 location = (localPosition - MapOrigin(scale)) / scale;
        return shapes.FirstOrDefault(shape =>
            provinces.ContainsKey(shape.Id) && Geometry2D.IsPointInPolygon(location, shape.Vertices))?.Id ?? -1;
    }

    public Vector2 ProvinceCenter(int provinceId)
    {
        float scale = MapScale();
        return MapOrigin(scale) + shapes.Single(shape => shape.Id == provinceId).Center * scale;
    }

    private float MapScale() => Math.Max(0.01f, Math.Min(Size.X / MapSize.X, Size.Y / MapSize.Y));
    private Vector2 MapOrigin(float scale) => (Size - MapSize * scale) / 2;
    private static Vector2[] ScreenPoints(MapShape shape, Vector2 origin, float scale) =>
        shape.Vertices.Select(point => origin + point * scale).ToArray();

    private Color Fill(MapShape shape, ProvinceSnapshot province) => mode switch
    {
        ProvinceMapMode.Population => new Color("#5c897e").Lerp(new Color("#183e4b"),
            (float)(province.Population - minPopulation) / Math.Max(1, maxPopulation - minPopulation)),
        ProvinceMapMode.Terrain => shape.Terrain switch
        {
            "Coast" => new Color("#3f707b"),
            "Highlands" => new Color("#78634b"),
            _ => new Color("#536b4d"),
        },
        _ => new Color("#3f665e"),
    };

    private sealed record MapShape(int Id, string Label, string Terrain, Vector2[] Vertices, Vector2 Center);
}

internal sealed record ProvinceGeometry(int Id, string Label, string Terrain, float[][] Points);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ProvinceGeometry[]))]
internal sealed partial class MapJsonContext : JsonSerializerContext;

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
    Resources,
}

[JsonConverter(typeof(JsonStringEnumConverter<ProvinceResource>))]
internal enum ProvinceResource { None, Cropland, Quarry, Port }

public partial class ProvinceMap : Control
{
    [Signal]
    public delegate void ProvinceSelectedEventHandler(int provinceId);

    private static readonly Vector2 MapSize = new(455, 312);
    private const float MaximumZoom = 3;
    private static readonly Color Water = new("#102b3b");
    private static readonly Color Grid = new("#234252");
    private static readonly Color Border = new("#142e2c");
    private static readonly Color SelectedBorder = new("#ffdf88");
    private static readonly Color LabelInk = new("#f4f6ed");
    private static readonly Color MarkerBackground = new("#17272d");
    private readonly Dictionary<int, ProvinceSnapshot> provinces = [];
    private MapShape[] shapes = [];
    private ProvinceMapMode mode;
    private DateOnly? waterWarning;
    private int selectedId;
    private int minPopulation;
    private int maxPopulation;
    private float zoom = 1;
    private Vector2 pan;
    private Vector2? pointerStart;
    private Vector2 lastPointer;
    private bool dragging;
    private readonly Dictionary<int, Vector2> touches = [];
    private bool pinching;

    public override void _Ready()
    {
        string data = Godot.FileAccess.GetFileAsString("res://maps/lydora.json");
        var geometry = JsonSerializer.Deserialize(data, MapJsonContext.Default.ProvinceGeometryArray)
            ?? throw new InvalidDataException("Lydora map geometry is missing.");
        shapes = geometry.Select(province =>
        {
            var vertices = province.Points.Select(point => new Vector2(point[0], point[1])).ToArray();
            var center = vertices.Aggregate(Vector2.Zero, (sum, point) => sum + point) / vertices.Length;
            return new MapShape(province.Id, province.Label, province.Terrain, province.Resource, vertices, center);
        }).ToArray();
        Resized += () =>
        {
            ClampPan();
            QueueRedraw();
        };
        VisibilityChanged += () =>
        {
            pointerStart = null;
            touches.Clear();
            pinching = false;
        };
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

    public void SetWaterWarning(DateOnly? month)
    {
        if (waterWarning == month)
            return;
        waterWarning = month;
        if (mode == ProvinceMapMode.Resources)
            QueueRedraw();
    }

    public void SelectProvince(int id)
    {
        if (selectedId == id)
            return;
        selectedId = id;
        QueueRedraw();
    }

    public string TerrainName(int id) => shapes.Single(shape => shape.Id == id).Terrain;

    public string DescribeResource(int id)
    {
        if (mode != ProvinceMapMode.Resources)
            return "";
        return shapes.Single(shape => shape.Id == id).Resource switch
        {
            ProvinceResource.Cropland => waterWarning is { } month
                ? $"Cropland · Lydora’s farm water supply may fall short in {month:MMMM}"
                : "Cropland",
            ProvinceResource.Quarry => "Quarry",
            ProvinceResource.Port => "Port facilities",
            _ => "No resource site shown",
        };
    }

    public string DescribeMode() => mode switch
    {
        ProvinceMapMode.Population => $"Population · {minPopulation:N0} light to {maxPopulation:N0} dark",
        ProvinceMapMode.Terrain => "Terrain · Coast teal, plains green, highlands ochre",
        ProvinceMapMode.Resources => "Resources · F Cropland · Q Quarry · P Port" +
            (waterWarning is { } month ? $"\nF! Cropland at risk · National water shortage possible in {month:MMMM}" : ""),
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
            var center = origin + shape.Center * scale;
            DrawString(font, center + new Vector2(-47, 4), shape.Label, HorizontalAlignment.Center,
                94, 11, LabelInk);
            if (mode == ProvinceMapMode.Resources && GetResourceMarker(shape.Resource) is { } marker)
            {
                DrawRect(new Rect2(center + new Vector2(-10, 7), new Vector2(20, 14)), MarkerBackground);
                DrawString(font, center + new Vector2(-10, 18), marker, HorizontalAlignment.Center,
                    20, 11, LabelInk);
            }
        }
    }

    private string? GetResourceMarker(ProvinceResource resource) => resource switch
    {
        ProvinceResource.Cropland => waterWarning is null ? "F" : "F!",
        ProvinceResource.Quarry => "Q",
        ProvinceResource.Port => "P",
        _ => null,
    };

    public override void _GuiInput(InputEvent input)
    {
        switch (input)
        {
            case InputEventScreenTouch touch:
                if (touch.Pressed)
                    touches[touch.Index] = touch.Position;
                else
                    touches.Remove(touch.Index);
                if (touches.Count >= 2)
                {
                    pinching = true;
                    pointerStart = null;
                }
                break;
            case InputEventScreenDrag touchDrag when touches.TryGetValue(touchDrag.Index, out var previous):
                touches[touchDrag.Index] = touchDrag.Position;
                if (touches.Count == 2)
                {
                    var other = touches.First(item => item.Key != touchDrag.Index).Value;
                    float distance = previous.DistanceTo(other);
                    if (distance > 1)
                    {
                        Vector2 midpoint = (previous + other) / 2;
                        ZoomAt(touchDrag.Position.DistanceTo(other) / distance, midpoint);
                        PanBy((touchDrag.Position - previous) / 2);
                    }
                    AcceptEvent();
                }
                break;
            case InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wheel:
                ZoomAt(wheel.ButtonIndex == MouseButton.WheelUp ? 1.25f : 0.8f, wheel.Position);
                AcceptEvent();
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } press:
                if (touches.Count <= 1)
                {
                    pinching = false;
                    pointerStart = lastPointer = press.Position;
                    dragging = false;
                }
                break;
            case InputEventMouseMotion motion when pointerStart is { } start && !pinching && zoom > 1:
                dragging |= start.DistanceSquaredTo(motion.Position) > 36;
                if (dragging)
                {
                    PanBy(motion.Position - lastPointer);
                    AcceptEvent();
                }
                lastPointer = motion.Position;
                break;
            case InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } release:
                bool wasPressed = pointerStart is not null;
                pointerStart = null;
                if (wasPressed && !pinching && !dragging)
                    SelectAt(release.Position);
                break;
        }
    }

    private void SelectAt(Vector2 point)
    {
        int id = ProvinceAt(point);
        if (id < 0)
            return;

        EmitSignal(SignalName.ProvinceSelected, id);
        AcceptEvent();
    }

    public void ZoomBy(float factor) => ZoomAt(factor, Size / 2);

    public void ResetView()
    {
        zoom = 1;
        pan = Vector2.Zero;
        QueueRedraw();
    }

    private void ZoomAt(float factor, Vector2 anchor)
    {
        float scale = MapScale();
        Vector2 location = (anchor - MapOrigin(scale)) / scale;
        zoom = Math.Clamp(zoom * factor, 1, MaximumZoom);
        float nextScale = MapScale();
        pan = anchor - location * nextScale - CenteredOrigin(nextScale);
        ClampPan();
        QueueRedraw();
    }

    private void PanBy(Vector2 delta)
    {
        pan += delta;
        ClampPan();
        QueueRedraw();
    }

    private void ClampPan()
    {
        var overflow = (MapSize * MapScale() - Size) / 2;
        float limitX = Math.Max(0, overflow.X);
        float limitY = Math.Max(0, overflow.Y);
        pan = new(Math.Clamp(pan.X, -limitX, limitX), Math.Clamp(pan.Y, -limitY, limitY));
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

    private float MapScale() => Math.Max(0.01f, Math.Min(Size.X / MapSize.X, Size.Y / MapSize.Y)) * zoom;
    private Vector2 CenteredOrigin(float scale) => (Size - MapSize * scale) / 2;
    private Vector2 MapOrigin(float scale) => CenteredOrigin(scale) + pan;
    private static Vector2[] ScreenPoints(MapShape shape, Vector2 origin, float scale) =>
        shape.Vertices.Select(point => origin + point * scale).ToArray();

    private Color Fill(MapShape shape, ProvinceSnapshot province) => mode switch
    {
        ProvinceMapMode.Population => new Color("#4d776e").Lerp(new Color("#183e4b"),
            (float)(province.Population - minPopulation) / Math.Max(1, maxPopulation - minPopulation)),
        ProvinceMapMode.Terrain => shape.Terrain switch
        {
            "Coast" => new Color("#3f707b"),
            "Highlands" => new Color("#78634b"),
            _ => new Color("#536b4d"),
        },
        ProvinceMapMode.Resources => shape.Resource switch
        {
            ProvinceResource.Cropland when waterWarning is not null => new Color("#bc8845"),
            ProvinceResource.Cropland => new Color("#4c8359"),
            ProvinceResource.Quarry => new Color("#8e6747"),
            ProvinceResource.Port => new Color("#356f8e"),
            _ => new Color("#415452"),
        },
        _ => new Color("#3f665e"),
    };

    private sealed record MapShape(int Id, string Label, string Terrain, ProvinceResource Resource, Vector2[] Vertices, Vector2 Center);
}

internal sealed record ProvinceGeometry(int Id, string Label, string Terrain, float[][] Points,
    ProvinceResource Resource = ProvinceResource.None);

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ProvinceGeometry[]))]
internal sealed partial class MapJsonContext : JsonSerializerContext;

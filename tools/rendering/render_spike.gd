extends Node2D

const COLUMNS := 50
const ROWS := 70
const CHART_POINTS := 120
const WARMUP_FRAMES := 60
const MEASURED_FRAMES := 240
const CELL := Vector2(12, 9)

var camera := Camera2D.new()
var chart := Line2D.new()
var frame := 0
var measure := false
var previous_frame_us := 0
var frame_times := PackedFloat64Array()


func _ready() -> void:
    measure = "--measure-rendering" in OS.get_cmdline_user_args()
    if measure and DisplayServer.get_name() == "headless":
        push_error("The render spike requires a graphical display.")
        get_tree().quit(1)
        return

    DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
    var map := build_map()
    if map.mesh.get_surface_count() != 1:
        map.free()
        push_error("The province mesh could not be built.")
        get_tree().quit(1)
        return
    add_child(map)
    add_child(camera)
    camera.make_current()
    build_chart()


func build_map() -> MeshInstance2D:
    var vertices := PackedVector2Array()
    var colors := PackedColorArray()
    vertices.resize(COLUMNS * ROWS * 6)
    colors.resize(vertices.size())

    var index := 0
    for y in range(ROWS):
        for x in range(COLUMNS):
            var a := corner(x, y)
            var b := corner(x + 1, y)
            var c := corner(x + 1, y + 1)
            var d := corner(x, y + 1)
            var center := (a + b + c + d) / 4.0
            var color := Color.from_hsv(0.36 + 0.17 * sin(x * 0.1 + y * 0.17), 0.51, 0.59)
            for point: Vector2 in [a, b, c, a, c, d]:
                vertices[index] = center.lerp(point, 0.92)
                colors[index] = color
                index += 1

    var arrays: Array = []
    arrays.resize(Mesh.ARRAY_MAX)
    arrays[Mesh.ARRAY_VERTEX] = vertices
    arrays[Mesh.ARRAY_COLOR] = colors

    var mesh := ArrayMesh.new()
    mesh.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays, [], {}, Mesh.ARRAY_FLAG_USE_2D_VERTICES)
    var map := MeshInstance2D.new()
    map.mesh = mesh
    return map


func corner(x: int, y: int) -> Vector2:
    return Vector2(x, y) * CELL + Vector2(
        sin(x * 1.3 + y * 2.6) * 2.1,
        cos(x * 2.2 + y * 1.6) * 1.5
    )


func build_chart() -> void:
    var overlay := CanvasLayer.new()
    add_child(overlay)

    var panel := ColorRect.new()
    panel.position = Vector2(20, 20)
    panel.size = Vector2(360, 105)
    panel.color = Color("#172524")
    overlay.add_child(panel)

    var label := Label.new()
    label.position = Vector2(12, 8)
    label.text = "3,500 synthetic provinces · 120 chart points"
    panel.add_child(label)

    chart.width = 2.0
    chart.antialiased = true
    chart.default_color = Color("#c9db9a")
    chart.position = Vector2(12, 35)
    panel.add_child(chart)


func _process(_delta: float) -> void:
    var phase := frame * 0.012
    var center := Vector2(COLUMNS, ROWS) * CELL * 0.5
    camera.position = center + Vector2(sin(phase) * 100, cos(phase) * 85)
    camera.zoom = Vector2.ONE * (1.05 + sin(phase * 0.8) * 0.2)

    var points := PackedVector2Array()
    points.resize(CHART_POINTS)
    for index in range(CHART_POINTS):
        var x := index / float(CHART_POINTS - 1)
        var y := sin(x * 11.0 + phase) * 12.0 + cos(x * 32.0 + phase) * 7.0
        points[index] = Vector2(x * 330.0, 30.0 + y)
    chart.points = points
    frame += 1

    if not measure:
        return

    var now := Time.get_ticks_usec()
    if frame > WARMUP_FRAMES:
        frame_times.append((now - previous_frame_us) / 1000.0)
    previous_frame_us = now

    if frame_times.size() == MEASURED_FRAMES:
        frame_times.sort()
        var midpoint := MEASURED_FRAMES >> 1
        var median := (frame_times[midpoint - 1] + frame_times[midpoint]) / 2.0
        var p95 := frame_times[int(ceil(MEASURED_FRAMES * 0.95)) - 1]
        print("Rendering spike · %s · 3500 provinces + 120 chart points · %s frames · median %.2f ms · p95 %.2f ms" %
            [RenderingServer.get_video_adapter_name(), MEASURED_FRAMES, median, p95])
        get_tree().quit()

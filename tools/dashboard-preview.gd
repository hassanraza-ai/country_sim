extends SceneTree


func _initialize() -> void:
    call_deferred("_capture")


func _capture() -> void:
    var args := OS.get_cmdline_user_args()
    if args.size() != 1:
        push_error("Pass one PNG output path after --.")
        quit(1)
        return

    var dashboard: Control = load("res://Dashboard.tscn").instantiate()
    root.add_child(dashboard)
    var policy: OptionButton = dashboard.get_node("%TaxPolicy")
    var tariff: OptionButton = dashboard.get_node("%TariffPolicy")
    var end_month: Button = dashboard.get_node("%EndMonth")
    policy.select(0)
    tariff.select(1)
    end_month.pressed.emit()

    await process_frame
    await RenderingServer.frame_post_draw
    var screenshot := root.get_texture().get_image()
    if screenshot.save_png(args[0]) != OK:
        push_error("The dashboard screenshot could not be saved.")
        quit(1)
        return
    quit()

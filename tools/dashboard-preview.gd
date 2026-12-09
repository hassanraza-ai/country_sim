extends SceneTree


func _initialize() -> void:
    call_deferred("_capture")


func _capture() -> void:
    var args := OS.get_cmdline_user_args()
    if args.size() != 1 and (args.size() != 2 or args[1] != "metrics"):
        push_error("Pass a PNG output path after --, optionally followed by metrics.")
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

    if args.size() == 2:
        var conflict: OptionButton = dashboard.get_node("%ConflictOrder")
        for month in range(1, 6):
            policy.select(month % 3)
            tariff.select(month % 3)
            if month == 3:
                conflict.select(1)
            end_month.pressed.emit()
        (dashboard.get_node("%BudgetMetrics") as Button).pressed.emit()
        var metrics: Control = dashboard.get_node("%Why")
        var months: OptionButton = metrics.get_node("%MonthPicker")
        months.select(3)
        months.item_selected.emit(3)

    await process_frame
    await process_frame
    await RenderingServer.frame_post_draw
    var screenshot := root.get_texture().get_image()
    if screenshot.save_png(args[0]) != OK:
        push_error("The dashboard screenshot could not be saved.")
        quit(1)
        return
    quit()

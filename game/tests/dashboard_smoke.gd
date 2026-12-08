extends SceneTree


func _initialize() -> void:
    call_deferred("_run")


func _run() -> void:
    var dashboard: Control = load("res://Dashboard.tscn").instantiate()
    root.add_child(dashboard)

    var overview: Label = dashboard.get_node("%Overview")
    var report: Label = dashboard.get_node("%Report")
    var policy: OptionButton = dashboard.get_node("%TaxPolicy")
    var end_month: Button = dashboard.get_node("%EndMonth")
    var restart: Button = dashboard.get_node("%Restart")
    var opening_overview := overview.text

    if not "Month 1 of 12" in opening_overview:
        fail("The dashboard did not show the opening month.")
        return

    policy.select(0)
    end_month.pressed.emit()
    if not ("Month 2 of 12" in overview.text and "Income tax 16" in report.text):
        fail("The dashboard did not resolve January with tax relief.")
        return

    for month in range(11):
        end_month.pressed.emit()
    if not (end_month.disabled and policy.disabled and "Campaign complete" in overview.text):
        fail("The campaign did not stop after twelve months.")
        return

    restart.pressed.emit()
    if end_month.disabled or policy.disabled or overview.text != opening_overview:
        fail("Restart did not restore the opening campaign.")
        return

    print("Dashboard smoke test passed.")
    quit(0)


func fail(message: String) -> void:
    push_error(message)
    quit(1)

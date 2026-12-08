extends Node


func _ready() -> void:
    call_deferred("_run")


func _run() -> void:
    var dashboard: Control = load("res://Dashboard.tscn").instantiate()
    add_child(dashboard)

    var overview: Label = dashboard.get_node("%Overview")
    var report: Label = dashboard.get_node("%Report")
    var policy: OptionButton = dashboard.get_node("%TaxPolicy")
    var end_month: Button = dashboard.get_node("%EndMonth")
    var restart: Button = dashboard.get_node("%Restart")
    var save: Button = dashboard.get_node("%Save")
    var load_save: Button = dashboard.get_node("%Load")
    var status: Label = dashboard.get_node("%SaveStatus")
    var economy: Label = dashboard.get_node("%EconomyDetails")
    var trade: Label = dashboard.get_node("%TradeDetails")
    var tariff: OptionButton = dashboard.get_node("%TariffPolicy")
    var provinces: Label = dashboard.get_node("%ProvinceDetails")
    var opening_provinces := provinces.text
    var opening_overview := overview.text

    if not ("Harbor District" in opening_provinces and "River Plain" in opening_provinces):
        fail("The dashboard did not show the player's provinces.")
        return

    if not "Month 1 of 12" in opening_overview:
        fail("The dashboard did not show the opening month.")
        return

    policy.select(0)
    tariff.select(2)
    end_month.pressed.emit()
    if not ("Month 2 of 12" in overview.text and "Income tax 16" in report.text):
        fail("The dashboard did not resolve January with tax relief.")
        return

    if not ("Unemployment" in economy.text and "Utilities" in economy.text):
        fail("The dashboard did not show jobs and sector output.")
        return

    var politics: Label = dashboard.get_node("%PoliticsDetails")
    if not ("Government approval" in politics.text and "Farming households" in politics.text):
        fail("The dashboard did not show group approval.")
        return

    if not ("Import tariff 15" in trade.text and "Northshore" in trade.text and "Eastmark" in trade.text):
        fail("The dashboard did not show the selected tariff and bilateral trade.")
        return

    var january_trade := trade.text
    var february_economy := economy.text
    var february_overview := overview.text
    var january_report := report.text
    policy.select(2)
    tariff.select(1)
    save.pressed.emit()
    if status.text != "Campaign saved.":
        fail("The dashboard could not save February.")
        return

    end_month.pressed.emit()
    var march_overview := overview.text
    var february_report := report.text
    var february_trade := trade.text
    save.pressed.emit()
    if status.text != "Campaign saved.":
        fail("The dashboard could not replace its manual save.")
        return

    restart.pressed.emit()
    load_save.pressed.emit()
    if status.text != "Campaign loaded." or overview.text != march_overview or provinces.text != opening_provinces:
        fail("The dashboard could not load its latest save after restarting.")
        return

    var damaged := FileAccess.open("user://harbor-recovery.svrn", FileAccess.WRITE)
    if damaged == null:
        fail("The test could not simulate a damaged save.")
        return
    damaged.store_string("damaged save")
    damaged.close()
    load_save.pressed.emit()
    if status.text != "Loaded the previous save." or overview.text != february_overview:
        fail("The dashboard did not recover the previous save.")
        return
    if report.text != january_report or economy.text != february_economy or policy.selected != 2 or trade.text != january_trade or tariff.selected != 1:
        fail("The recovered campaign did not restore the report and the queued policy.")
        return

    end_month.pressed.emit()
    if overview.text != march_overview or report.text != february_report or trade.text != february_trade:
        fail("The recovered campaign diverged on its next month.")
        return

    for month in range(10):
        end_month.pressed.emit()
    if not (end_month.disabled and policy.disabled and tariff.disabled and "Campaign complete" in overview.text):
        fail("The campaign did not stop after twelve months.")
        return

    if not ("Election" in overview.text and "Legislative election" in report.text and "Harbor Civic Party" in report.text):
        fail("The dashboard did not publish the election outcome.")
        return

    restart.pressed.emit()
    if end_month.disabled or policy.disabled or overview.text != opening_overview:
        fail("Restart did not restore the opening campaign.")
        return

    print("Dashboard smoke test passed.")
    get_tree().quit(0)


func fail(message: String) -> void:
    push_error(message)
    get_tree().quit(1)

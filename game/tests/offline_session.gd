extends Node

const TURN_COUNT := 12
const SESSION_SECONDS := 45 * 60


func _ready() -> void:
    call_deferred("_run")


func _run() -> void:
    var seconds := 0 if "--quick-offline-check" in OS.get_cmdline_user_args() else SESSION_SECONDS
    var dashboard: Control = load("res://Dashboard.tscn").instantiate()
    add_child(dashboard)
    (dashboard.get_node("%Tutorial") as Control).hide()
    (dashboard.get_node("%SavePanel") as Control).hide()
    var screens: TabContainer = dashboard.get_node("%Screens")
    var overview: Label = dashboard.get_node("%Overview")
    var report: Label = dashboard.get_node("%Report")
    var tax: OptionButton = dashboard.get_node("%TaxPolicy")
    var end_month: Button = dashboard.get_node("%EndMonth")
    var conflict: Label = dashboard.get_node("%ConflictDetails")
    var order: OptionButton = dashboard.get_node("%ConflictOrder")
    var vote: Control = dashboard.get_node("%Vote")
    var timings: Array[float] = []
    await get_tree().process_frame

    var started := Time.get_ticks_usec()
    print("Offline campaign started. Target duration %d seconds." % seconds)
    for turn in range(TURN_COUNT):
        var deadline := started + int(float(seconds) * (turn + 1) / TURN_COUNT * 1000000.0)
        while Time.get_ticks_usec() < deadline:
            var remaining := float(deadline - Time.get_ticks_usec()) / 1000000.0
            await get_tree().create_timer(maxf(remaining, 0.0)).timeout

        if not "Month %d of 12" % (turn + 1) in overview.text:
            fail("The month changed while waiting for the next decision.")
            return

        match turn:
            0:
                screens.current_tab = 3
                tax.select(0)
            1:
                screens.current_tab = 4
                var event_picker: OptionButton = dashboard.get_node("%EventPicker")
                if not event_picker.text.contains("Export orders return"):
                    fail("January did not deliver the port briefing.")
                    return
                (dashboard.get_node("%OpenEvent") as Button).pressed.emit()
                (dashboard.get_node("%EventChoice") as OptionButton).select(1)
                (dashboard.get_node("%QueueEvent") as Button).pressed.emit()
            3:
                screens.current_tab = 3
                order.select(1)
            4:
                screens.current_tab = 3
                order.select(2)
            8:
                screens.current_tab = 1
            9:
                var outreach: OptionButton = vote.get_node("%CampaignAction")
                outreach.select(outreach.get_item_index(2))
                outreach.item_selected.emit(outreach.selected)

        end_month.pressed.emit()
        var outcome: Array = await Signal(dashboard, &"TurnFinished")
        if not outcome[0]:
            fail("The requested month did not resolve.")
            return
        timings.append(outcome[1])
        await get_tree().process_frame
        print("Offline turn %02d resolved in %.2f ms." % [turn + 1, timings.back()])

        match turn:
            0:
                if not "Income tax 16" in report.text:
                    fail("January did not settle the chosen tax rate.")
                    return
            2:
                var paper: Label = dashboard.get_node("%Newspaper")
                if not "Port clears delayed shipments" in paper.text:
                    fail("The delayed port outcome did not reach the Herald.")
                    return
            3:
                if not "Supply delivered 120 / 120" in conflict.text:
                    fail("West Ridge did not receive funded supplies.")
                    return
            4:
                if not "Mutual withdrawal" in conflict.text:
                    fail("The West Ridge settlement did not resolve.")
                    return
                var settled := overview.text
                (dashboard.get_node("%Restart") as Button).pressed.emit()
                (dashboard.get_node("%OpenSaves") as Button).pressed.emit()
                var panel: Control = dashboard.get_node("%SavePanel")
                (panel.get_node("%LoadSelected") as Button).pressed.emit()
                if overview.text != settled or not "Mutual withdrawal" in conflict.text:
                    fail("The post-turn autosave did not restore the settled dispute.")
                    return

    var seats: Label = vote.get_node("%SeatResults")
    var picker: OptionButton = vote.get_node("%Agreement")
    var confirm: Button = vote.get_node("%ConfirmGovernment")
    if not ("Handover pending" in overview.text and "Reform Alliance" in seats.text and end_month.disabled):
        fail("The campaign did not reach the December election.")
        return
    var agreement := picker.get_item_index(1)
    if agreement < 0:
        agreement = picker.get_item_index(0)
    picker.select(agreement)
    picker.item_selected.emit(agreement)
    if confirm.disabled:
        fail("The election did not provide a valid government option.")
        return
    confirm.pressed.emit()
    if not "Campaign complete" in overview.text:
        fail("The election handover did not settle.")
        return

    var elapsed := float(Time.get_ticks_usec() - started) / 1000000.0
    if elapsed < seconds:
        fail("The offline session finished before its required duration.")
        return
    timings.sort()
    var p95 := timings[ceili(timings.size() * 0.95) - 1]
    print("Offline campaign passed. Elapsed %.2f s, %d turns, p95 %.2f ms, maximum %.2f ms, West Ridge settled, government confirmed." %
        [elapsed, timings.size(), p95, timings.back()])
    get_tree().quit(0)


func fail(message: String) -> void:
    push_error("Offline campaign failed. " + message)
    get_tree().quit(1)

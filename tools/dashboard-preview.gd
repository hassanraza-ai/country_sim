extends SceneTree


func _initialize() -> void:
    call_deferred("_capture")


func _capture() -> void:
    var args := OS.get_cmdline_user_args()
    if args.size() != 1 and (args.size() != 2 or args[1] not in ["metrics", "event", "election", "diplomacy", "guide", "tutorial", "saves", "resources"]):
        push_error("Pass a PNG output path after --, optionally followed by metrics, event, election, diplomacy, guide, tutorial, saves, or resources.")
        quit(1)
        return

    var dashboard: Control = load("res://Dashboard.tscn").instantiate()
    root.add_child(dashboard)
    var policy: OptionButton = dashboard.get_node("%TaxPolicy")
    var tariff: OptionButton = dashboard.get_node("%TariffPolicy")
    var end_month: Button = dashboard.get_node("%EndMonth")
    var tutorial: Control = dashboard.get_node("%Tutorial")
    tutorial.hide()
    (dashboard.get_node("%SavePanel") as Control).hide()
    if args.size() == 2 and args[1] == "diplomacy":
        var foreign: Control = dashboard.get_node("%Foreign")
        (foreign.get_node("%QueueDiplomacy") as Button).pressed.emit()
    policy.select(0)
    tariff.select(1)
    end_month.pressed.emit()
    await Signal(dashboard, &"TurnFinished")

    if args.size() == 2 and args[1] == "metrics":
        var conflict: OptionButton = dashboard.get_node("%ConflictOrder")
        for month in range(1, 6):
            policy.select(month % 3)
            tariff.select(month % 3)
            if month == 3:
                conflict.select(1)
            end_month.pressed.emit()
            await Signal(dashboard, &"TurnFinished")
        (dashboard.get_node("%BudgetMetrics") as Button).pressed.emit()
        var metrics: Control = dashboard.get_node("%Why")
        var months: OptionButton = metrics.get_node("%MonthPicker")
        months.select(3)
        months.item_selected.emit(3)

    if args.size() == 2 and args[1] == "event":
        end_month.pressed.emit()
        await Signal(dashboard, &"TurnFinished")
        (dashboard.get_node("%Screens") as TabContainer).current_tab = 4
        var picker: OptionButton = dashboard.get_node("%EventPicker")
        for index in range(picker.item_count):
            if picker.get_item_text(index) == "Council weighs two repair contracts":
                picker.select(index)
                break
        (dashboard.get_node("%OpenEvent") as Button).pressed.emit()
        var choice: OptionButton = dashboard.get_node("%EventChoice")
        choice.select(1)
        choice.item_selected.emit(1)

    if args.size() == 2 and args[1] == "election":
        for month in range(1, 12):
            end_month.pressed.emit()
            await Signal(dashboard, &"TurnFinished")
        var vote: Control = dashboard.get_node("%Vote")
        var agreement: OptionButton = vote.get_node("%Agreement")
        var partner := maxi(0, agreement.get_item_index(1))
        agreement.select(partner)
        agreement.item_selected.emit(partner)

    if args.size() == 2 and args[1] == "diplomacy":
        var foreign: Control = dashboard.get_node("%Foreign")
        var tabs: TabContainer = dashboard.get_node("%Screens")
        tabs.current_tab = tabs.get_tab_idx_from_control(foreign)
        var action: OptionButton = foreign.get_node("%DiplomaticAction")
        action.select(action.get_item_index(2))
        action.item_selected.emit(action.selected)
        var agreement: OptionButton = foreign.get_node("%ProposedAgreement")
        agreement.select(agreement.get_item_index(1))
        agreement.item_selected.emit(agreement.selected)

    if args.size() == 2 and args[1] == "guide":
        (dashboard.get_node("%OpenGuide") as Button).pressed.emit()
        var guide: Control = dashboard.get_node("%GuidePanel")
        (guide.get_node("%GuidePages") as TabContainer).current_tab = 1

    if args.size() == 2 and args[1] == "tutorial":
        (dashboard.get_node("%OpenTutorial") as Button).pressed.emit()
        (tutorial.get_node("%TutorialContinue") as Button).pressed.emit()

    if args.size() == 2 and args[1] == "saves":
        (dashboard.get_node("%OpenSaves") as Button).pressed.emit()

    if args.size() == 2 and args[1] == "resources":
        (dashboard.get_node("%NewCampaign") as Button).pressed.emit()
        var setup: Control = dashboard.get_node("%CampaignSetup")
        var scenario: OptionButton = setup.get_node("%CampaignScenario")
        scenario.select(scenario.get_item_index(2))
        scenario.item_selected.emit(scenario.selected)
        (setup.get_node("%StartCampaign") as Button).pressed.emit()
        tutorial.hide()
        var map_mode: OptionButton = dashboard.get_node("%MapMode")
        map_mode.select(map_mode.get_item_index(3))
        map_mode.item_selected.emit(map_mode.selected)
        var provinces: OptionButton = dashboard.get_node("%ProvincePicker")
        provinces.select(provinces.get_item_index(109))
        provinces.item_selected.emit(provinces.selected)

    await process_frame
    await process_frame
    await RenderingServer.frame_post_draw
    var screenshot := root.get_texture().get_image()
    if screenshot.save_png(args[0]) != OK:
        push_error("The dashboard screenshot could not be saved.")
        quit(1)
        return
    quit()

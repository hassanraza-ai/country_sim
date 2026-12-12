extends Node

const ANDROID_RELAUNCH_MARKER := "user://dashboard-smoke-reopen"

var turn_times: Array[float] = []
var worker_times: Array[float] = []
var simulation_times: Array[float] = []
var publication_times: Array[float] = []
var use_android_taps := false
var checking_android_resume := false
var android_paused := false
var android_resumed := false


func _ready() -> void:
    call_deferred("_run")


func _notification(what: int) -> void:
    if not checking_android_resume:
        return
    if what == NOTIFICATION_APPLICATION_PAUSED:
        android_paused = true
        print("Android campaign paused.")
    elif what == NOTIFICATION_APPLICATION_RESUMED and android_paused:
        android_resumed = true


func _run() -> void:
    TranslationServer.set_locale("en")
    use_android_taps = ProjectSettings.get_setting("application/config/android_touch_check", false)
    var dashboard: Control = load("res://Dashboard.tscn").instantiate()
    add_child(dashboard)
    await get_tree().process_frame
    await get_tree().process_frame

    if OS.get_name() == "Android" and FileAccess.file_exists(ANDROID_RELAUNCH_MARKER):
        var panel: Control = dashboard.get_node("%SavePanel")
        if not verify_overlay_layout(panel, "%LoadSelected"):
            return
        if use_android_taps and not await save_profile_screenshot("recovery"):
            return
        if await load_handover(dashboard, panel, true):
            print("Dashboard process restart restored the handover.")
            get_tree().quit(0)
        return

    if not verify_overlay_layout(dashboard.get_node("%Tutorial"), "%TutorialContinue"):
        return
    if not verify_control_names(dashboard):
        return
    if not await verify_reading_size(dashboard):
        return
    if not await verify_tutorial(dashboard):
        return
    if not await verify_cabinet(dashboard):
        return
    if not await verify_diplomatic_booking(dashboard):
        return
    if not await verify_campaign_setup(dashboard):
        return
    if not await verify_back_navigation(dashboard):
        return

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
    var province_picker: OptionButton = dashboard.get_node("%ProvincePicker")
    var country_picker: OptionButton = dashboard.get_node("%CountryPicker")
    var country_details: Label = dashboard.get_node("%CountryDetails")
    var opening_overview := overview.text
    var policy_governance: Label = dashboard.get_node("%PolicyGovernance")
    if not ("8 of 30 available" in policy_governance.text and "0 of 7 committed" in policy_governance.text):
        fail("The opening campaign did not show both government resources.")
        return

    var screens: TabContainer = dashboard.get_node("%Screens")
    var map_mode: OptionButton = dashboard.get_node("%MapMode")
    var map_legend: Label = dashboard.get_node("%MapLegend")
    var province_map: Control = dashboard.get_node("%ProvinceMap")
    var metrics: Control = dashboard.get_node("%Why")
    var metric_picker: OptionButton = metrics.get_node("%MetricPicker")
    var month_picker: OptionButton = metrics.get_node("%MonthPicker")
    var metric_value: Label = metrics.get_node("%MetricValue")
    var metric_contributors: Label = metrics.get_node("%ContributorNames")
    var metric_provenance: Label = metrics.get_node("%MetricProvenance")
    var opening_output := metric_value.text
    if not verify_screen_menu(dashboard, screens):
        return
    await get_tree().process_frame
    await get_tree().process_frame
    if not await verify_opening_controls(dashboard):
        return
    policy.add_item("Unavailable tax policy", 99)
    policy.select(policy.item_count - 1)
    end_month.pressed.emit()
    var rejection_result: Array = await Signal(dashboard, &"TurnFinished")
    var rejection: Label = dashboard.get_node("%CheckpointNotice")
    policy.select(1)
    policy.remove_item(policy.item_count - 1)
    if rejection_result[0] or not rejection.visible or not "queued decision is unavailable" in rejection.text or overview.text != opening_overview:
        fail("An unavailable decision advanced the dashboard or lacked a recovery message.")
        return
    if screens.current_tab != 0 or map_mode.item_count != 4:
        fail("The opening map did not expose its four modes.")
        return
    for mode in [1, 2, 3, 0]:
        map_mode.select(mode)
        map_mode.item_selected.emit(mode)
        if not ["Political", "Population", "Terrain", "Resources"][mode] in map_legend.text:
            fail("Changing the map mode did not update the legend.")
            return

    if province_picker.item_count != 12 or country_picker.item_count != 21:
        fail("The dashboard did not show twelve provinces and twenty AI countries.")
        return
    if not ("Mira Venn" in country_details.text and "World Development Indicators" in country_details.text
            and "Detailed simulation · Provinces, sectors, budget, and politics" in country_details.text):
        fail("The Lydora dossier is missing a fictional leader or source attribution.")
        return

    for id in range(101, 113):
        var center: Vector2 = province_map.call("ProvinceCenter", id)
        if province_map.call("ProvinceAt", center) != id:
            fail("A province polygon could not be hit-tested.")
            return

    if not check_map_navigation(dashboard, province_map, provinces):
        return

    var center: Vector2 = province_map.call("ProvinceCenter", 112)
    var position := province_map.get_global_transform_with_canvas() * center
    if not await click_at(position, "province", func() -> bool: return "Cedar Basin" in provinces.text):
        return
    if OS.get_name() == "Android" and not await verify_map_selection_redraw(province_map, 112):
        return
    if use_android_taps and not await save_profile_screenshot("map"):
        return
    var opening_provinces := provinces.text
    if not "Cedar Basin" in opening_provinces:
        fail("Selecting the last province did not show its details.")
        return

    country_picker.select(1)
    country_picker.item_selected.emit(1)
    var opening_ai := country_details.text
    if not ("Northshore" in opening_ai and "Economic priority · Economic growth" in opening_ai and "AI policy" in opening_ai
            and "National economy and bilateral relations · Opening estimates" in opening_ai):
        fail("Selecting an AI country did not show its economy.")
        return

    if not "Month 1 of 12" in opening_overview:
        fail("The dashboard did not show the opening month.")
        return

    (dashboard.get_node("%OpenGuide") as Button).pressed.emit()
    var guide: Control = dashboard.get_node("%GuidePanel")
    var guide_pages: TabContainer = guide.get_node("%GuidePages")
    var hints: OptionButton = guide.get_node("%HintPicker")
    var people: OptionButton = guide.get_node("%PersonPicker")
    var portraits: TextureRect = guide.get_node("%CharacterPortrait")
    var glossary: OptionButton = guide.get_node("%TermPicker")
    var query: LineEdit = guide.get_node("%GlossaryQuery")
    var term: Label = guide.get_node("%GlossaryDefinition")
    if not guide.visible or hints.item_count != 20 or hints.text != "Start with the monthly accounts" or people.item_count != 10:
        fail("The guide did not show the contextual opening advice and ten characters.")
        return
    guide_pages.current_tab = 1
    for index in range(people.item_count):
        people.select(index)
        people.item_selected.emit(index)
        if portraits.texture == null or portraits.texture.get_width() < 200:
            fail("A character portrait was unavailable in the game package.")
            return
    guide_pages.current_tab = 2
    if glossary.item_count != 59:
        fail("The glossary did not contain the expected fiscal and economy terms.")
        return
    query.text = "real wages"
    query.text_changed.emit(query.text)
    if glossary.item_count != 1 or glossary.text != "Real wages" or not "consumer prices" in term.text:
        fail("The glossary did not explain real wages.")
        return
    query.text = "tax compliance"
    query.text_changed.emit(query.text)
    if glossary.item_count != 1 or glossary.text != "Tax compliance" or not "assessed income tax" in term.text:
        fail("The glossary did not define tax compliance.")
        return
    query.text = "caretaker"
    query.text_changed.emit(query.text)
    if glossary.item_count != 1 or glossary.text != "Caretaker government" or not "government" in term.text:
        fail("The glossary did not filter to the requested term.")
        return
    (guide.get_node("%CloseGuide") as Button).pressed.emit()

    (dashboard.get_node("%BudgetMetrics") as Button).pressed.emit()
    if metric_picker.item_count != 10 or metric_picker.text != "Budget balance" or not month_picker.disabled:
        fail("The opening budget explanation did not indicate that results are pending.")
        return
    (dashboard.get_node("%NationMetrics") as Button).pressed.emit()

    var foreign: Control = dashboard.get_node("%Foreign")
    var diplomatic_action: OptionButton = foreign.get_node("%DiplomaticAction")
    var treaty: OptionButton = foreign.get_node("%ProposedAgreement")
    var diplomatic_queue: Label = foreign.get_node("%DiplomacyQueue")
    var diplomatic_relations: Label = foreign.get_node("%BilateralRelations")
    var agreements: Label = foreign.get_node("%SignedAgreements")
    var diplomatic_preview: Label = foreign.get_node("%DiplomaticPreview")
    var queue_order: Button = foreign.get_node("%QueueDiplomacy")
    screens.current_tab = screens.get_tab_idx_from_control(foreign)
    await get_tree().process_frame
    if not foreign.is_visible_in_tree() or diplomatic_action.item_count != 5 or treaty.item_count != 5:
        fail("Diplomacy did not list the five actions and four agreements.")
        return
    queue_order.pressed.emit()
    if not "Northshore · State visit" in diplomatic_queue.text:
        fail("The state visit did not queue for the next turn.")
        return

    policy.select(0)
    tariff.select(2)
    await resolve_turn(end_month, true)
    if not ("Relation +33" in diplomatic_relations.text and "Trust 42" in diplomatic_relations.text):
        fail("The visit did not improve bilateral relations and trust.")
        return
    if country_details.text == opening_ai or province_picker.selected != 11 or country_picker.selected != 1:
        fail("The AI economy did not advance or the province selection changed.")
        return

    if not ("start of the month" in country_details.text and "Before shocks" in country_details.text
            and "Estimates for January 2025" in country_details.text):
        fail("The foreign dossier did not explain the settled AI policy and its effects.")
        return

    if not ("Month 2 of 12" in overview.text and "Income tax 16" in report.text):
        fail("The dashboard did not resolve January with tax relief.")
        return

    var latest_report: Button = dashboard.get_node("%LatestReport")
    if not latest_report.visible or latest_report.text != "January report":
        fail("Settling January did not expose a link to its outcomes.")
        return
    latest_report.pressed.emit()
    await get_tree().process_frame
    if not report.is_visible_in_tree():
        fail("The January report link did not open the monthly report.")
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

    if not ("of import value" in trade.text and "Unmet domestic demand" in trade.text
            and "Utilities  Imports" in trade.text and "of demand" in trade.text):
        fail("The trade report did not explain partner exposure and sector shortages.")
        return

    screens.current_tab = 2
    await get_tree().process_frame
    var budget: Label = dashboard.get_node("%BudgetSummary")
    if not budget.is_visible_in_tree() or not ("Total revenue" in budget.text and "Budget balance" in budget.text):
        fail("The budget screen did not show the January accounts.")
        return
    var spending_preview: Label = dashboard.get_node("%SpendingPreview")
    (dashboard.get_node("%PreviewSpending") as Button).pressed.emit()
    if not spending_preview.is_visible_in_tree() or not ("February budget forecast" in spending_preview.text
            and "Expected revenue" in spending_preview.text and "Expected public debt" in spending_preview.text):
        fail("The budget did not forecast revenue, spending, and debt for the upcoming month.")
        return
    (dashboard.get_node("%BudgetMetrics") as Button).pressed.emit()
    await get_tree().process_frame
    if not metrics.is_visible_in_tree() or metric_picker.item_count != 10 or metric_picker.text != "Budget balance":
        fail("The budget screen did not open the ten-metric explanation panel at budget balance.")
        return
    if month_picker.item_count != 1 or month_picker.text != "January 2025" or not "Income tax" in metric_contributors.text:
        fail("The budget explanation did not show the first settled month and its revenue sources.")
        return
    (dashboard.get_node("%NationMetrics") as Button).pressed.emit()
    month_picker.select(0)
    month_picker.item_selected.emit(0)
    if month_picker.item_count != 2 or metric_value.text != opening_output or month_picker.text != "Opening position":
        fail("The output chart did not allow inspecting its opening position.")
        return
    month_picker.select(1)
    month_picker.item_selected.emit(1)
    if metric_value.text == opening_output or not "Utilities" in metric_contributors.text:
        fail("The first settled output reading did not show sector contributions.")
        return
    if not ("Economy · January 2025" in metric_provenance.text and "Contributors reconcile" in metric_provenance.text):
        fail("The settled reading did not identify its owner, month, and reconciliation status.")
        return
    var january_output := metric_value.text

    screens.current_tab = 2
    await get_tree().process_frame
    (dashboard.get_node("%BudgetPolicies") as Button).pressed.emit()
    await get_tree().process_frame
    if screens.current_tab != 3 or not policy.is_visible_in_tree():
        fail("The budget screen could not navigate to the policy list.")
        return
    (dashboard.get_node("%PreviewTrade") as Button).pressed.emit()
    var trade_preview: Label = dashboard.get_node("%TradePreview")
    if not trade_preview.visible or not ("February trade forecast" in trade_preview.text
            and "Unmet domestic demand" in trade_preview.text and "Imports" in trade_preview.text):
        fail("The trade forecast omitted projected flows and shortages for the current month.")
        return
    tariff.item_selected.emit(tariff.selected)
    if trade_preview.visible:
        fail("Selecting a tariff left a stale trade forecast visible.")
        return
    var programs: OptionButton = dashboard.get_node("%ProgramPicker")
    var program_details: Label = dashboard.get_node("%ProgramDetails")
    var selectable_programs := 0
    for index in range(programs.item_count):
        if not programs.is_item_separator(index) and programs.get_item_id(index) > 0:
            selectable_programs += 1
    var repair_index := programs.get_item_index(1)
    if not programs.is_visible_in_tree() or selectable_programs != 40 or repair_index < 0:
        fail("The policy screen did not offer all forty programs.")
        return
    programs.select(repair_index)
    programs.item_selected.emit(repair_index)
    if not ("North Farms" in program_details.text and "0.41 spending" in program_details.text and "capacity" in program_details.text):
        fail("The selected program did not show its description, cost, and effect.")
        return
    var agenda: Label = dashboard.get_node("%GovernmentAgenda")
    var schedule_month: OptionButton = dashboard.get_node("%ScheduleMonth")
    var schedule_program: Button = dashboard.get_node("%ScheduleProgram")
    var cancel_schedule: Button = dashboard.get_node("%CancelScheduledProgram")
    if schedule_month.selected < 0 or not "March 2025" in schedule_month.text or schedule_program.disabled:
        fail("The selected program could not be booked for the following month.")
        return
    schedule_program.pressed.emit()
    if not ("Grain dryer repairs" in schedule_month.text and cancel_schedule.visible and programs.get_selected_id() == 0
            and agenda.visible and "March 2025 · Program · Grain dryer repairs" in agenda.text):
        fail("Booking the program did not move it to the selected future month.")
        return
    cancel_schedule.pressed.emit()
    if "Grain dryer repairs" in schedule_month.text or cancel_schedule.visible or agenda.visible:
        fail("Cancelling the booking did not clear the future month.")
        return
    programs.select(repair_index)
    programs.item_selected.emit(repair_index)

    screens.current_tab = 4
    await get_tree().process_frame
    var event_choice: OptionButton = dashboard.get_node("%EventChoice")
    var event_picker: OptionButton = dashboard.get_node("%EventPicker")
    var event_impact: Label = dashboard.get_node("%EventImpact")
    var open_event: Button = dashboard.get_node("%OpenEvent")
    var queue_event: Button = dashboard.get_node("%QueueEvent")
    var close_event: Button = dashboard.get_node("%CancelEvent")
    var modal: Control = dashboard.get_node("%DecisionOverlay")
    var newspaper: Label = dashboard.get_node("%Newspaper")
    if not open_event.is_visible_in_tree() or not "Export orders return" in newspaper.text:
        fail("January's trade event did not reach the inbox and newspaper.")
        return
    open_event.pressed.emit()
    if not modal.visible or event_choice.item_count != 3:
        fail("The inbox did not open a modal with the event choices.")
        return
    event_choice.select(1)
    queue_event.pressed.emit()
    if modal.visible:
        fail("The event modal did not close after queuing a response.")
        return
    var january_trade := trade.text
    var february_economy := economy.text
    var february_overview := overview.text
    var january_report := report.text
    policy.select(2)
    tariff.select(1)
    diplomatic_action.select(diplomatic_action.get_item_index(2))
    diplomatic_action.item_selected.emit(diplomatic_action.selected)
    treaty.select(treaty.get_item_index(1))
    treaty.item_selected.emit(treaty.selected)
    if not "Expected to take effect in March" in diplomatic_preview.text:
        fail("The summit did not preview the start of the trade agreement.")
        return
    queue_order.pressed.emit()
    if OS.get_name() == "Android" and not use_android_taps and not await verify_background_resume(dashboard):
        return
    save.pressed.emit()
    if status.text != "Campaign saved.":
        fail("The dashboard could not save February.")
        return

    await resolve_turn(end_month)
    var march_overview := overview.text
    var february_report := report.text
    var february_trade := trade.text
    var february_ai := country_details.text
    if not ("Trade agreement" in agreements.text and "Starts March" in agreements.text and
            "Diplomatic spending  0.24" in budget.text):
        fail("The summit did not ratify the deal and settle its cost.")
        return
    if not ("Grain dryer repairs" in february_report and "Policy spending  0.41" in budget.text) or programs.get_selected_id() != 0:
        fail("The funded program did not settle once in the monthly report and budget.")
        return
    save.pressed.emit()
    if status.text != "Campaign saved.":
        fail("The dashboard could not replace its manual save.")
        return

    restart.pressed.emit()
    load_save.pressed.emit()
    if status.text != "Campaign loaded." or overview.text != march_overview or provinces.text != opening_provinces or country_details.text != february_ai:
        fail("The dashboard could not load its latest save after restarting.")
        return
    if month_picker.item_count != 3 or month_picker.text != "February 2025":
        fail("Loading did not restore all the completed months in the history chart.")
        return
    month_picker.select(1)
    month_picker.item_selected.emit(1)
    if metric_value.text != january_output:
        fail("Loading changed the recorded January output.")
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
    if report.text != january_report or economy.text != february_economy or policy.selected != 2 or trade.text != january_trade or tariff.selected != 1 or programs.get_selected_id() != 1:
        fail("The recovered campaign did not restore the report and the queued policy.")
        return
    if not "Northshore · Trade agreement" in diplomatic_queue.text or treaty.get_selected_id() != 1:
        fail("Backup recovery did not restore the queued treaty proposal.")
        return

    open_event.pressed.emit()
    if not modal.visible or event_choice.selected != 1:
        fail("The recovered save did not restore the event response.")
        return
    event_choice.select(2)
    close_event.pressed.emit()

    await resolve_turn(end_month)
    if overview.text != march_overview or report.text != february_report or trade.text != february_trade:
        fail("The recovered campaign diverged on its next month.")
        return
    if not await verify_autosaves(dashboard, march_overview, february_overview, february_report, february_trade):
        return

    var conflict_order: OptionButton = dashboard.get_node("%ConflictOrder")
    var conflict: Label = dashboard.get_node("%ConflictDetails")
    var council_index := -1
    for index in range(event_picker.item_count):
        if event_picker.get_item_text(index) == "Council weighs two repair contracts":
            council_index = index
            break
    if council_index < 0:
        fail("The council repair event did not reach the inbox.")
        return
    event_picker.select(council_index)
    open_event.pressed.emit()
    event_choice.select(1)
    event_choice.item_selected.emit(1)
    if not ("0.72 spending" in event_impact.text and "follow-up briefing" in event_impact.text):
        fail("The event choice did not preview the cost and follow-up.")
        return
    queue_event.pressed.emit()
    await resolve_turn(end_month)
    if not "Port clears delayed shipments" in newspaper.text:
        fail("The scheduled port effect did not reach the newspaper.")
        return
    if not conflict_order.visible or not "West Ridge dispute" in conflict.text:
        fail("The conflict controls were not available in April.")
        return
    var seasonal_outlook: Label = dashboard.get_node("%SeasonalOutlook")
    if not seasonal_outlook.visible or not ("April" in seasonal_outlook.text and "Agriculture · capacity -6%" in seasonal_outlook.text):
        fail("The policy screen did not explain April's seasonal capacity before resolution.")
        return

    var booking_date: OptionButton = dashboard.get_node("%ConflictBookingDate")
    var book_conflict: Button = dashboard.get_node("%BookConflictOrder")
    var booking_info: Label = dashboard.get_node("%ConflictScheduleInfo")
    if not "April 1, 2025" in booking_date.text:
        fail("The West Ridge scheduler did not open on the first eligible day.")
        return
    book_conflict.pressed.emit()
    if not ("Booked · April 1 · Fund extra supplies" in booking_info.text and "3 of 7 committed" in policy_governance.text
            and "April 1, 2025 · West Ridge · Fund extra supplies" in agenda.text):
        fail("The dated supply order did not appear in the schedule and current budget.")
        return
    programs.select(repair_index)
    programs.item_selected.emit(repair_index)
    var summit_index := diplomatic_action.get_item_index(2)
    diplomatic_action.select(summit_index)
    treaty.select(0)
    diplomatic_action.item_selected.emit(summit_index)
    queue_order.pressed.emit()
    var budget_governance: Label = dashboard.get_node("%BudgetGovernance")
    if not ("9 of 7 committed" in policy_governance.text and policy_governance.text == budget_governance.text):
        fail("The policy and budget screens did not combine program, diplomacy, and supply costs.")
        return
    var april_overview := overview.text
    end_month.pressed.emit()
    var blocked: Array = await Signal(dashboard, &"TurnFinished")
    var checkpoint_notice: Label = dashboard.get_node("%CheckpointNotice")
    if blocked[0] or overview.text != april_overview or not "Administrative capacity needed 9, available 7." in checkpoint_notice.text:
        fail("An overcommitted month did not show the capacity shortfall and keep the turn open.")
        return
    (foreign.get_node("%ClearDiplomacy") as Button).pressed.emit()
    programs.select(0)
    programs.item_selected.emit(0)
    if not "3 of 7 committed" in policy_governance.text:
        fail("Revising the plan did not update its administrative capacity.")
        return
    await resolve_turn(end_month)
    if not ("30 days resolved" in conflict.text and "Supply delivered 120 / 120" in conflict.text
            and "Booked order · April 1 · Fund extra supplies · applied" in conflict.text):
        fail("The funded supply order did not resolve April as expected.")
        return
    if seasonal_outlook.visible or not "seasonal capacity -6%" in economy.text:
        fail("April's seasonal adjustment did not move from the outlook into the settled report.")
        return
    if not ("Administrative capacity · 3 used" in report.text and "0 of 7 committed" in policy_governance.text):
        fail("The monthly report did not record used capacity or reset the budget for May.")
        return
    if not "The pooled repair contract submits a change order" in newspaper.text or "Households appeal the rebate limits" in newspaper.text:
        fail("The council decision did not produce the selected follow-up branch.")
        return

    conflict_order.select(2)
    await resolve_turn(end_month)
    if conflict_order.visible or not "Mutual withdrawal" in conflict.text:
        fail("The ceasefire did not end the dispute.")
        return

    var crisis_index := -1
    for index in range(event_picker.item_count):
        if event_picker.get_item_text(index).begins_with("Crisis ·"):
            crisis_index = index
            break
    if crisis_index < 0:
        fail("The crisis director did not deliver an urgent briefing by the fifth turn.")
        return
    event_picker.select(crisis_index)
    open_event.pressed.emit()
    var crisis_portrait: TextureRect = dashboard.get_node("%EventPortrait")
    if not modal.visible or crisis_portrait.texture == null:
        fail("The crisis briefing did not show its source and portrait.")
        return
    close_event.pressed.emit()

    for month in range(4):
        await resolve_turn(end_month)
    await get_tree().process_frame
    var vote: Control = dashboard.get_node("%Vote")
    var outreach: OptionButton = vote.get_node("%CampaignAction")
    var vote_briefing: Label = vote.get_node("%VoteBriefing")
    var vote_details: Label = vote.get_node("%VoteDetails")
    var save_election: Button = vote.get_node("%SaveElection")
    if not vote.is_visible_in_tree() or outreach.item_count != 4 or not "5 campaign credits" in vote_briefing.text:
        fail("The campaign screen did not open with its actions and budget in October.")
        return
    var debate := outreach.get_item_index(2)
    outreach.select(debate)
    outreach.item_selected.emit(debate)
    if not "Projected vote shift" in vote_details.text:
        fail("The chosen campaign action did not preview its vote effects.")
        return
    var save_started := Time.get_ticks_usec()
    save_election.pressed.emit()
    var save_ms := (Time.get_ticks_usec() - save_started) / 1000.0
    restart.pressed.emit()
    load_save.pressed.emit()
    if outreach.get_selected_id() != 2 or status.text != "Campaign loaded.":
        fail("A pending campaign action did not survive a save and load.")
        return
    await resolve_turn(end_month)
    if not "4 campaign credits" in vote_briefing.text or outreach.get_selected_id() != 0:
        fail("The campaign action did not spend its credits and reset for the next month.")
        return
    for month in range(2):
        await resolve_turn(end_month)
    await get_tree().process_frame
    if not (end_month.disabled and not end_month.visible and policy.disabled and tariff.disabled and "Handover pending" in overview.text):
        fail("The campaign did not stop after twelve months.")
        return
    (dashboard.get_node("%OpenHerald") as Button).pressed.emit()
    var editions: OptionButton = guide.get_node("%IssuePicker")
    var stories: Label = guide.get_node("%HeraldStories")
    if not guide.visible or guide_pages.current_tab != 3 or editions.item_count != 12 or not "Election desk" in stories.text:
        fail("The Herald archive did not publish the monthly issues and election story.")
        return
    editions.select(11)
    editions.item_selected.emit(11)
    if not "Treasury bulletin" in stories.text or not "Export orders return" in stories.text:
        fail("An earlier Herald issue did not retain its formatted stories.")
        return
    (guide.get_node("%CloseGuide") as Button).pressed.emit()

    if not ("Election" in overview.text and "Legislative election" in report.text and "Harbor Civic Party" in report.text):
        fail("The dashboard did not publish the election outcome.")
        return
    if month_picker.item_count != 13 or month_picker.text != "December 2025":
        fail("The completed campaign did not retain twelve months and the opening value.")
        return
    var agreement: OptionButton = vote.get_node("%Agreement")
    var confirm_government: Button = vote.get_node("%ConfirmGovernment")
    var seats: Label = vote.get_node("%SeatResults")
    var handover: Label = vote.get_node("%Handover")
    var partner := agreement.get_item_index(1)
    if not vote.is_visible_in_tree() or partner < 0 or not "Reform Alliance" in seats.text:
        fail("The election screen did not show seat totals and the Reform coalition option.")
        return
    agreement.select(partner)
    agreement.item_selected.emit(partner)
    if confirm_government.disabled or not "quarterly review" in vote_details.text:
        fail("The coalition proposal did not identify its commitment.")
        return
    confirm_government.pressed.emit()
    var legacy_report: Label = vote.get_node("%LegacyReport")
    if confirm_government.visible or not ("Campaign complete" in overview.text and "January 2026" in handover.text
            and "Objectives reached" in handover.text and "Form the next government as the incumbent party · Reached" in handover.text):
        fail("Confirming the coalition did not complete the handover.")
        return
    if not (legacy_report.visible and "Legacy Report" in legacy_report.text and "Freedom" in legacy_report.text
            and "Votes represented" in legacy_report.text and "Sustainability" in legacy_report.text):
        fail("The completed campaign did not explain its Legacy Score.")
        return
    var final_legacy := legacy_report.text
    save_election.pressed.emit()
    var final_save := FileAccess.open("user://harbor-recovery.svrn", FileAccess.READ)
    if final_save == null or final_save.get_length() == 0:
        fail("The completed campaign did not produce a measurable save.")
        return
    var save_bytes := final_save.get_length()
    final_save.close()
    var replay_hash := FileAccess.get_sha256("user://harbor-recovery.svrn")
    if replay_hash.length() != 64:
        fail("The completed campaign save did not produce a SHA-256 digest.")
        return
    restart.pressed.emit()
    var load_started := Time.get_ticks_usec()
    load_save.pressed.emit()
    var load_ms := (Time.get_ticks_usec() - load_started) / 1000.0
    await get_tree().process_frame
    var screen_menu: MenuButton = dashboard.get_node("%OpenScreens")
    screen_menu.about_to_popup.emit()
    var election_tab := screens.get_tab_idx_from_control(vote)
    if screen_menu.get_popup().get_item_index(election_tab) < 0:
        fail("The screen menu did not make the election available after the final month.")
        return
    if not vote.is_visible_in_tree() or not handover.is_visible_in_tree() or not "Harbor Civic Party and Reform Alliance" in handover.text:
        fail("Loading did not restore the government that took office.")
        return
    if legacy_report.text != final_legacy:
        fail("Loading the handover did not reproduce the Legacy Report.")
        return
    country_picker.select(0)
    country_picker.item_selected.emit(0)
    if not "Harbor Civic Party governs with Reform Alliance" in country_details.text:
        fail("The country dossier did not reflect the confirmed coalition.")
        return

    if use_android_taps:
        await measure_playable_views(dashboard, screens, metrics, month_picker)

    restart.pressed.emit()
    if end_month.disabled or policy.disabled or overview.text != opening_overview:
        fail("Restart did not restore the opening campaign.")
        return
    if month_picker.item_count != 1 or metric_value.text != opening_output:
        fail("Restart did not reset the metric history.")
        return

    if not await verify_saved_handover_and_legacy():
        return

    if not use_android_taps and not load("res://tests/SavePayloadCheck.cs").new().call("Run"):
        fail("The synthetic save round trip did not verify its payload.")
        return

    if OS.get_name() == "Android":
        var marker := FileAccess.open(ANDROID_RELAUNCH_MARKER, FileAccess.WRITE)
        if marker == null:
            fail("The fixture could not prepare its Android process restart check.")
            return
        marker.close()
    var slowest_turn := turn_times.find(turn_times.max())
    var elapsed_ms := turn_times[slowest_turn]
    var checkpoint_ms := worker_times[slowest_turn] - simulation_times[slowest_turn]
    var outside_worker_ms := elapsed_ms - worker_times[slowest_turn]
    print("Dashboard performance: %d turns; slowest %.2f ms; completed save %d bytes." %
        [turn_times.size(), elapsed_ms, save_bytes])
    print("Dashboard turn worker: slowest %.2f ms; simulation %.2f ms." %
        [worker_times.max(), simulation_times.max()])
    var publication_ms := publication_times[slowest_turn]
    print("Dashboard slowest turn: %.2f ms simulation; %.2f ms checkpoints and worker overhead; %.2f ms dashboard update; %.2f ms scene scheduling and other overhead." %
        [simulation_times[slowest_turn], checkpoint_ms, publication_ms, outside_worker_ms - publication_ms])
    print("Campaign snapshot performance: manual save %.2f ms; manual load %.2f ms; %d bytes." %
        [save_ms, load_ms, save_bytes])
    print("Campaign replay SHA-256: " + replay_hash)
    print("Dashboard smoke test passed.")
    get_tree().quit(0)


func resolve_turn(end_month: Button, check_feedback := false) -> void:
    var dashboard := end_month.owner
    var resolution: Control = dashboard.get_node("%TurnResolution")
    end_month.pressed.emit()
    if check_feedback:
        var status: Label = dashboard.get_node("%ResolutionStatus")
        if not resolution.visible or not "Resolving January 2025" in status.text:
            fail("The dashboard did not show the month being resolved.")
            return
        end_month.pressed.emit()
    var outcome: Array = await Signal(dashboard, &"TurnFinished")
    if not outcome[0] or resolution.visible:
        fail("The requested turn did not finish and return control to the dashboard.")
        return
    if not (outcome[1] >= outcome[2] + outcome[4] and outcome[2] >= outcome[3] and outcome[3] > 0.0 and outcome[4] > 0.0):
        fail("The dashboard did not report valid turn, worker, simulation, and dashboard update timings.")
        return
    turn_times.append(outcome[1])
    worker_times.append(outcome[2])
    simulation_times.append(outcome[3])
    publication_times.append(outcome[4])


func verify_cabinet(dashboard: Control) -> bool:
    var screens: TabContainer = dashboard.get_node("%Screens")
    var cabinet: Control = dashboard.get_node("%Cabinet")
    var portfolio: OptionButton = cabinet.get_node("%CabinetPortfolio")
    var task: OptionButton = cabinet.get_node("%MinisterialTask")
    var assign: Button = cabinet.get_node("%AssignMinisterialTask")
    var queued: Label = cabinet.get_node("%MinisterialQueue")
    var forecast: Label = cabinet.get_node("%MinisterialForecast")
    var cabinet_budget: Label = cabinet.get_node("%CabinetBudget")
    screens.current_tab = 3
    (dashboard.get_node("%OpenCabinet") as Button).pressed.emit()
    await get_tree().process_frame
    if not cabinet.is_visible_in_tree() or portfolio.item_count != 3 or not "0.30 net savings" in forecast.text:
        fail("The Cabinet screen did not expose the Finance minister's forecast.")
        return false
    assign.pressed.emit()
    portfolio.select(portfolio.get_item_index(1))
    portfolio.item_selected.emit(portfolio.selected)
    assign.pressed.emit()
    task.select(task.get_item_index(4))
    task.item_selected.emit(task.selected)
    assign.pressed.emit()
    if not ("Audit procurement" in queued.text and "Inspect and restore grid equipment" in queued.text
            and not "Coordinate factory orders" in queued.text and "5 of 7 committed" in cabinet_budget.text
            and "+6% capacity this month" in forecast.text):
        fail("Replacing the Industry task did not update the cabinet queue and shared budget.")
        return false

    (dashboard.get_node("%Save") as Button).pressed.emit()
    (dashboard.get_node("%Restart") as Button).pressed.emit()
    (dashboard.get_node("%Load") as Button).pressed.emit()
    if not ("Audit procurement" in queued.text and "Inspect and restore grid equipment" in queued.text
            and "5 of 7 committed" in cabinet_budget.text):
        fail("Loading did not restore the ministerial orders and their commitments.")
        return false
    await resolve_turn(dashboard.get_node("%EndMonth"))
    var report: Label = dashboard.get_node("%Report")
    var accounts: Label = dashboard.get_node("%BudgetSummary")
    if not ("Audit procurement · 0.30 net savings" in report.text and "+6% capacity this month" in report.text
            and "Ministerial actions  0.08" in accounts.text and "0 of 7 committed" in cabinet_budget.text):
        fail("The ministerial results did not appear in the report and accounts or reset for the next month.")
        return false
    (dashboard.get_node("%Restart") as Button).pressed.emit()
    return true


func verify_campaign_setup(dashboard: Control) -> bool:
    var setup: Control = dashboard.get_node("%CampaignSetup")
    var length: OptionButton = setup.get_node("%CampaignLength")
    var difficulty: OptionButton = setup.get_node("%CampaignDifficulty")
    var scenario: OptionButton = setup.get_node("%CampaignScenario")
    var details: Label = setup.get_node("%CampaignSetupDetails")
    var challenge: CheckButton = setup.get_node("%NoBorrowingChallenge")
    var start: Button = setup.get_node("%StartCampaign")
    var overview: Label = dashboard.get_node("%Overview")
    var budget: Label = dashboard.get_node("%BudgetGovernance")
    var objectives: Label = dashboard.get_node("%ScenarioObjectives")
    (dashboard.get_node("%OpenSaves") as Button).pressed.emit()
    (dashboard.get_node("%SavePanel").get_node("%CreateFromSaves") as Button).pressed.emit()
    await get_tree().process_frame
    await get_tree().process_frame
    if not verify_overlay_layout(setup, "%StartCampaign"):
        return false
    length.select(length.get_item_index(1))
    length.item_selected.emit(length.selected)
    difficulty.select(difficulty.get_item_index(2))
    difficulty.item_selected.emit(difficulty.selected)
    challenge.button_pressed = true
    if not ("vote is in June" in details.text and "30% larger demand shocks" in details.text):
        fail("Campaign setup did not explain its duration and difficulty settings.")
        return false
    start.pressed.emit()
    if setup.visible or not ("Month 1 of 6 · Hard" in overview.text and "5 of 30 available" in budget.text
            and "No Borrowing · Debt 120.00 / 120.00" in objectives.text):
        fail("The new campaign did not use the selected settings.")
        return false
    (dashboard.get_node("%Save") as Button).pressed.emit()
    (dashboard.get_node("%NewCampaign") as Button).pressed.emit()
    length.select(length.get_item_index(0))
    difficulty.select(difficulty.get_item_index(0))
    challenge.button_pressed = false
    start.pressed.emit()
    (dashboard.get_node("%Load") as Button).pressed.emit()
    if not ("Month 1 of 6 · Hard" in overview.text and "5 of 30 available" in budget.text
            and "No Borrowing" in objectives.text):
        fail("Loading did not restore the selected campaign settings.")
        return false
    (dashboard.get_node("%NewCampaign") as Button).pressed.emit()
    scenario.select(scenario.get_item_index(1))
    length.select(length.get_item_index(0))
    difficulty.select(difficulty.get_item_index(0))
    scenario.item_selected.emit(scenario.selected)
    start.pressed.emit()
    if not ("The Debt Trap" in overview.text and "Public debt  164.00" in overview.text
            and "Balanced months · 0 of 2" in objectives.text):
        fail("Changing the scenario did not update the opening debt and objectives.")
        return false
    (dashboard.get_node("%Save") as Button).pressed.emit()
    (dashboard.get_node("%NewCampaign") as Button).pressed.emit()
    scenario.select(scenario.get_item_index(0))
    start.pressed.emit()
    (dashboard.get_node("%Load") as Button).pressed.emit()
    if not "The Debt Trap" in overview.text:
        fail("Loading did not restore the selected scenario.")
        return false
    var screens: TabContainer = dashboard.get_node("%Screens")
    screens.current_tab = 2
    var tax: OptionButton = dashboard.get_node("%TaxPolicy")
    tax.select(tax.get_item_index(0))
    (dashboard.get_node("%PreviewSpending") as Button).pressed.emit()
    var budget_preview: Label = dashboard.get_node("%SpendingPreview")
    if not ("Debt service  0.66" in budget_preview.text
            and "Annual interest rate  4.80% (4.80% base + 0.00 pp premium)" in budget_preview.text
            and "Premium starts above 14%" in budget_preview.text
            and "Income tax assessed" in budget_preview.text and "Uncollected" in budget_preview.text
            and "Borrowing limit  216.00" in budget_preview.text and "Headroom" in budget_preview.text
            and "Expected primary balance (before interest)" in budget_preview.text):
        fail("The Debt Trap forecast omitted its interest, taxes, borrowing limit, or primary balance.")
        return false
    await resolve_turn(dashboard.get_node("%EndMonth"))
    var accounts: Label = dashboard.get_node("%BudgetSummary")
    if not ("Operating spending  21.10" in accounts.text and "Debt service  0.66" in accounts.text
            and "Opening debt  13.7% of annualized output" in accounts.text
            and "Compliance falls with low opening approval" in accounts.text
            and "Primary balance (before interest)" in accounts.text):
        fail("The Debt Trap accounts omitted the opening debt ratio, interest charge, or primary balance.")
        return false
    var metrics: Control = dashboard.get_node("%Why")
    var metric_picker: OptionButton = metrics.get_node("%MetricPicker")
    var interest_metric := metric_picker.get_item_index(13)
    if interest_metric < 0 or metric_picker.get_item_index(12) < 0:
        fail("The Debt Trap did not expose primary balance and interest-rate history in Why?.")
        return false
    metric_picker.select(interest_metric)
    metric_picker.item_selected.emit(interest_metric)
    if not ("4.80%" in (metrics.get_node("%MetricValue") as Label).text
            and "Base interest rate" in (metrics.get_node("%ContributorNames") as Label).text):
        fail("The Debt Trap interest-rate history did not explain the settled rate.")
        return false
    var end_month: Button = dashboard.get_node("%EndMonth")
    while not end_month.disabled and not "Debt restructuring" in accounts.text:
        tax.select(tax.get_item_index(0))
        end_month.pressed.emit()
        var outcome: Array = await Signal(dashboard, &"TurnFinished")
        if not outcome[0]:
            fail("The Debt Trap turn did not finish during the restructuring check.")
            return false
    if not ("Debt restructuring" in accounts.text and "Approval penalty 8.0 pp" in accounts.text):
        fail("The Debt Trap did not report restructuring after repeated tax relief. " + overview.text + "\n" + accounts.text)
        return false
    (dashboard.get_node("%NewCampaign") as Button).pressed.emit()
    scenario.select(scenario.get_item_index(2))
    scenario.item_selected.emit(scenario.selected)
    if not "From March, grid capacity falls" in details.text:
        fail("The Green Transition opening briefing did not explain grid stress.")
        return false
    start.pressed.emit()
    if not ("The Green Transition" in overview.text and "utility demand with domestic supply" in objectives.text
            and "Grow output outside extraction" in objectives.text):
        fail("The Green Transition did not open with its two economic objectives.")
        return false
    var outlook: Label = dashboard.get_node("%SeasonalOutlook")
    if not ("Drought outlook" in outlook.text and "January" in outlook.text and "March" in outlook.text and "Hydro capacity" in outlook.text):
        fail("The Green Transition did not show its opening three-month drought outlook.")
        return false
    var programs: OptionButton = dashboard.get_node("%ProgramPicker")
    var program_details: Label = dashboard.get_node("%ProgramDetails")
    var solar_grants := programs.get_item_index(41)
    var emissions_standard := programs.get_item_index(42)
    if solar_grants < 0 or emissions_standard < 0:
        fail("The Green Transition did not show its energy programs.")
        return false
    programs.select(solar_grants)
    programs.item_selected.emit(solar_grants)
    if not "0.30 additional installed solar capacity from next month" in program_details.text:
        fail("The solar grant did not preview the next month's capacity.")
        return false
    programs.select(emissions_standard)
    programs.item_selected.emit(emissions_standard)
    if not "0.32 units maximum thermal emissions this month" in program_details.text:
        fail("The thermal emissions standard did not preview the monthly cap.")
        return false
    (dashboard.get_node("%PreviewTrade") as Button).pressed.emit()
    var grid_forecast: Label = dashboard.get_node("%TradePreview")
    if not ("Modeled emissions" in grid_forecast.text and "Thermal emissions standard" in grid_forecast.text):
        fail("The trade forecast did not account for the selected thermal emissions standard.")
        return false
    var battery_program := programs.get_item_index(43)
    var grain_program := programs.get_item_index(44)
    if battery_program < 0 or grain_program < 0:
        fail("The Green Transition did not show its reserve programs.")
        return false
    programs.select(battery_program)
    programs.item_selected.emit(battery_program)
    if not "Stores up to 0.40 units" in program_details.text:
        fail("The battery program did not preview charging.")
        return false
    programs.select(grain_program)
    programs.item_selected.emit(grain_program)
    if not "Buys up to 1.40 units" in program_details.text:
        fail("The grain program did not preview surplus purchases.")
        return false
    var grid_crews := programs.get_item_index(5)
    var irrigation := programs.get_item_index(45)
    if grid_crews < 0 or irrigation < 0:
        fail("The Green Transition did not offer grid repairs and irrigation grants.")
        return false
    programs.select(grid_crews)
    programs.item_selected.emit(grid_crews)
    if not ("+4.5% restored capacity from next month" in program_details.text
            and "+0.60 pp demand growth" in program_details.text and "Preview trade" in program_details.text):
        fail("The grid crews program did not explain the capacity gain and higher demand.")
        return false
    (dashboard.get_node("%PreviewTrade") as Button).pressed.emit()
    if not ("Unused grid capacity" in grid_forecast.text and "Electricity demand" in grid_forecast.text
            and "Domestic" in grid_forecast.text and "Imported" in grid_forecast.text and "Unmet" in grid_forecast.text):
        fail("The grid crews forecast did not show electricity supply and unused capacity.")
        return false
    programs.select(irrigation)
    programs.item_selected.emit(irrigation)
    if not "5.5% additional water savings per unit from next month" in program_details.text:
        fail("The irrigation grants did not show the following month's water savings.")
        return false
    programs.select(programs.get_item_index(0))
    programs.item_selected.emit(programs.selected)
    var grid_metric := metric_picker.get_item_index(10)
    if grid_metric < 0:
        fail("The Green Transition did not expose its grid history in Why?.")
        return false
    metric_picker.select(grid_metric)
    metric_picker.item_selected.emit(grid_metric)
    if not "100.00%" in (metrics.get_node("%MetricValue") as Label).text:
        fail("The grid history did not start at full domestic coverage.")
        return false
    screens.current_tab = 2
    var bank_policy: Control = dashboard.get_node("%MonetaryPolicy")
    var stance: OptionButton = dashboard.get_node("%MonetaryStance")
    var rates: Label = dashboard.get_node("%MonetaryBriefing")
    if not bank_policy.visible or not ("Current annual rate 4.0%" in rates.text
            and "Expected bank deposits 48.38 · Loans 36.29" in rates.text and "Expected bank equity" in rates.text):
        fail("The Green Transition did not show its opening rate and bank balance forecast.")
        return false
    stance.select(stance.get_item_index(1))
    stance.item_selected.emit(stance.selected)
    if not "the 2.0% rate affects demand next month by +0.24 pp" in rates.text:
        fail("The central bank briefing did not forecast a delayed demand effect.")
        return false
    (dashboard.get_node("%Save") as Button).pressed.emit()
    stance.select(0)
    (dashboard.get_node("%Load") as Button).pressed.emit()
    if stance.get_selected_id() != 1:
        fail("Loading did not restore the pending rate decision.")
        return false
    await resolve_turn(end_month)
    if not ("Current annual rate 2.0%" in rates.text and "This month’s demand +0.24 pp" in rates.text):
        fail("The announced policy rate did not take effect in the next month.")
        return false
    var economy: Label = dashboard.get_node("%EconomyDetails")
    if not ("Reserved from output" in economy.text and "Stock " in economy.text and "Extractable reserve" in economy.text):
        fail("The Green Transition did not report industrial inventories and extraction reserves.")
        return false
    if not ("Power generation" in economy.text and "Wind" in economy.text and "Solar" in economy.text and "Hydro" in economy.text and "Fuel on hand" in economy.text
            and "Modeled emissions" in economy.text and "Agricultural water" in economy.text and "Air pollution" in economy.text):
        fail("The Green Transition did not show generation, fuel, emissions, water, and air pollution.")
        return false
    if not ("Electricity demand" in economy.text and "Unused grid capacity" in economy.text):
        fail("The settled economy report did not show the electricity balance.")
        return false
    if not ("Food supply" in economy.text and "Food price index" in economy.text
            and "What wages buy" in economy.text and "Cultivable land" in economy.text):
        fail("The Green Transition did not show available land, food coverage, and affordability.")
        return false
    var resource_map: OptionButton = dashboard.get_node("%MapMode")
    var provinces: OptionButton = dashboard.get_node("%ProvincePicker")
    resource_map.select(resource_map.get_item_index(3))
    resource_map.item_selected.emit(resource_map.selected)
    provinces.select(provinces.get_item_index(109))
    provinces.item_selected.emit(provinces.selected)
    var resource_details: Label = dashboard.get_node("%ProvinceDetails")
    var resource_legend: Label = dashboard.get_node("%MapLegend")
    if not ("North Farms" in resource_details.text and "Cropland" in resource_details.text
            and "F Cropland" in resource_legend.text and "Q Quarry" in resource_legend.text
            and "P Port" in resource_legend.text and "F! Cropland at risk" in resource_legend.text):
        fail("The resource map did not explain the resource markers and cropland warning.")
        return false
    resource_map.select(0)
    resource_map.item_selected.emit(0)
    if not ("Nominal wage index 100.00" in economy.text and "Real wage index" in economy.text and "Core inflation" in economy.text
            and "Participation 65.0%" in economy.text and "Qualified workers" in economy.text):
        fail("The Green Transition did not report wages, purchasing power, and core inflation.")
        return false
    if not ("Real wage income by household group" in economy.text and "Farming households" in economy.text
            and "Retired households  No wage income in this model" in economy.text):
        fail("The Green Transition did not break down wage income by household group.")
        return false
    var loan_ratio_metric := metric_picker.get_item_index(16)
    if loan_ratio_metric < 0:
        fail("The Green Transition did not expose banking history in Why?.")
        return false
    metric_picker.select(loan_ratio_metric)
    metric_picker.item_selected.emit(loan_ratio_metric)
    if not ("Banking · January 2025" in (metrics.get_node("%MetricProvenance") as Label).text
            and "Bank lending" in (metrics.get_node("%ContributorNames") as Label).text):
        fail("Loan-to-deposit history did not explain the settled ratio.")
        return false
    var reservoir_metric := metric_picker.get_item_index(23)
    if reservoir_metric < 0:
        fail("The Green Transition did not expose reservoir history in Why?.")
        return false
    metric_picker.select(reservoir_metric)
    metric_picker.item_selected.emit(reservoir_metric)
    if not ("Environment · January 2025" in (metrics.get_node("%MetricProvenance") as Label).text
            and "Farm withdrawals" in (metrics.get_node("%ContributorNames") as Label).text):
        fail("Reservoir history did not attribute the settled water stock.")
        return false
    var renewable_metric := metric_picker.get_item_index(26)
    if renewable_metric < 0:
        fail("Renewable generation history was missing.")
        return false
    metric_picker.select(renewable_metric)
    metric_picker.item_selected.emit(renewable_metric)
    if not (metrics.get_node("%MetricValue") as Label).text.ends_with("%"):
        fail("Renewable electricity share did not display a percentage.")
        return false
    if metric_picker.get_item_index(27) < 0 or metric_picker.get_item_index(28) < 0:
        fail("The battery and grain reserve histories were missing.")
        return false
    var generators := (metrics.get_node("%ContributorNames") as Label).text
    if not ("Wind" in generators and "Solar" in generators and "Hydro" in generators):
        fail("Renewable generation history did not show each source.")
        return false
    for id in [29, 30]:
        var intensity_index := metric_picker.get_item_index(id)
        if intensity_index < 0:
            fail("Emissions intensity history was missing.")
            return false
        metric_picker.select(intensity_index)
        metric_picker.item_selected.emit(intensity_index)
        var units := (metrics.get_node("%HistoryHeading") as Label).text
        var sources := (metrics.get_node("%ContributorNames") as Label).text
        if not ("Scenario units per" in units and "Thermal power" in sources and "Agriculture" in sources):
            fail("Emissions intensity history did not report scenario units and contributing sectors.")
            return false
    var shortage_metric := metric_picker.get_item_index(31)
    if shortage_metric < 0 or metric_picker.get_item_index(32) < 0:
        fail("The utility shortage and power fuel import histories were missing.")
        return false
    metric_picker.select(shortage_metric)
    metric_picker.item_selected.emit(shortage_metric)
    var supply_sources := (metrics.get_node("%ContributorNames") as Label).text
    if not ("Utility demand" in supply_sources and "Domestic power supplied" in supply_sources):
        fail("The utility shortage did not explain its demand and supply.")
        return false

    for month in range(3):
        await resolve_turn(end_month)
    var events: OptionButton = dashboard.get_node("%EventPicker")
    var board_index := -1
    for index in range(events.item_count):
        if "Utility board tests its reserve plan" in events.get_item_text(index):
            board_index = index
            break
    if board_index < 0:
        fail("The utility reserve decision did not reach the inbox.")
        return false
    events.select(board_index)
    (dashboard.get_node("%OpenEvent") as Button).pressed.emit()
    var choices: OptionButton = dashboard.get_node("%EventChoice")
    var impact: Label = dashboard.get_node("%EventImpact")
    choices.select(choices.get_item_index(1))
    choices.item_selected.emit(choices.selected)
    if not "standby thermal capacity" in impact.text:
        fail("The utility decision did not preview reserve capacity.")
        return false
    choices.select(choices.get_item_index(2))
    choices.item_selected.emit(choices.selected)
    if not "8% less utility demand" in impact.text:
        fail("The utility decision did not preview conservation.")
        return false
    (dashboard.get_node("%CancelEvent") as Button).pressed.emit()
    (dashboard.get_node("%NewCampaign") as Button).pressed.emit()
    scenario.select(scenario.get_item_index(0))
    length.select(length.get_item_index(0))
    difficulty.select(difficulty.get_item_index(0))
    challenge.button_pressed = false
    start.pressed.emit()
    if bank_policy.visible:
        fail("The experimental central bank controls stayed visible in Harbor Recovery.")
        return false
    if metric_picker.get_item_index(10) >= 0:
        fail("Grid history stayed visible after switching to Harbor Recovery.")
        return false
    return true


func verify_diplomatic_booking(dashboard: Control) -> bool:
    var screens: TabContainer = dashboard.get_node("%Screens")
    var foreign: Control = dashboard.get_node("%Foreign")
    var month: OptionButton = foreign.get_node("%DiplomaticMonth")
    var book: Button = foreign.get_node("%ScheduleDiplomacy")
    var queued: Label = foreign.get_node("%DiplomacyQueue")
    var dispatch: Label = foreign.get_node("%DiplomaticDispatch")
    var budget: Label = dashboard.get_node("%BudgetGovernance")
    var agenda: Label = dashboard.get_node("%GovernmentAgenda")
    screens.current_tab = screens.get_tab_idx_from_control(foreign)
    await get_tree().process_frame
    if not month.is_visible_in_tree() or not "February 2025" in month.text or book.disabled:
        fail("Diplomacy did not offer the next month for a booking.")
        return false
    book.pressed.emit()
    if not ("Northshore · State visit" in month.text and "0 of 7 committed" in budget.text):
        fail("Booking a visit did not leave this month's budget free.")
        return false
    if not "February 2025 · Diplomacy · Northshore · State visit" in agenda.text:
        fail("Booking a visit did not immediately update the government agenda.")
        return false

    (dashboard.get_node("%Save") as Button).pressed.emit()
    (dashboard.get_node("%Restart") as Button).pressed.emit()
    (dashboard.get_node("%Load") as Button).pressed.emit()
    if not "Northshore · State visit" in month.text:
        fail("Loading did not restore the booked visit.")
        return false

    if not "February 2025 · Diplomacy · Northshore · State visit" in agenda.text:
        fail("The agenda did not restore the scheduled visit.")
        return false

    var end_month: Button = dashboard.get_node("%EndMonth")
    await resolve_turn(end_month)
    if not ("Due this month · Northshore · State visit" in queued.text and "1 of 7 committed" in budget.text):
        fail("The visit did not enter February's decision or reserve its capacity.")
        return false

    await resolve_turn(end_month)
    if not ("February · Northshore · State visit" in dispatch.text and "State visit concluded" in dispatch.text
            and "0 of 7 committed" in budget.text):
        fail("The booked visit did not settle in February or clear its commitment for March.")
        return false
    (dashboard.get_node("%Restart") as Button).pressed.emit()
    return true


func verify_control_names(node: Node) -> bool:
    if (node is OptionButton or node is LineEdit) and node.get("accessibility_name") == "":
        fail("%s has no accessible control name." % node.name)
        return false
    for child in node.get_children():
        if not verify_control_names(child):
            return false
    return true


func verify_reading_size(dashboard: Control) -> bool:
    var guide: Control = dashboard.get_node("%GuidePanel")
    var picker: OptionButton = guide.get_node("%ReadingSizePicker")
    var term: Label = guide.get_node("%GlossaryDefinition")
    var details: Label = dashboard.get_node("%ProvinceDetails")
    var regular_term := term.get_theme_font_size("font_size")
    var regular_details := details.get_theme_font_size("font_size")
    if picker.item_count != 3 or picker.get_selected_id() != 100:
        fail("The reading-size picker did not start at 100%.")
        return false

    (dashboard.get_node("%OpenGuide") as Button).pressed.emit()
    for percent in [125, 150]:
        picker.select(picker.get_item_index(percent))
        picker.item_selected.emit(picker.selected)
        if term.get_theme_font_size("font_size") != roundi(regular_term * percent / 100.0) or details.get_theme_font_size("font_size") != roundi(regular_details * percent / 100.0):
            fail("Changing reading size did not resize the Guide and dashboard details.")
            return false
    await get_tree().process_frame
    if not verify_overlay_layout(guide, "%ReadingSizePicker"):
        return false

    var reopened: Control = load("res://Dashboard.tscn").instantiate()
    reopened.hide()
    add_child(reopened)
    var reopened_guide: Control = reopened.get_node("%GuidePanel")
    var restored_size: OptionButton = reopened_guide.get_node("%ReadingSizePicker")
    var restored_details: Label = reopened.get_node("%ProvinceDetails")
    var restored_ok := restored_size.get_selected_id() == 150 and restored_details.get_theme_font_size("font_size") == roundi(regular_details * 1.5)
    reopened.queue_free()
    if not restored_ok:
        fail("Reopening the dashboard did not restore the saved reading size.")
        return false

    picker.select(picker.get_item_index(100))
    picker.item_selected.emit(picker.selected)
    guide.hide()
    if term.get_theme_font_size("font_size") != regular_term or details.get_theme_font_size("font_size") != regular_details:
        fail("Restoring 100% did not recover the original text sizes.")
        return false
    await get_tree().process_frame
    return true


func verify_back_navigation(dashboard: Control) -> bool:
    var guide: Control = dashboard.get_node("%GuidePanel")
    var screens: TabContainer = dashboard.get_node("%Screens")
    var overview: Label = dashboard.get_node("%Overview")
    var opening_text := overview.text
    screens.current_tab = 1
    (dashboard.get_node("%OpenGuide") as Button).pressed.emit()
    await get_tree().process_frame
    if OS.get_name() == "Android":
        print("Android Back check ready.")
        var deadline := Time.get_ticks_msec() + 15000
        while guide.visible and Time.get_ticks_msec() < deadline:
            await get_tree().process_frame
    else:
        get_tree().root.go_back_requested.emit()

    if guide.visible or screens.current_tab != 1 or overview.text != opening_text:
        fail("Back did not close the Guide and preserve the current month and tab.")
        return false

    get_tree().root.go_back_requested.emit()
    if screens.current_tab != 0:
        fail("Back did not return to the map from a dashboard tab.")
        return false
    print("Dashboard Back navigation passed.")
    return true


func verify_background_resume(dashboard: Control) -> bool:
    var before := campaign_controls(dashboard)
    checking_android_resume = true
    print("Android campaign ready to background.")
    var deadline := Time.get_ticks_msec() + 60000
    while not android_resumed and Time.get_ticks_msec() < deadline:
        await get_tree().process_frame
    checking_android_resume = false
    if not android_resumed or campaign_controls(dashboard) != before or get_viewport().gui_disable_input:
        fail("Android did not resume the same campaign with its pending decisions and input.")
        return false
    print("Android campaign resumed with pending decisions.")
    return true


func campaign_controls(dashboard: Control) -> Array:
    return [
        dashboard.get_node("%Overview").text,
        dashboard.get_node("%Report").text,
        dashboard.get_node("%Screens").current_tab,
        dashboard.get_node("%TaxPolicy").get_selected_id(),
        dashboard.get_node("%TariffPolicy").get_selected_id(),
        dashboard.get_node("%ProgramPicker").get_selected_id(),
        dashboard.get_node("%Foreign").get_node("%DiplomacyQueue").text,
    ]


func verify_screen_menu(dashboard: Control, screens: TabContainer) -> bool:
    var button: MenuButton = dashboard.get_node("%OpenScreens")
    var menu := button.get_popup()
    button.about_to_popup.emit()
    var foreign := screens.get_tab_idx_from_control(dashboard.get_node("%Foreign"))
    var vote := screens.get_tab_idx_from_control(dashboard.get_node("%Vote"))
    var foreign_item := menu.get_item_index(foreign)
    if foreign_item < 0 or menu.get_item_index(vote) >= 0 or not menu.is_item_checked(menu.get_item_index(0)):
        fail("The screen menu omitted an available screen or showed a locked one.")
        return false
    menu.id_pressed.emit(foreign)
    if screens.current_tab != foreign:
        fail("Selecting the Foreign screen from the menu did not open it.")
        return false
    menu.id_pressed.emit(0)
    return true


func verify_opening_controls(dashboard: Control) -> bool:
    var viewport_bounds := get_viewport().get_visible_rect()
    for path in ["%Heading", "%Overview", "%OpenScreens", "%OpenGuide", "%OpenTutorial", "%OpenSaves", "%EndMonth"]:
        var control: Control = dashboard.get_node(path)
        if not control.is_visible_in_tree() or not viewport_bounds.encloses(control.get_global_rect()):
            fail("The opening screen clips %s at viewport %s." % [path, viewport_bounds.size])
            return false
    var guide: Control = dashboard.get_node("%GuidePanel")
    var open_guide: Button = dashboard.get_node("%OpenGuide")
    var open_position := open_guide.get_global_transform_with_canvas() * (open_guide.size / 2.0)
    if not await click_at(open_position, "guide", func() -> bool: return guide.visible):
        return false
    await get_tree().process_frame
    await get_tree().process_frame
    if not verify_overlay_layout(guide, "%CloseGuide"):
        return false
    var close_guide: Button = guide.get_node("%CloseGuide")
    var close_position := close_guide.get_global_transform_with_canvas() * (close_guide.size / 2.0)
    if use_android_taps:
        return await click_at(close_position, "close-guide", func() -> bool: return not guide.visible)
    close_guide.pressed.emit()
    return true


func verify_overlay_layout(overlay: Control, action_path: NodePath) -> bool:
    var bounds := get_viewport().get_visible_rect()
    var action: Button = overlay.get_node(action_path)
    if not overlay.is_visible_in_tree() or not overlay.get_global_rect().is_equal_approx(bounds):
        fail("%s does not cover the dashboard viewport." % overlay.name)
        return false
    if not action.is_visible_in_tree() or not bounds.encloses(action.get_global_rect()):
        fail("%s clips its primary action." % overlay.name)
        return false
    return true


func check_map_navigation(dashboard: Control, province_map: Control, provinces: Label) -> bool:
    var original: Vector2 = province_map.call("ProvinceCenter", 101)
    (dashboard.get_node("%ZoomMapIn") as Button).pressed.emit()
    (dashboard.get_node("%ZoomMapIn") as Button).pressed.emit()
    var zoomed: Vector2 = province_map.call("ProvinceCenter", 101)
    if zoomed.is_equal_approx(original) or province_map.call("ProvinceAt", zoomed) != 101:
        fail("Zooming the map did not update the province drawing and hit test together.")
        return false

    var before := provinces.text
    var point := province_map.size / 2
    var press := InputEventMouseButton.new()
    press.button_index = MOUSE_BUTTON_LEFT
    press.position = point
    press.pressed = true
    province_map.call("_GuiInput", press)
    var drag := InputEventMouseMotion.new()
    drag.position = point + Vector2(30, 18)
    province_map.call("_GuiInput", drag)
    press.position = drag.position
    press.pressed = false
    province_map.call("_GuiInput", press)
    var panned: Vector2 = province_map.call("ProvinceCenter", 101)
    if panned.is_equal_approx(zoomed) or provinces.text != before or province_map.call("ProvinceAt", panned) != 101:
        fail("Dragging did not pan the zoomed map while preserving selection.")
        return false

    var first := InputEventScreenTouch.new()
    first.index = 0
    first.position = point - Vector2(30, 0)
    first.pressed = true
    province_map.call("_GuiInput", first)
    var second := InputEventScreenTouch.new()
    second.index = 1
    second.position = point + Vector2(30, 0)
    second.pressed = true
    province_map.call("_GuiInput", second)
    var spread := InputEventScreenDrag.new()
    spread.index = 1
    spread.position = point + Vector2(60, 0)
    province_map.call("_GuiInput", spread)
    first.pressed = false
    province_map.call("_GuiInput", first)
    second.pressed = false
    province_map.call("_GuiInput", second)
    var pinched: Vector2 = province_map.call("ProvinceCenter", 101)
    if pinched.is_equal_approx(panned) or province_map.call("ProvinceAt", pinched) != 101:
        fail("Pinching the map did not update the view around the touch points.")
        return false

    (dashboard.get_node("%FitMap") as Button).pressed.emit()
    var fitted: Vector2 = province_map.call("ProvinceCenter", 101)
    if not fitted.is_equal_approx(original):
        fail("Fit map did not restore the opening view.")
        return false
    return true


func verify_map_selection_redraw(province_map: Control, selected_id: int) -> bool:
    await RenderingServer.frame_post_draw
    var draw_count: Array[int] = [0]
    var count_draw := func() -> void: draw_count[0] += 1
    province_map.draw.connect(count_draw)
    province_map.call("SelectProvince", selected_id)
    await RenderingServer.frame_post_draw
    var skipped_redraw := draw_count[0] == 0
    province_map.call("SelectProvince", 101)
    await RenderingServer.frame_post_draw
    var changed_selection_redrew := draw_count[0] == 1
    province_map.draw.disconnect(count_draw)
    province_map.call("SelectProvince", selected_id)
    if not skipped_redraw or not changed_selection_redrew:
        fail("The province map should redraw only when its selection changes.")
        return false
    return true


func save_profile_screenshot(mark: String) -> bool:
    await RenderingServer.frame_post_draw
    var screenshot := get_viewport().get_texture().get_image()
    if screenshot.save_png("user://profile-%s.png" % mark) != OK:
        fail("Could not save the %s screenshot for the Android profile." % mark)
        return false
    return true


func measure_playable_views(dashboard: Control, screens: TabContainer, metrics: Control, month_picker: OptionButton) -> void:
    var fit: Button = dashboard.get_node("%FitMap")
    var zoom: Button = dashboard.get_node("%ZoomMapIn")
    screens.current_tab = 0
    await measure_view("province map", func(frame: int) -> void:
        if frame % 3 == 0:
            fit.pressed.emit()
        else:
            zoom.pressed.emit()
    )
    fit.pressed.emit()
    screens.current_tab = screens.get_tab_idx_from_control(metrics)
    await measure_view("metric chart", func(frame: int) -> void:
        var index := frame % month_picker.item_count
        month_picker.select(index)
        month_picker.item_selected.emit(index)
    )


func measure_view(view_name: String, update_view: Callable) -> void:
    const WARMUP_FRAMES := 12
    const SAMPLES := 60
    var intervals: Array[float] = []
    await RenderingServer.frame_post_draw
    var previous := Time.get_ticks_usec()
    for frame in range(WARMUP_FRAMES + SAMPLES):
        update_view.call(frame)
        await RenderingServer.frame_post_draw
        var current := Time.get_ticks_usec()
        if frame >= WARMUP_FRAMES:
            intervals.append((current - previous) / 1000.0)
        previous = current
    intervals.sort()
    var p95 := ceili(SAMPLES * 0.95) - 1
    print("Playable view performance: %s; p95 %.2f ms; max %.2f ms; engine static memory %d bytes." %
        [view_name, intervals[p95], intervals[-1], int(Performance.get_monitor(Performance.MEMORY_STATIC))])


func click_at(position: Vector2, target: String, completed: Callable) -> bool:
    var viewport := get_viewport()
    if use_android_taps:
        var screen_position := Vector2i((viewport.get_screen_transform() * position).round())
        print("Android tap %s %d %d" % [target, screen_position.x, screen_position.y])
        var deadline := Time.get_ticks_msec() + 30000
        while Time.get_ticks_msec() < deadline:
            if completed.call():
                print("Android tap accepted %s" % target)
                return true
            await get_tree().process_frame
        fail("The Android tap did not activate %s." % target)
        return false

    viewport.notify_mouse_entered()
    for pressed in [true, false]:
        var click := InputEventMouseButton.new()
        click.button_index = MOUSE_BUTTON_LEFT
        click.position = position
        click.global_position = position
        click.pressed = pressed
        viewport.push_input(click, true)
    return true


func verify_tutorial(dashboard: Control) -> bool:
    var tutorial: Control = dashboard.get_node("%Tutorial")
    var title: Label = tutorial.get_node("%TutorialTitle")
    var instructions: Label = tutorial.get_node("%TutorialInstructions")
    var explanation: Label = tutorial.get_node("%TutorialExplanation")
    var selection: OptionButton = tutorial.get_node("%TutorialChoice")
    var next: Button = tutorial.get_node("%TutorialContinue")
    var close: Button = tutorial.get_node("%TutorialClose")
    var restart: Button = dashboard.get_node("%Restart")
    var open_tutorial: Button = dashboard.get_node("%OpenTutorial")
    var budget: Label = dashboard.get_node("%BudgetSummary")
    var overview: Label = dashboard.get_node("%Overview")
    if not FileAccess.file_exists("user://harbor-recovery-auto.svrn"):
        fail("A fresh campaign did not write its opening autosave.")
        return false
    if not tutorial.visible or title.text != "Your first turns in Lydora":
        fail("A fresh player was not offered the English tutorial.")
        return false

    close.pressed.emit()
    if tutorial.visible or not "Month 1 of 12" in overview.text:
        fail("Skipping the tutorial did not leave the opening campaign intact.")
        return false
    if not await verify_tutorial_locales(tutorial, open_tutorial):
        return false
    open_tutorial.pressed.emit()
    if not tutorial.visible or selection.item_count != 3 or not "Choose income tax" in title.text:
        fail("The tutorial did not offer actual tax choices.")
        return false
    selection.select(selection.get_item_index(0))
    selection.item_selected.emit(selection.selected)
    if not "Tax relief adds demand" in explanation.text:
        fail("Choosing tax relief did not explain the tradeoff.")
        return false
    next.pressed.emit()
    if not "Fund a program" in title.text or not "agriculture capacity" in explanation.text:
        fail("The tutorial did not teach the program and its production effect.")
        return false
    next.pressed.emit()
    await Signal(dashboard, &"TurnFinished")
    if not ("January results" in title.text and "Income tax 16" in instructions.text and "cost 0.41" in instructions.text
            and "Policy spending  0.41" in budget.text):
        fail("The tutorial did not report the actual tax and program outcomes.")
        return false

    close.pressed.emit()
    (dashboard.get_node("%Save") as Button).pressed.emit()
    restart.pressed.emit()
    (dashboard.get_node("%Load") as Button).pressed.emit()
    open_tutorial.pressed.emit()
    if title.text != "January results" or not "Month 2 of 12" in overview.text:
        fail("A saved campaign could not resume the tutorial at the correct turn.")
        return false
    next.pressed.emit()
    await Signal(dashboard, &"TurnFinished")
    if not "council dispute" in title.text or selection.item_count != 2:
        fail("The first political crisis did not offer both council responses.")
        return false
    selection.select(selection.get_item_index(2))
    selection.item_selected.emit(selection.selected)
    if not "0.31 spending" in explanation.text:
        fail("The council choice did not preview the actual rebate cost.")
        return false
    next.pressed.emit()
    await Signal(dashboard, &"TurnFinished")
    if not ("council’s first result" in title.text and "0.31" in instructions.text and "Government approval" in instructions.text):
        fail("The political crisis did not record the selected response and explain its effects.")
        return false
    next.pressed.emit()
    await Signal(dashboard, &"TurnFinished")
    if not "Households appeal the rebate limits" in instructions.text or not "Month 5 of 12" in overview.text:
        fail("The selected council response did not produce its own delayed follow-up.")
        return false
    next.pressed.emit()
    if tutorial.visible:
        fail("Finishing the tutorial did not return control to the campaign.")
        return false
    restart.pressed.emit()
    if tutorial.visible or not "Month 1 of 12" in overview.text:
        fail("A completed tutorial reopened when starting a new campaign.")
        return false
    return true


func verify_tutorial_locales(tutorial: Control, open_tutorial: Button) -> bool:
    var original_locale := TranslationServer.get_locale()
    TranslationServer.set_locale("it")
    var english_fallback := TranslationServer.translate(&"TUTORIAL_WELCOME_TITLE")
    if english_fallback != "Your first turns in Lydora":
        fail("The tutorial did not fall back to its English catalog.")
        return false

    var title: Label = tutorial.get_node("%TutorialTitle")
    var choice: OptionButton = tutorial.get_node("%TutorialChoice")
    var next: Button = tutorial.get_node("%TutorialContinue")
    var close: Button = tutorial.get_node("%TutorialClose")
    var explanation: Label = tutorial.get_node("%TutorialExplanation")

    TranslationServer.set_locale("fr")
    open_tutorial.pressed.emit()
    await get_tree().process_frame
    await get_tree().process_frame
    var original_choice := choice.selected
    choice.select(choice.get_item_index(0))
    choice.item_selected.emit(choice.selected)
    var relief := choice.get_item_text(choice.get_item_index(0))
    if not (title.text == "1 sur 3 · Choisir le taux d’imposition" and next.text == "Conserver ce taux"
            and relief.begins_with("Baisse d’impôt · ") and "16" in relief and "{0}" not in relief
            and "stimule la demande" in explanation.text and verify_overlay_layout(tutorial, "%TutorialContinue")):
        fail("The French tutorial did not fit or explain the formatted tax choice.")
        return false
    choice.select(original_choice)
    next.pressed.emit()
    await get_tree().process_frame
    await get_tree().process_frame
    if not (title.text == "2 sur 3 · Financer un programme" and next.text == "Clore janvier"
            and "Capacité agricole de North Farms" in explanation.text and verify_overlay_layout(tutorial, "%TutorialContinue")):
        fail("The French program lesson did not fit or explain the farm repair choice.")
        return false
    close.pressed.emit()

    TranslationServer.set_locale("es_MX")
    open_tutorial.pressed.emit()
    await get_tree().process_frame
    await get_tree().process_frame
    choice.select(choice.get_item_index(0))
    choice.item_selected.emit(choice.selected)
    relief = choice.get_item_text(choice.get_item_index(0))
    if not (title.text == "1 de 3 · Elegir el impuesto sobre la renta" and next.text == "Mantener este tipo"
            and relief.begins_with("Rebaja de impuestos · ") and "16" in relief and "{0}" not in relief
            and "estimula la demanda" in explanation.text and verify_overlay_layout(tutorial, "%TutorialContinue")):
        fail("The Spanish tutorial did not fit or explain the formatted tax choice.")
        return false
    close.pressed.emit()

    TranslationServer.set_locale("pt_BR")
    open_tutorial.pressed.emit()
    await get_tree().process_frame
    await get_tree().process_frame
    choice.select(choice.get_item_index(0))
    choice.item_selected.emit(choice.selected)
    relief = choice.get_item_text(choice.get_item_index(0))
    if not (title.text == "1 de 3 · Definir o imposto de renda" and next.text == "Manter esta alíquota"
            and relief.begins_with("Redução de imposto · ") and "16" in relief and "{0}" not in relief
            and "estimula a demanda" in explanation.text and verify_overlay_layout(tutorial, "%TutorialContinue")):
        fail("The Brazilian Portuguese tutorial did not fit or explain the formatted tax choice.")
        return false
    close.pressed.emit()
    TranslationServer.set_locale(original_locale)

    TranslationServer.pseudolocalization_enabled = true
    open_tutorial.pressed.emit()
    await get_tree().process_frame
    await get_tree().process_frame
    relief = choice.get_item_text(choice.get_item_index(0))
    var translated := title.text.begins_with("[") and next.text.begins_with("[") and "16" in relief and "{0}" not in relief
    var fits := verify_overlay_layout(tutorial, "%TutorialContinue")
    close.pressed.emit()
    TranslationServer.pseudolocalization_enabled = false
    if not translated or not fits:
        fail("The expanded tutorial did not render localized labels and substituted values within the viewport.")
        return false
    return true


func verify_autosaves(dashboard: Control, post_overview: String, pre_overview: String, post_report: String, post_trade: String) -> bool:
    var panel: Control = dashboard.get_node("%SavePanel")
    var picker: OptionButton = panel.get_node("%SavePicker")
    var save: Button = panel.get_node("%SaveSelected")
    var load_slot: Button = panel.get_node("%LoadSelected")
    var open_saves: Button = dashboard.get_node("%OpenSaves")
    var overview: Label = dashboard.get_node("%Overview")
    var report: Label = dashboard.get_node("%Report")
    var trade: Label = dashboard.get_node("%TradeDetails")
    var auto_path := "user://harbor-recovery-auto.svrn"
    open_saves.pressed.emit()
    if picker.item_count != 6 or not "After February" in picker.get_item_text(0) or not "Before February" in picker.get_item_text(1):
        fail("The save manager did not show the before- and after-turn checkpoints and four manual locations.")
        return false
    picker.select(2)
    picker.item_selected.emit(2)
    save.pressed.emit()
    if not "March 2025" in picker.get_item_text(2) or not "Empty" in picker.get_item_text(3):
        fail("Writing slot 1 affected a second manual slot.")
        return false

    var orphan := FileAccess.open(auto_path + ".interrupted.tmp", FileAccess.WRITE)
    orphan.store_string("interrupted write")
    orphan.close()
    picker.select(0)
    picker.item_selected.emit(0)
    load_slot.pressed.emit()
    if overview.text != post_overview or report.text != post_report or panel.visible:
        fail("The latest autosave did not load the completed turn with an orphaned temporary file present.")
        return false

    var complete := FileAccess.get_file_as_bytes(auto_path)
    var broken := FileAccess.open(auto_path, FileAccess.WRITE)
    broken.store_buffer(complete.slice(0, 11))
    broken.close()
    open_saves.pressed.emit()
    if not "Recovery available" in picker.get_item_text(0):
        fail("The save manager did not identify the truncated autosave and available recovery.")
        return false
    var relaunched: Control = load("res://Dashboard.tscn").instantiate()
    add_child(relaunched)
    var recovery: Control = relaunched.get_node("%SavePanel")
    var recover: Button = recovery.get_node("%LoadSelected")
    if not recovery.visible or recover.disabled or recover.text != "Recover campaign":
        fail("Opening the game did not offer recovery for the damaged checkpoint.")
        return false
    recover.pressed.emit()
    if recovery.visible or relaunched.get_node("%Overview").text != pre_overview:
        fail("Recovering from the launch screen did not restore the saved month.")
        return false
    relaunched.queue_free()
    (panel.get_node("%ExportSaveDiagnostics") as Button).pressed.emit()
    var diagnostics: Variant = JSON.parse_string(FileAccess.get_file_as_string("user://save-diagnostics.json"))
    if not diagnostics is Dictionary or diagnostics.get("schemaVersion") != 1 or diagnostics.get("slots", []).size() != 6:
        fail("The exported save diagnostic report did not list its six locations.")
        return false
    var automatic: Dictionary = diagnostics["slots"][0]
    if automatic.get("state") != "backup" or automatic.get("phase") != "BeforeTurn" or automatic.get("bytes", 0) <= 0:
        fail("The diagnostic report did not identify the recoverable backup.")
        return false
    load_slot.pressed.emit()
    var notice: Label = dashboard.get_node("%CheckpointNotice")
    var policy: OptionButton = dashboard.get_node("%TaxPolicy")
    var programs: OptionButton = dashboard.get_node("%ProgramPicker")
    var diplomatic_queue: Label = dashboard.get_node("%Foreign").get_node("%DiplomacyQueue")
    if overview.text != pre_overview or not "Recovered" in notice.text or policy.selected != 2 or programs.get_selected_id() != 1 or not "Northshore · Trade agreement" in diplomatic_queue.text:
        fail("The previous autosave did not recover the queued February decisions.")
        return false

    open_saves.pressed.emit()
    picker.select(3)
    picker.item_selected.emit(3)
    save.pressed.emit()
    if not "March 2025" in picker.get_item_text(2) or not "February 2025" in picker.get_item_text(3):
        fail("Manual save slots did not retain independent campaigns.")
        return false
    var slot_name: LineEdit = panel.get_node("%SlotName")
    slot_name.text = "Budget review"
    (panel.get_node("%ApplySlotName") as Button).pressed.emit()
    (panel.get_node("%CloseSaves") as Button).pressed.emit()
    open_saves.pressed.emit()
    if not "Budget review · February 2025" in picker.get_item_text(3):
        fail("Reopening Saves did not restore the renamed slot and its saved date.")
        return false
    (panel.get_node("%CloseSaves") as Button).pressed.emit()
    (dashboard.get_node("%EndMonth") as Button).pressed.emit()
    await Signal(dashboard, &"TurnFinished")
    if overview.text != post_overview or report.text != post_report or trade.text != post_trade:
        fail("Replaying the recovered before-turn checkpoint did not reproduce the autosaved result.")
        return false
    return true


func verify_saved_handover_and_legacy() -> bool:
    var reopened: Control = load("res://Dashboard.tscn").instantiate()
    add_child(reopened)
    var panel: Control = reopened.get_node("%SavePanel")
    var picker: OptionButton = panel.get_node("%SavePicker")
    var load_slot: Button = panel.get_node("%LoadSelected")
    var overview: Label = reopened.get_node("%Overview")
    if not await load_handover(reopened, panel):
        return false

    # Released v1 replay-format fixture, loaded through a numbered slot.
    var fixture := FileAccess.open("user://harbor-recovery-slot-3.svrn", FileAccess.WRITE)
    fixture.store_buffer(Marshalls.base64_to_raw("U1ZSTgG7FzWogjCFOzCzt7tKcDlTwiAmnrCHIi4vewY3dxzMwSi1L/0gGMEAAJSvaGFyYm9yLXJlY292ZXJ5zQfpApIAAQ=="))
    fixture.close()
    (reopened.get_node("%OpenSaves") as Button).pressed.emit()
    picker.select(4)
    picker.item_selected.emit(4)
    load_slot.pressed.emit()
    if not ("Month 3 of 12" in overview.text and "101.02" in overview.text and "125.77" in overview.text):
        fail("The numbered slot could not replay the legacy v1 campaign.")
        return false
    reopened.queue_free()
    return true


func load_handover(dashboard: Control, panel: Control, after_process_restart := false) -> bool:
    var picker: OptionButton = panel.get_node("%SavePicker")
    if not panel.visible or not "Handover" in picker.get_item_text(0):
        fail("Relaunching the dashboard did not offer the latest handover autosave.")
        return false
    var load: Button = panel.get_node("%LoadSelected")
    if load.text != "Continue campaign" or (panel.get_node("%SaveSelected") as Button).visible:
        fail("Relaunch did not offer a continue action with save writes disabled.")
        return false
    if after_process_restart and use_android_taps:
        var position := load.get_global_transform_with_canvas() * (load.size / 2.0)
        if not await click_at(position, "recover-handover", func() -> bool: return not panel.visible):
            return false
    else:
        load.pressed.emit()
    var overview: Label = dashboard.get_node("%Overview")
    if not "Campaign complete" in overview.text:
        fail("The handover autosave did not restore the completed government transition.")
        return false
    return true


func fail(message: String) -> void:
    push_error(message)
    get_tree().quit(1)

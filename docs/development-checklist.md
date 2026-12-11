# SOVEREIGN development checklist

Use this checklist to work through the draft plan in dependency order. Each ID identifies a runnable piece of work or an acceptance check. Mark an item complete when its stated result is verified and link the commit, test run, measurement, or decision. A closed prototype item covers the scope stated on that line. Later production work has separate items.

**Current validation** The 45-minute offline emulator run passed. All four layouts passed touch, replay, and restart recovery in the latest measured matrix. The run exceeded the 500 ms turn target under software rendering. V01, S18, and S19 still need physical hardware, and S18 needs external playtester feedback. [Emulator matrix](https://github.com/hassanraza-ai/country_sim/actions/runs/48720469941) · [Offline session](https://github.com/hassanraza-ai/country_sim/actions/runs/48545474128)

## A. Alignment and project setup

- [x] **A01** Record SOVEREIGN’s offline-first design contract, one-year slice, and cut priorities. [Vertical slice](vertical-slice.md)
- [x] **A02** Select Godot .NET, engine-independent C#, and versioned MessagePack with zstd for the prototype. [Decisions](index.md#architecture-decisions)
- [x] **A03** Establish the private repository, core and game projects, scenario data, tooling, and verification workflows. [Repository setup](https://github.com/hassanraza-ai/country_sim/commit/02a8cda)
- [x] **A04** Create a fictional slice scenario around Lydora’s recovery from a trade slowdown. [Scenario data](../data/scenarios/harbor-recovery.json)
- [ ] **A05** Review the whole plan with the team, assign system owners and advisers, and record disagreements and handoffs.
- [ ] **A06** Reconcile the first-90-days plan with the discovery, slice, alpha, beta, and launch schedule. Set funding, staffing, outsourcing, contingency, and review milestones.
- [ ] **A07** Set up issue templates, review and branching conventions, code style and analyzers, repeatable builds, and work-in-progress visibility.
  - [x] Add bug and playtest issue templates and document branch, verification, and save-compatibility conventions. [Contributor guide](../CONTRIBUTING.md) · [Verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48718868924)
- [ ] **A08** Maintain the risk register, decision log and dependency map. Set weekly planning, playable review and retrospective, daily standups, and monthly balance reports and external playtests.
  - [x] Record observed Android performance, release-sample coverage, and balance risks with their verification evidence. [Roadmap risk register](13-roadmap-team-budget.md#observed-slice-risks)
- [ ] **A09** Apply each item’s completion standard and update the schedule as gate results, staffing, or funding change. Record trade-offs against the draft cut lists.

### Draft decisions to close at their gates

- [ ] **A10** Confirm monthly turns and the supported sub-ticks after pacing and performance tests.
- [ ] **A11** Decide real country data versus a fictional world for production, including representation and licensing.
- [ ] **A12** Fix simulation fidelity and mobile performance budgets after full-world profiling.
- [ ] **A13** Approve the economy model and cut order after the core economy and trade benchmarks.
- [ ] **A14** Select final conflict abstraction and explainability after the slice theater.
- [ ] **A15** Choose AI detail, allowed information, and decision model after world simulation tests.
- [ ] **A16** Choose authored, templated, or generated narrative by content type and document review requirements.
- [ ] **A17** Record the multiplayer scope decision and any post-launch research.
- [ ] **A18** Confirm the edition, demo and pricing model before store preparation.
- [ ] **A19** Select map fidelity and boundaries after device measurements and data review.
- [ ] **A20** Confirm launch languages, translation ownership and community language policy.
- [ ] **A21** Confirm intended content rating and sensitivity controls after scenario review.
- [ ] **A22** Publish which saves will migrate or replay across releases.
- [ ] **A23** Set JSON mod boundaries, version guarantees and any later scripting milestone.
- [ ] **A24** Set the depth and presentation of fictional intelligence systems.
- [ ] **A25** Choose the depth of abstract strategic deterrence and its safeguards in the game.
- [ ] **A26** Decide which historical scenarios ship and which enter the expansion backlog.
- [ ] **A27** Set platform sequencing after Android launch milestones.
- [ ] **A28** Decide the staffing level and budget scenario before scaling production.
- [ ] **A29** Answer whether the core loop is worth scaling using observed playtest sessions and the slice gate.

Sources [Vision](00-vision-and-scope.md) · [Roadmap, team and budget](13-roadmap-team-budget.md) · [First 90 days](16-first-90-days.md) · [Open questions](17-open-questions.md)

## V. Technical validation

- [x] **V00** Export and sign a debug APK, verify ARM64 and x86-64 packaging and offline permissions, and exercise launch and save recovery on the Android emulator. [Android validation](android-validation.md)
- [ ] **V01** Install and run the offline APK on an ADB-authorized mid-range ARM64 phone. Record launch, responsiveness, persistence across process restart, thermal behavior, and compatibility.
- [x] **V02** Benchmark a synthetic 3,500-province map and a 120-point chart on the Linux runner. [Technical spikes](technical-spikes.md)
- [ ] **V03** Repeat map and chart tests with real simplified province geometry on Android. Measure p95 frame time, pan and zoom, tap selection, memory, and degraded-device behavior.
  - [x] Record map and chart p95 with the playable province geometry on four Android emulator layouts. Verify touch selection, replay, and restart recovery. All profiles missed the 500 ms turn target under software graphics. [Measurements](android-validation.md#playable-map-and-chart-measurements)
  - [x] Archive selected-province and recovery screenshots for each Android profile. [Capture artifact](https://github.com/hassanraza-ai/country_sim/actions/runs/48723483496/artifacts/16490924379)
- [x] **V04** Measure 200 independent headless campaigns and encode, flush, read, and verify a synthetic 8 MiB save payload on Linux. [Technical spikes](technical-spikes.md)
- [ ] **V05** Benchmark an integrated 200-country monthly tick with shared market clearing, AI, and subsystem timings. Aim below 2 seconds on the mid-range tier.
- [ ] **V06** Benchmark snapshot save and load with a populated world. Measure Android durability, corruption recovery, size, and the 8 MB / 500 ms spike target.
  - [x] Measure the populated 21-country slice. Linux recorded a 5,468-byte file and a median 2.06 ms restore. The Android emulator saved the completed campaign in 2.02 ms and loaded it in 3.56 ms. [Desktop benchmark](https://github.com/hassanraza-ai/country_sim/actions/runs/48716471061) · [Android benchmark and recovery](https://github.com/hassanraza-ai/country_sim/actions/runs/48716471686)
- [ ] **V07** Run monthly simulation in the background while the Godot UI stays responsive. Measure progress reporting, cancellation or safe completion, and snapshot publication.
  - [x] Run the slice simulation and automatic checkpoint writes off the scene thread. Publish the settled snapshot on the scene thread and keep turn input locked until the after-turn checkpoint finishes. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48716824714) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48716824737)
  - [x] Write both automatic checkpoints in the same background worker pass as simulation. Verify recovery and cross-platform replay after reducing scene-thread handoffs. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48720646545) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48720653871)
  - [x] Measure elapsed time from End Month to renewed input, time spent in the worker including checkpoint I/O, and simulation time. Report all three in the Android fixture. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48725063154) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48725064069)
  - [x] Start the worker when the player ends the month and publish results on the scene thread. Verify the progress overlay, both checkpoints, and cross-platform replay. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48756358810) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48756384041)
- [x] **V08** Load and validate a sample data mod. Check conflicts, malformed inputs, and diagnostic output. [Sample and usage](10-content-data-and-events.md#61-data-mods) · [Verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48716758237)
- [ ] **V09** Measure one hour of battery drain and thermals. Validate startup, memory, storage, package size, and 30/60 FPS across low, mid, flagship, and tablet profiles.
- [ ] **V10** Document results and engine go/no-go. Validate prototype enjoyment and data feasibility before scaling.

Sources [Technology](12-technology.md) · [First 90 days](16-first-90-days.md#2-weeks-34-technical-spikes) · [Architecture](02-simulation-architecture.md)

## S. One-year playable vertical slice

- [x] **S01** Define and persist world, country, province, calendar, and system state with stable IDs. Publish immutable snapshots through an engine-independent turn boundary. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48123283429) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48122935461)
- [x] **S02** Advance a seeded one-country campaign in monthly turns and verify deterministic replay through the final month. [Verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48121163264)
- [x] **S03** Save, load, and recover a local slot while preserving queued decisions and versioned simulation rules. [Save format](adr/0003-save-format.md) · [Android smoke](https://github.com/hassanraza-ai/country_sim/actions/runs/48121163209)
- [x] **S04** Simulate eight sectors, capacity, labor, prices, debt, and a playable budget and tax loop. [Economy implementation](https://github.com/hassanraza-ai/country_sim/commit/0c64afe)
- [x] **S05** Simulate six voter groups, three parties, approval contributions, and a year-end legislative election. [Election implementation](https://github.com/hassanraza-ai/country_sim/commit/d7168d6)
- [x] **S06** Clear basic bilateral gravity flows with two fictional partners, tariffs, imports, exports, and budget duties. [Trade implementation](https://github.com/hassanraza-ai/country_sim/commit/5113892)
- [x] **S07** Expand the slice to 12 selectable provinces, 20 AI countries at simplified detail, and one audited country dossier with fictional leaders. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48342555277) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48342561814) · [Dossier audit](../SOURCES.md#8-harbor-recovery-dossier-audit)
- [x] **S08** Implement a single abstract conflict theater with six unit types, daily resolution, supply constraints, morale, explainable losses, and a limited peace settlement. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48344521321) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48344362913)
- [x] **S09** Implement the deterministic event queue, trigger evaluation, cooldowns, choices, delayed effects, and newspaper records. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48346148236) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48346154363)
- [x] **S10** Add a real map with three modes plus the nation dashboard, budget screen, policy list, event modal, and tap-to-inspect province view. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48349842300) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48349847056)
- [x] **S11** Explain at least five metrics through contributors and history, then cover the slice roadmap’s ten-metric target. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48352216132) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48352217397)
- [x] **S12** Write and validate 40 policies and 30 branching events. Externalize and version balance values. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48355752435) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48355754524)
- [x] **S13** Add campaign choices, a contested election, coalition formation, and an intelligible transition after the vote. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48358361578) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48358364819)
- [x] **S14** Add five diplomatic actions, three treaty mechanics, and the fourth treaty or organization counted in the master scope. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48361484042) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48361485432)
- [x] **S15** Build the crisis director with ten events, advisor with 20 hints, 10 characters with portraits, newspaper templates, and a 50-term in-game glossary. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48364767881) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48364770738)
- [x] **S16** Deliver an English first-session tutorial and onboarding that teach three meaningful actions, their consequences, and the first political crisis. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48366854681) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48366856876)
- [x] **S17** Add pre-turn and post-turn autosaves, recovery, slot UI, and compatible migration or replay fixtures. Test malformed and truncated files. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48368816544) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48368818237)
- [ ] **S18** Verify a 45-minute offline session with an election and short conflict. Recruit ten external playtesters, observe five sessions, measure three understood cause-and-effect chains and 7/10 wanting to continue, and address their top ten issues. [Playtest protocol and evidence fields](s18-playtest.md)
  - [x] Complete 45 minutes and 12 turns offline on the API 35 emulator. Verify West Ridge settled and the government was confirmed. [Emulator evidence](https://github.com/hassanraza-ai/country_sim/actions/runs/48545474128/artifacts/16409053608)
- [ ] **S19** Test three phones and one tablet for readability, input, save reliability, and performance. Resolve P0/P1 issues, verify the slice turn gate under 500 ms, and track the master targets of under 300 ms, 2 MB saves, and 60 MB APK. Playtest APKs over 60 MB are acceptable. [Device validation and results](android-validation.md#screen-profiles)
- [ ] **S20** Hold the 90-day retrospective and gate review. Record a go, pivot, or stop decision and apply the slice cut order if needed. [Gate review evidence](16-first-90-days.md#evidence-for-the-gate-review)

Sources [Master scope](../README.md#5-scope-at-a-glance) · [First 90 days](16-first-90-days.md) · [Vertical slice roadmap](13-roadmap-team-budget.md#4-phase-1--vertical-slice-16-weeks)

## C. Shared campaign and simulation architecture

- [ ] **C01** Implement briefing, governance, resolution, and consequences, including the ordered pipeline, month and day calendars, seasonal effects, daily or weekly sub-ticks, and progress feedback. The shared calendar, seasonal outlook, latest-report shortcut, and turn-resolution status are implemented for Harbor Recovery. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48603313043) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48603323074)
  - [x] Show checkpoint and simulation stages during resolution. Verify that input remains locked until the settled campaign and its checkpoint are ready. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48723019126) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48723022030)
- [ ] **C02** Implement political capital, administrative capacity, budgets, ministerial and diplomatic actions, scheduled actions, previewed costs, and invalidation rules.
  - [x] Add a political capital reserve that carries forward and recovers with approval, and a monthly administrative capacity allowance. Government programs, diplomatic orders, and available West Ridge orders draw from both budgets. The Policies and Budget screens show commitments and shortfalls, and the monthly report records resources spent and recovered. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48709692165) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48709597370) · [Four-profile Android matrix](https://github.com/hassanraza-ai/country_sim/actions/runs/48709693004)
  - [x] Preview upcoming spending with the same cost calculations and decision validation used by saves and turn resolution. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48602871143) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48602846684)
  - [x] Schedule, replace, or cancel a program for a future month. Bookings persist in saves and use the resources available when the program runs. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48709521577) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48709531308)
  - [x] Assign, replace, or clear one task per minister per month across Finance, Industry, and Public Services. Preview competence-adjusted effects and shared resource costs, restore assignments from saves, and show completed tasks in the report and monthly accounts. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48710924869) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48710924848)
  - [x] Book, replace, or cancel diplomatic orders for future months. Preserve bookings in saves, check current requirements when they come due, and charge them to that month's budget. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48712075370) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48712076704)
  - [x] Book, replace, or cancel West Ridge orders by date. Apply them on the booked daily tick, preview their costs, preserve them in saves, and skip orders when the dispute settles first. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48714243827) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48714244553)
  - [x] List booked programs, diplomatic actions, and dated West Ridge orders together in Policies. Verify cancellation and restoration of a saved booking. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48723185056) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48723186059)
- [ ] **C03** Add session and resume design, selectable campaign lengths, scenarios, objectives, difficulty presets, optional challenge rules, and campaign outcomes.
  - [x] Start or resume Harbor Recovery with six- or twelve-month calendars and Easy, Normal, or Hard difficulty. Show the election month and balance changes before starting, and preserve the settings in saves. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48715532761) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48715332219)
  - [x] Track scenario objectives and the optional No Borrowing challenge. Show the confirmed government's outcome and restore objective results from saves. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48715624308) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48715625097)
  - [x] Select The Debt Trap at campaign setup, play with its opening fiscal position and objectives, and restore the scenario from a save. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48715806883) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48715807542)
  - [x] Add The Green Transition, an alternate Lydora campaign with a stressed grid, weaker extraction exports, and targets for domestic utility coverage and growth outside extraction. Verify the scenario picker, save recovery, and handover. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48725010081) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48725011604)
- [ ] **C04** Calculate and explain Prosperity, Freedom, Security, Influence, Culture, and Sustainability as the six Legacy Score dimensions.
  - [x] Show a six-dimension Legacy Report after the handover, explain each score with available simulator contributors, and reproduce the report after loading. Production civil-liberties, domestic-culture, and environmental inputs remain open. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48715978690) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48715979348)
- [ ] **C05** Implement metric ownership, contributor records, history buffers, confidence and provenance, and data flow audits against the systems matrix.
  - [x] Identify the owner, month, rules version, and reconciliation status for all ten Why? metrics. Preserve attribution when restoring the campaign history. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48716566478) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48716565327)
  - [x] Chart domestic utility coverage and output growth outside extraction in The Green Transition. Reconcile contributors and restore the history from campaign saves. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48755869268) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48755879607)
- [ ] **C06** Scale storage and iteration with stable IDs, ordered seeded streams, reproducible rounding, transaction boundaries, profiling, and safe recovery from a failed system.
  - [x] Measure decisions, domestic settlement, politics, foreign economies, and snapshot publication across 2,400 Harbor Recovery turns. Check that profiling produces a byte-identical replay. [Linux benchmark](https://github.com/hassanraza-ai/country_sim/actions/runs/48719639798)
- [ ] **C07** Implement Tier A/B/C scheduling and conservation when promoting or demoting countries between fidelity levels. Benchmark 20 high-detail countries and roughly 200 countries overall.
  - [x] Prototype stable three-tier tick scheduling across 200 countries with 20 at full detail. Verify promotion and demotion windows and exact conservation when allocating national totals to provinces. [Verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48722286795)
- [ ] **C08** Implement the world AI with filtered observations, goals, personalities, memory, explainable choices, difficulty scaling, and feedback-loop tests.
  - [x] Explain foreign governments’ opening policy and monthly decisions using the existing inflation and debt thresholds. Show the policy’s baseline effects in the country dossier. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48721089015) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48721090454)
  - [x] Give all 20 foreign economies versioned policy priorities that change their inflation and debt thresholds. Show the priority in the country dossier and retain earlier behavior when loading old saves. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48722879273) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48722880332)
- [ ] **C09** Deliver the game/core bridge, background simulation, immutable snapshots, and cached or delta UI updates with cross-device replay checks.
  - [x] Reuse unchanged map geometry and world pickers between turns while refreshing selected-country metrics. Rebuild lists when a loaded campaign has a different roster. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48717248195) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48717250820)
  - [x] Compare the completed dashboard campaign on Linux and Android. The Android workflow requires matching save digests for the same seeded decisions and election handover. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48717927276) · [Cross-platform replay](https://github.com/hassanraza-ai/country_sim/actions/runs/48717928346)
- [ ] **C10** Implement production snapshot saves, schema headers and migrations, rotating autosaves, named slots, Ironman where approved, and diagnostic export.
  - [x] Export local save diagnostics from the Saves panel. Verify that the report identifies a backup when the latest checkpoint is damaged. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48718198540) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48718199719)
  - [x] Rename numbered manual save slots and retain each name and campaign date when reopening Saves. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48718271045) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48718272771)
- [ ] **C11** Validate state schemas, ownership, update order, deterministic math, system invariants, tests and documentation, and access from events, AI, and UI before integrating each system.
- [ ] **C12** Apply the slice definition of done to each delivered system. Verify core tests, game integration, tooltips and explanations, glossary, Monte Carlo balance, three-device checks, localization readiness, and P0/P1 clearance.

Sources [Core loop](01-core-loop-and-time.md) · [Simulation architecture](02-simulation-architecture.md) · [Systems and interactions](18-systems-map.md) · [Formula reference](appendix-a-formulas.md) · [Schema reference](appendix-b-data-schema.md)

## E. Full economy, trade, and international finance

- [ ] **E01** Reconcile the launch 20-sector taxonomy, then implement input-output production, intermediate goods, inventories, bottlenecks, utilization, capital, productivity, technology, and investment.
  - [x] Reconcile the 24 draft categories to 20 launch sectors and map them to the eight slice sectors. Validate IDs, grouping, and documentation against the versioned catalog. [Launch catalog](../data/economy/launch-sectors-v1.json) · [Verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48721009628)
  - [x] Prototype intermediate inputs with proportional stock allocation, per-sector output constraints, and unused inventory. Verify conservation and ordering on synthetic recipes. [Verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48721291833)
  - [x] Benchmark synthetic 20-sector input allocation in 200 independent country models. Run inventory and output checks and record the batch timing. [Linux benchmark](https://github.com/hassanraza-ai/country_sim/actions/runs/48722011590)
  - [x] Settle manufacturing and construction inputs from carried stocks in The Green Transition. Reconcile inputs and reserved output with market supply, show bottlenecks, and restore stocks from saves. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48782245238) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48782245989)
  - [x] Let selected equipment and utility repairs restore capacity that carries into later months, depreciates, and survives a save. Show the gain on the policy card and the current investment in the sector report. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48783401966) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48783403547)
- [ ] **E02** Model labor participation, employment, wage adjustment, skills mismatch, migration, informality, prosperity, and distribution by household group.
  - [x] Adjust wages by sector in The Green Transition, track purchasing power, and pass real wage growth into household demand one month later. Restore the wage history from a save. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48782598135) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48782607337)
  - [x] Let labor participation respond to wages, unemployment, and Return-to-work services in The Green Transition. Reconcile the labor force and explain its contribution to unemployment after saving and loading. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48784735841) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48784735891)
  - [x] Track qualified workers in manufacturing, utilities, and extraction. Show when skills limit output and restore future training gains from saves. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48785944517) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48785945802)
  - [x] Reconcile real wage income by household group with the settled sector wage fund and consumer prices. Reproduce each group’s index from a save. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48786192565) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48786195325)
- [ ] **E03** Model demand, price and wage stickiness, CPI baskets, core and headline inflation, scarcity, expectations, business cycles, and shocks.
  - [x] Show separate core and headline inflation in The Green Transition. Explain core inflation with each included sector’s contribution and reproduce it from saves. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48782598135) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48782607337)
- [ ] **E04** Expand public finances to taxes and compliance, categorized spending, deficits, borrowing, debt service, fiscal constraints, and sovereign default.
  - [x] Charge 4.8% annual interest on outstanding debt in new Debt Trap campaigns. Reconcile the payment in monthly accounts, budget forecasts, and metric explanations. Check that old saves retain their previous fiscal rules. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48755424064) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48756248510)
  - [x] Show the primary balance before interest in The Debt Trap’s budget forecast and settled accounts. Check that the earlier interest-free rules still reconcile. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48759639153) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48759638994)
  - [x] Price debt risk into The Debt Trap above 14% of annualized output. Show the quote in forecasts and settled accounts. Resume version 25 saves at their fixed rate and verify replay under all 26 rules versions. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48774155738) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48774155742)
  - [x] Chart the primary balance and annual interest rate in The Debt Trap’s Why? screen. Reconcile each month’s contributors and restore the rate history from a save. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48774970819) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48774727366)
  - [x] Model income tax compliance in The Debt Trap. Reconcile assessed and collected tax in the budget and Why? screen, restore version 27 saves, and add glossary entries for the new fiscal terms. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48776694833) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48776694803)
  - [x] Set a borrowing limit in The Debt Trap and settle forced restructuring above it. Show budget headroom, debt write-down, and approval loss. Verify settlement, save recovery, and deterministic replay under the new and earlier rules. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48778557924) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48778557949)
- [ ] **E05** Add central-bank policy, credit and deposits, financial fragility, crisis response, capital markets, and policy transmission.
  - [x] Let players announce or maintain a central bank rate in The Green Transition. Apply the rate to demand one month later, explain the effect in the Budget and monthly report, and restore both announced and pending rates from saves. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48778668697) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48778670171)
  - [x] Settle deposits and loans from the central bank rate in The Green Transition. Apply a deposit-funded lending limit, explain the demand effect, and chart bank balances and the loan-to-deposit ratio. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48782129743) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48782129759)
  - [x] Track bank equity, retained earnings, and loan write-offs in The Green Transition. Apply a capital requirement alongside the deposit funding limit and reconcile the interacting systems over a full campaign. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48785693543) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48785429131)
- [ ] **E06** Implement comparative advantage, sector gravity, Armington substitution, shared market clearing, inventories, freight, logistics costs, critical imports, and supply-chain disruption.
  - [x] Let Green Transition factories import scarce inputs through existing bilateral routes. Reconcile imported materials, consumer shortages, and duties separately, and restore the flows and stocks from saves. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48785019377) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48785019364)
- [ ] **E07** Implement trade agreements and blocs, rules of origin, tariffs and quotas, subsidies, dispute mechanisms, embargoes and sanctions as abstract game mechanics, and their effects on partner relations.
- [ ] **E08** Implement balance of payments, exchange rates and regimes, reserves, capital flows, FDI, external debt, and currency crises.
- [ ] **E09** Build budget and banking controls, trade partners and flow maps, exposure and shortage reports, forecasts, economic indicators, and their explanations.
  - [x] Forecast income tax, import duties, spending, budget balance, and public debt for the queued plan. Show the estimate before the next demand shock is drawn. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48718520804) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48718521764)
  - [x] Report each partner’s share of import value, each sector’s import dependency and shortages, and the largest supplier by volume. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48719533879) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48719543235)
  - [x] Forecast the queued trade plan before the demand shock. Show imports, exports, duties, and sector shortages, and clear the preview when the tariff changes. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48782802136) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48782803562)
- [ ] **E10** Calibrate economy and trade against audited benchmarks. Validate identities, trade conservation, cross-system feedback, plausible ranges, and strategic trade-offs.

Sources [Economy](03-economy.md) · [Trade and finance](04-trade-and-finance.md) · [Formulas](appendix-a-formulas.md)

## P. Full politics and society

- [ ] **P01** Implement the supported regime types, legitimacy, institutions, state capacity, constitutional constraints, regional autonomy, and regime transitions.
- [ ] **P02** Expand parties, characters, factions, ideology, affinity, districts, weighted voter groups, campaign finance and polling, turnout, seat systems, and election explanations.
- [ ] **P03** Implement legislatures, cabinet and coalition formation, confidence votes, courts, legislation, implementation capacity, and institutional consequences.
- [ ] **P04** Model corruption, lobbying, interest groups, media, accountability, protest, civil-military relations, coups and secession as fictional game systems with explainable outcomes.
- [ ] **P05** Expand to 24 launch population groups. Model births, aging, mortality, households, internal and international migration, diaspora, and remittances.
- [ ] **P06** Model incomes, inequality, poverty, social mobility, education, skills, health, welfare, work and family, and crime and justice.
- [ ] **P07** Model culture, language, religion, media, civil society, social cohesion, and cultural change. Validate ethical representation and avoid deterministic stereotypes.
- [ ] **P08** Connect societal and political feedback to economy, culture, migration, stability, international influence, and player decisions. Calibrate and report contributors on the politics and society screens.

Sources [Politics](05-politics.md) · [Society and culture](06-society-and-culture.md) · [Systems map](18-systems-map.md)

## D. Diplomacy, intelligence, and conflict simulation

- [ ] **D01** Model bilateral relations, diplomatic reputation, recognition, claims, treaty terms and enforcement, organizations, membership, voting, and collective security.
- [ ] **D02** Model aid, statecraft, treaties and alliances, multilateral negotiation, soft power, diplomacy AI, crisis escalation, de-escalation, and mediation.
- [ ] **D03** Add abstract intelligence, visibility and uncertainty, counterintelligence, covert-action events and attribution. Validate AI information boundaries.
- [ ] **D04** Expand fictional force structure, readiness, doctrine, personnel, budgets, procurement, research, maintenance, and the planned launch unit roster.
- [ ] **D05** Resolve abstract land, air, and sea theater contests with logistics, morale, attrition, manpower, terrain, infrastructure, and replacement economics. Validate resource conservation and explain outcomes.
- [ ] **D06** Model abstract occupation, resistance, civilian and home-front effects, limited escalation and deterrence, intervention, and peace negotiation and enforcement.
- [ ] **D07** Add diplomacy and intelligence screens, treaty details, fog-aware maps, logistics overlays, military reports, AI evaluation, and balance and ethics review.

Sources [Diplomacy and intelligence](07-diplomacy-and-intelligence.md) · [War](08-war.md) · [Legal and ethics](15-legal-ethics-monetization.md)

## R. Environment and resources

- [ ] **R01** Implement energy sources, generation and grid capacity, fuel trade and shortages, resource reserves, extraction, depletion, and price feedback.
  - [x] Track finite extraction reserves in The Green Transition. Reconcile depletion with actual production, show when reserves cap extraction, and restore remaining reserves from saves. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48786369900) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48786371262)
  - [x] Dispatch wind and fuel-fired generation in The Green Transition. Reconcile grid limits, fuel inventories and imports, and supply shortages through replay. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48790632274) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48790944103)
- [ ] **R02** Implement agricultural yields, food supply, water use and stress, pollution, emissions, sector exposure, land constraints, and resource conflicts through the economic model.
  - [x] Reconcile and chart monthly emissions from thermal power, manufacturing, and agriculture. Preserve source attribution across save and replay. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48790707032) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48790712658)
  - [x] Add seasonal reservoir recharge, conservation and shortages that limit farm output. Verify forecasts, the food response and save recovery. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48790829487) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48790830647)
  - [x] Attribute local air pollution to thermal power and manufacturing. Reconcile dispersion and carryover and apply exposure to farm and factory output. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48791361439) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48791384201)
- [ ] **R03** Implement climate indicators, model uncertainty, mitigation, adaptation, disasters, warnings, temporary shocks, recovery, and cascading effects.
- [ ] **R04** Implement environmental policies, carbon and energy levers, resource and risk maps, historical charts, events, and balance and attribution checks.

Sources [Environment and resources](09-environment-and-resources.md) · [Formulas](appendix-a-formulas.md) · [Systems map](18-systems-map.md)

## K. Content, world data, and modding

- [ ] **K01** Audit datasets, license compatibility and redistribution, attribution and permissions. Record provenance, uncertainty, version, transformations, review, and corrections.
- [ ] **K02** Bind country and province IDs, borders, disputed territory presentation, calendars, and real demographic and economic ranges to a validated import pipeline.
- [ ] **K03** Define SQLite, JSON, localized strings, balance data, binary geometry, save versions, and schema migration rules. Build ETL tooling, spreadsheet or authoring tools, and data validation.
- [ ] **K04** Standardize country dossiers, parties, characters, policies, events, trade flows, and sources. Validate completeness, values, foreign keys, and sensitivity.
- [ ] **K05** Implement safe event trigger and effect data, event chains, cooldowns, scheduling, editor preview, batch checks, and narrative quality. Review the narrative and source reference catalog.
  - [x] Reject branching event catalogs when accumulated delays leave the last follow-up outside the campaign. [Verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48723686469)
- [ ] **K06** Author fictional characters and portraits, scenarios and alternate starts, events and policy families, newspapers, briefings, advisor text, examples, and glossary.
- [ ] **K07** Support data and event mods with namespacing, deterministic load order, compatibility, validation, save dependencies, distribution policy, and sample content. Gate advanced scripting separately.
- [ ] **K08** Provide the scenario editor, development data browsers, source credits, data correction workflow, and confidence or contested-data notes where applicable.
- [ ] **K09** Implement localization keys and tooling, terminology, fonts, plurals, pseudolocalization and translation QA. Deliver four languages in alpha and eight by launch.

Sources [Content, data and events](10-content-data-and-events.md) · [Data schema](appendix-b-data-schema.md) · [References and inspiration](appendix-c-references.md) · [Glossary](appendix-d-glossary.md) · [Licensing register](../SOURCES.md)

## U. Product interface and device readiness

- [ ] **U01** Implement responsive navigation, home map, nation and world dashboards, readable chart system, metric explanations, and the phased resolution presentation.
  - [x] Add a Screens menu to reach every available dashboard tab on narrow displays. Verify that it opens Foreign, indicates the current tab, and exposes Vote when the election is available. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48756733432) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48756741647)
- [ ] **U02** Implement the economy, politics, military, diplomacy, society, environment, decisions and inbox screens, including comparison and detail views.
- [ ] **U03** Implement scalable map geometry and LOD, map modes, camera input, labels, province selection, synthetic and real map comparisons, and tablet layouts.
  - [x] Zoom, pan, and reset the existing province map. Keep province selection and hit testing aligned after moving the camera. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48718369343) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48718373201)
- [ ] **U04** Implement tutorial, first-session scenarios and progressive onboarding, help, in-game glossary, news, accessibility onboarding, and advisor.
- [ ] **U05** Implement and test typography, scaled text, contrast, color-independent encodings, touch targets, screen-reader semantics, motion and audio options, localization expansion, gestures, notches, and back navigation.
  - [x] Offer persistent 100%, 125%, and 150% reading text in the Guide and scrollable dashboard details. Verify enlargement, layout, persistence when reopening the dashboard, and restoration of the default. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48720574405) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48720582253)
  - [x] Handle Android Back in the campaign. Close the top panel, preserve the current turn, and return to the map from dashboard tabs. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48721702134) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48721712564)
  - [x] Name campaign selectors and text fields for assistive technology. Verify that desktop and Android load the accessible names on each field. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48721878806) · [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48721879497)
- [ ] **U06** Deliver the art and audio system, ambient tracks and cues, assets and attribution, and device-appropriate memory and performance.
- [ ] **U07** Validate Android 9+ support, ARM64 release build, signed APK and AAB, offline operation, pressure recovery, background and resume, and low-end/flagship/tablet behavior.
  - [x] Install and launch the signed debug game on an Android 9 emulator. Verify campaign settlement, save recovery, election and replay parity with Linux. [Android 9 run](https://github.com/hassanraza-ai/country_sim/actions/runs/48722123281)
  - [x] Export the compact signed ARM64 playtest APK independently of the four-profile matrix. Verify its ABI, signature, and offline manifest. Run the campaign smoke check on the universal APK from the same build. [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48754546617) · [ARM64 playtest APK](https://github.com/hassanraza-ai/country_sim/actions/runs/48754546617/artifacts/16505238490)
- [ ] **U08** Verify cold startup under 3 seconds, warm startup under 1 second, peak memory under 1.2 GB, release APK under 150 MB, installed size under 250 MB, saves under 8 MB, and active battery drain under 8% per hour. Verify mid-tier turns under 2 seconds and 60 FPS, low-tier under 3 seconds and 30 FPS, and flagship turns under 800 ms.

Sources [UI and UX](11-ui-ux.md) · [Technology](12-technology.md) · [Performance targets](01-core-loop-and-time.md#11-turn-resolution-performance-budget)

## Q. Quality, balance, accessibility, and milestones

- [ ] **Q01** Calibrate plausible metrics and counterfactuals, record parameter ranges, and run 10,000 Monte Carlo campaigns with checked seeds and reproducible reports.
  - [x] Run 10,002 seeded Harbor Recovery campaigns across three tax strategies, record economic and political outcomes, and reproduce the full report byte for byte. [Balance sweep](https://github.com/hassanraza-ai/country_sim/actions/runs/48716961534)
- [ ] **Q02** Assert population, budget, trade, reserve, and seat identities, valid ranges, finite state, cross-system ownership, seeded golden results, and save/mod fuzzing.
  - [x] Reconcile populations, output, jobs, accounts, trade flows, governance spending, and seats across both slice scenarios. Reject altered or truncated saves and verify round-trip replay. [Verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48718920720)
  - [x] Reject incomplete policy mod records and duplicate JSON fields in both manifests and policy overrides. Verify that diagnostics name the offending input. [Verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48720978110)
  - [x] Save and resume a campaign under each of the 25 supported rules versions. Compare recovered and uninterrupted saves byte for byte, including The Green Transition and debt service. [Integrated replay verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48757106063)
- [ ] **Q03** Test difficulty, accessibility, onboarding, edge cases, AI exploits, dominant strategies, pacing, and deep campaign continuity across scenarios and devices.
  - [x] Run and reproduce 4,608 campaigns across both scenarios, three difficulty settings, both lengths, and three tax strategies. Record where the preferred tax policy changes with scenario and outcome. [Verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48721450203)
  - [x] Reproduce 6,912 campaigns across Harbor Recovery, The Debt Trap, and The Green Transition after adding interest to The Debt Trap. [Integrated balance sweep](https://github.com/hassanraza-ai/country_sim/actions/runs/48757106063)
  - [x] Count emergency restructurings by length, difficulty, and tax strategy in the deterministic balance sweep. All 384 full-length tax-relief campaigns in The Debt Trap restructured once. The baseline and tax-increase cohorts stayed within the limit. [Restructuring balance sweep](https://github.com/hassanraza-ai/country_sim/actions/runs/48778557924)
  - [x] Reproduce 2,304 Green Transition campaigns across three monetary stances, three difficulties, and both lengths. In full-length Normal campaigns, final monthly inflation averaged 0.27% with easing, 0.12% at the neutral rate, and 0.07% with tightening. [Monetary balance sweep](https://github.com/hassanraza-ai/country_sim/actions/runs/48779379627)
- [ ] **Q04** Operate issue triage, risk review, regression suites, performance monitoring, external playtesting, build reproducibility, and patch rollback.
- [ ] **Q05** Complete Alpha with integrated systems, a playable 10-year campaign, at least 20 full-detail countries within the larger world, 120 policies, 200 events, and zero game-breaking bugs.
- [ ] **Q06** Complete Beta content with 200 dossiers and 200 playable or AI-controlled countries, approximately 3,500 provinces, 220 policies, at least 600 events, 10 scenarios, and eight languages. Verify the planned 20 sectors, 24 groups, 40 military types, and 25 treaties or organizations.
- [ ] **Q07** Complete Monte Carlo and external balance passes, accessibility and localization, release-candidate soak, legal clearance, store preparation, P0 = 0, P1 below 50, and internal rating at least 4.4.
- [ ] **Q08** Validate launch crash-free sessions above 99.5% and refunds below the platform average. Track first-year targets of 4.4+ store rating, 85%+ positive reviews, 40%+ first-campaign completion, median sessions of 18+ minutes, 4+ weekly campaign sessions, and average turns under 2 seconds on 4 GB devices.

Sources [Balancing, QA and live operations](14-balancing-qa-and-liveops.md) · [Roadmap and gates](13-roadmap-team-budget.md#14-kpis--gates) · [Master scope and product goals](../README.md#8-what-success-looks-like)

## L. Legal, release, and post-launch

- [ ] **L01** Clear third-party data, software, art, audio, trademarks and title, scenario rights, credits, attribution, mod policies, and correction and takedown procedures.
- [ ] **L02** Complete sensitivity, fictional-character, inclusivity, and accessibility review. Handle controversial borders and events with provenance, neutral presentation, content controls, and rating guidance.
- [ ] **L03** Verify privacy and offline integrity. Publish privacy, accessibility, refund and relevant license or terms documents. Complete store Data Safety, rating, age and territory requirements where applicable.
- [ ] **L04** Sign and protect release keys, validate export and distribution requirements, produce signed AAB and APK, configure internal and staged tracks, and prepare rollback.
- [ ] **L05** Implement a premium upfront purchase, transparent regional pricing, demo, substantive optional expansions, and free fixes. Audit against ads, energy gates, pay-to-win, loot boxes, data sales, and recurring access requirements.
- [ ] **L06** Prepare store listing, trailer, screenshots, press kit, community and support, launch discount, certification, and a four-week soft launch in the proposed Canada, Australia, and Philippines markets. Gate global release on stability, reviews, pricing, and approvals.
- [ ] **L07** Run weekly stability fixes during month one, monthly balance releases, release notes and rollback, maintained saved-game compatibility, community triage, and opt-in diagnostics if approved.
- [ ] **L08** Deliver free events, policies, regions, QoL, performance and accessibility improvements, and the base mod tools on the post-launch cadence.
- [ ] **L09** Evaluate and deliver planned post-launch packs and Mod Kit+ in order of approved scope. Track Future Shock, The Long War, Green Century, Rise of the South, and City Lights.
- [ ] **L10** Stage the PC/Steam port, community scenarios, custom world generation, region editing, expanded sector and population models, and later console or multiplayer research at their respective gates.

Sources [Legal, ethics and monetization](15-legal-ethics-monetization.md) · [Launch and post-launch roadmap](13-roadmap-team-budget.md#7-phase-4--launch-8-weeks) · [Live operations](14-balancing-qa-and-liveops.md) · [Sources and licenses](../SOURCES.md)

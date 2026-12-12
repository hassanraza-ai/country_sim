# Vertical slice

**Harbor Recovery** begins in January 2025 in Lydora, a fictional mid-income parliamentary democracy. After a trade slowdown, the player has twelve monthly turns to stabilize jobs and the budget before an election. The slice begins with a fictional dataset to let us test the loop while country-data licensing and sourcing are audited.

## Design contract

Each month gives the player a briefing, decisions with costs, and a report that traces the results back to the decisions and changes in the world. Play is offline. A scenario seed and a recorded sequence of decisions reproduce the same outcome within a simulation version. Saves preserve decisions in progress and completed turns.

The full slice needs a map, a budget and policy screen, a monthly newspaper, explanations for key metrics, one election cycle, and one abstract logistics-driven conflict. The initial targets are twelve provinces, eight sectors, six population groups, forty policies, and thirty events. Cut province count, event count, and policy count in that order if the slice misses its schedule. Defer intelligence, expanded culture systems, and additional languages before compromising the monthly loop, metric explanations, the election, logistics, or saves.

Validate the slice with a 45-minute offline session on a mid-range Android phone. Aim for turn resolution under 500 ms, three cause-and-effect chains understood by players, and seven out of ten playtesters wanting to continue.

## First greybox

The desktop dashboard lets the player set monthly income tax and resolve a full year. Tax changes trade short-run demand for revenue. The report accounts for changes in output and debt. All economic values use fictional monetary units. Scenario inputs are stored in [harbor-recovery.json](../data/scenarios/harbor-recovery.json).

The dashboard now tracks production and jobs across eight sectors. Tax changes shift demand, while capacity and available labor determine how much of it businesses can meet. The report shows employment, unemployment, consumer prices, and unfilled demand. Six voter groups react to employment, prices, fiscal balance, and taxes. A December election allocates a 100-seat legislature among three parties. Lydora trades with fictional Northshore and Eastmark. Foreign orders support domestic production, while imported goods fill some local shortages and raise tariff revenue. Earlier saves resume under their original rules.

Players can spend campaign credits before the December vote, then negotiate a majority or stand aside. The [election and handover](05-politics.md#88-harbor-recovery-election) determine who takes office at the end of the slice.

New campaigns adjust Lydora's agricultural capacity during planting and harvest. April reduces capacity by 6%, August increases it by 4%, and September increases it by 8%. Summer utilities demand is 6% above baseline in July and 8% above baseline in August. The summer adjustment falls away in September while other demand changes carry forward. The Policies screen shows upcoming seasonal changes and the monthly report records the changes that applied. Campaigns saved under earlier rules keep the rules they started with.

The Budget screen forecasts income tax, import duties, total revenue, spending, the budget balance, and public debt for the queued plan. It uses the same economy and trade calculations as settlement with the next demand shock set to zero. The forecast leaves the current month and queued decisions intact.

New campaigns start with 8 political capital and have a reserve cap of 30. At the end of a month, Lydora recovers 2 capital and earns 1 additional point for every full third of the approval range from 50 to 100. Each month opens with 7 administrative capacity. Programs, diplomatic orders, and available West Ridge orders share those two resources. The Policies and Budget screens tally commitments as orders change and show any shortfall that blocks the turn. The monthly report records capital spent and recovered and capacity used. Tax, tariff, event, and campaign choices keep their existing costs. Earlier saves continue under their original rules.

The Policies screen lets players schedule one program for each future month. Booking moves the selected program out of this month's draft. Players can replace or cancel a booking and can choose a different program when a booking comes due. Scheduled programs draw against that month's government resources when they run.

Cabinet opens from Policies. The Finance, Industry, and Public Services ministers each offer two tasks, and each minister can take one task per month. Assignments can be replaced or cleared before resolution. Tasks share political capital and administrative capacity with the rest of the plan. Competence determines how much of the forecast savings, sector demand growth, or temporary capacity the task delivers. The monthly report records completed tasks, and Budget shows their net spending.

The Foreign screen can book one diplomatic order for each future month. A booking uses government resources when it comes due. The game then checks relations, sanctions, and treaties in force. If a booking is blocked, the Foreign screen explains why. Players can cancel it or queue a different order for that month, and saves preserve outstanding bookings.

Policies can book extra supplies or a ceasefire proposal for a specific day of the fictional West Ridge dispute. There is one booking per month. Extra supplies begin on the booked day and last through that month's remaining daily ticks. A ceasefire proposal uses the dispute's state on that day. Players can replace or cancel bookings, or select an immediate order for the month. Settlement skips any order that has yet to run without charging its costs and clears later bookings. The conflict report records whether the month's booking ran.

Ending a month displays the month being resolved and locks controls until the results are saved. The simulation and both checkpoint writes run off the Godot UI thread. The dashboard publishes the completed snapshot between resolution and the after-turn checkpoint. The report shortcut opens the settled accounts. If a queued decision becomes unavailable, the dashboard keeps the current month open and asks the player to review their choices.

**New campaign** in Nation or Saves opens Harbor Recovery setup. The twelve-month campaign votes in December and the six-month campaign votes in June. Easy starts with 20 political capital and reduces demand shocks by 30%. Normal uses 8 and the original volatility. Hard starts with 5 and increases demand shocks by 30%. Saves retain both settings, and restarting repeats the current settings.

Nation tracks three Harbor Recovery objectives. Increase monthly output by at least 3%, deliver at least one balanced monthly budget, and form the next government as the incumbent party. The optional No Borrowing challenge adds a fourth objective to finish at or below opening public debt. After the handover, Vote reports the outcome of each objective. Saved campaigns retain the challenge setting and reconstruct objective results from their settled history.

The Debt Trap is a second Lydora scenario. It begins with 164 public debt and 21.10 in monthly operating costs. It asks players to balance two monthly budgets, hold debt at or below its opening level, grow output by 2%, and form the next government. It uses the same map, event catalog, and calendar options as Harbor Recovery.

The completed handover includes a Legacy Report with six equally weighted dimensions and their points. Prosperity uses output growth and unemployment. Freedom uses elected representation and civilian handover. Security uses the West Ridge settlement and readiness. Influence uses bilateral relations and agreements. Culture uses exchanges and cultural agreements. Sustainability uses debt and balanced monthly accounts in Harbor Recovery and The Debt Trap. The Green Transition also scores emissions per 100 units of output and the agricultural reservoir buffer, averaging each across settled months. The overall score applies the selected difficulty multiplier and adds 0.5 points per achieved objective. Saves reconstruct the report from the campaign history. [Environmental scoring rules](appendix-a-formulas.md#131-dimension-scores)

Why? identifies the system that owns each metric, the month, and the campaign rules version. Opening values come from the scenario. Settled values identify whether the recorded contributors reconcile to the displayed total or change. Save recovery reproduces the same history and provenance.

Export save diagnostics in Saves writes `save-diagnostics.json` in the app's local data folder and copies the report to the clipboard. It records each slot's availability, whether recovery would use a backup, the save rules version, campaign month, checkpoint phase, and file size.

The three numbered manual slots can be renamed from Saves. Names persist separately from the campaign files. Clearing a name restores its original numbered label.

Turn refreshes reuse the province map and world pickers while their lists are unchanged. The selected country's dossier updates with the new economy or government. Loading an older campaign with a smaller roster rebuilds the controls.

Use the map's zoom buttons, the mouse wheel, or a two-finger pinch to change the view. Drag a zoomed map to inspect another province, and use Fit map to return to the full view. Province taps and the province picker use the same selection in every map mode.

The [Android export and emulator checks](android-validation.md) cover APK launch, save/load, and backup recovery. The current headless benchmarks measure the economy tick and an 8 MiB save-format workload. The rendering spike covers a synthetic province map and chart. Physical device measurements remain in the [execution plan](16-first-90-days.md).

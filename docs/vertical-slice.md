# Vertical slice

**Harbor Recovery** begins in January 2025 in Lydora, a fictional mid-income parliamentary democracy. After a trade slowdown, the player has twelve monthly turns to stabilize jobs and the budget before an election. The slice begins with a fictional dataset to let us test the loop while country-data licensing and sourcing are audited.

## Design contract

Each month gives the player a briefing, decisions with costs, and a report that traces the results back to the decisions and changes in the world. Play is offline. A scenario seed and a recorded sequence of decisions reproduce the same outcome within a simulation version. Saves preserve decisions in progress and completed turns.

The full slice needs a map, a budget and policy screen, a monthly newspaper, explanations for key metrics, one election cycle, and one abstract logistics-driven conflict. The initial targets are twelve provinces, eight sectors, six population groups, forty policies, and thirty events. Cut province count, event count, and policy count in that order if the slice misses its schedule. Defer intelligence, expanded culture systems, and additional languages before compromising the monthly loop, metric explanations, the election, logistics, or saves.

Validate the slice with a 45-minute offline session on a mid-range Android phone. Aim for turn resolution under 500 ms, three cause-and-effect chains understood by players, and seven out of ten playtesters wanting to continue.

## First greybox

The desktop dashboard lets the player set monthly income tax and resolve a full year. Tax changes trade short-run demand for revenue. The report accounts for changes in output and debt. All economic values use fictional monetary units. Scenario inputs are stored in [harbor-recovery.json](../data/scenarios/harbor-recovery.json).

The next technical gates are Godot .NET export on Android, the map and monthly-tick benchmarks, and the save-format spike. Sector production, employment, elections, events, and the rest of the full slice follow the [execution plan](16-first-90-days.md).

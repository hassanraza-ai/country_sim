# SOVEREIGN project board

Development board for the offline country simulation prototype.

## Workflow

```mermaid
flowchart LR
    A["Set policy"] --> B["Advance a month"] --> C["Read economic and voter indicators"] --> D["Review the election"]
```

Set policy → Advance a month → Read economic and voter indicators → Review the election.

## Kanban snapshot

Updated December 12, 2026. The [development checklist](development-checklist.md) records completion evidence and acceptance criteria.

| Area | Available on main | Open gate |
| --- | --- | --- |
| Playable slice | Harbor Recovery, The Debt Trap, and The Green Transition. The opening tutorial is available in English and French. | Observe external playtest sessions and use the evidence at the slice review. [S18 protocol](s18-playtest.md) |
| Android | Signed ARM64 playtest APK and emulator checks for backgrounding, save recovery, and cross-platform replay. | Measure readability and turn latency on physical phones and a tablet. [S19 protocol](android-validation.md#physical-device-check) |
| Full-world simulation | Shared-market benchmark with 200 synthetic countries and deterministic replay. | Integrate a full-world campaign tick and measure it on mid-range Android. [V05 fixture](technical-spikes.md#integrated-world-fixture) |

The [Actions page](https://github.com/hassanraza-ai/country_sim/actions) shows running and completed checks. Use the [issue tracker](https://github.com/hassanraza-ai/country_sim/issues) for playtest feedback and bugs.

## Project links

[Development documents](index.md) · [System map](18-systems-map.md)

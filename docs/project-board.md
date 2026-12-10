# SOVEREIGN project board

Development board for the offline country simulation prototype.

## Workflow

```mermaid
flowchart LR
    A["Set policy"] --> B["Advance a month"] --> C["Read economic and voter indicators"] --> D["Review the election"]
```

Set policy → Advance a month → Read economic and voter indicators → Review the election.

## Kanban snapshot

Updated December 10, 2026. Review links show live status. Suggested work represents priorities for consideration.

| Available on main | In review | Suggested next |
| --- | --- | --- |
| [Harbor Recovery greybox and save flow](../README.md#development) | [Physical Android device checks and offline playtesting](development-checklist.md) are pending. | Run the verification script and check that the save round trip preserves month and policy. |

## Project links

[Development documents](index.md) · [System map](18-systems-map.md)

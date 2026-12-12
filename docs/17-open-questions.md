# 17 — Open Questions & Decisions to Resolve

> A plan is stronger when it admits what it does not know. These are the unresolved decisions that will shape the game. Each has options, tradeoffs, and a recommendation. Resolve them during Discovery and the Vertical Slice.

## 1. Turn Structure

**Question:** Monthly turns with daily war sub-ticks, or weekly turns?

| Option | Pros | Cons |
|---|---|---|
| Monthly (recommended) | Fast campaigns, mobile-friendly, clear reports | Less granular politics |
| Weekly | More granular, better for crises | 4× turns, slower campaigns, report fatigue |
| Hybrid | Monthly macro + weekly crisis mode | Complexity |

**Recommendation:** Monthly, with daily sub-ticks for war and weekly for pandemics/finance. Revisit after playtest.

## 2. Real Countries vs Fictional World

**Question:** Use real countries and data, or a fictional world?

| Option | Pros | Cons |
|---|---|---|
| Real (recommended) | Authenticity, instant recognition, data | Sensitivity, legal, outdated |
| Fictional | Freedom, no sensitivity | Less relatable, more content work |
| Hybrid | Real geography, fictional politics | Complexity, best of both |

**Recommendation:** Real geography and statistics, fictional leaders and parties. Offer a fictional world generator as an option.

## 3. Simulation Depth vs Performance

**Question:** How many sectors and groups can a mid-range phone handle?

| Option | Sectors | Groups | Risk |
|---|---|---|---|
| Lean | 8 | 6 | May feel shallow |
| Standard (recommended) | 20 | 24 | Balanced |
| Deep | 27 | 60 | Performance risk |

**Recommendation:** 20/24 at launch, with LOD and optional "deep detail" for player country. Profile early.

## 4. Economy Model

**Question:** Behavioral equations or full CGE/DSGE?

| Option | Pros | Cons |
|---|---|---|
| Behavioral (recommended) | Fast, legible, tunable | Less theoretically pure |
| CGE | Consistent, rigorous | Opaque, slow, fragile |
| DSGE | Academic credibility | Overkill, unstable, hard to explain |

**Recommendation:** Behavioral with input–output and Armington trade. No full CGE/DSGE.

## 5. War Model

**Question:** Lanchester/salvo abstraction or a more detailed operational model?

| Option | Pros | Cons |
|---|---|---|
| Lanchester/salvo (recommended) | Fast, understandable, scalable | Less tactical flavor |
| Operational hex/counter | Tactical depth | Performance, UI complexity, scope |
| Hybrid | Strategic + tactical battles | Big scope |

**Recommendation:** Theater/province-level with Lanchester/salvo and logistics. No tactical battles at launch.

## 6. AI Approach

**Question:** Utility AI, behavior trees, or learned models?

| Option | Pros | Cons |
|---|---|---|
| Utility AI (recommended) | Explainable, tunable, no training | Can be predictable |
| Behavior trees | Structured | Brittle, hard to scale |
| ML | Adaptive | Opaque, data-hungry, offline constraints |

**Recommendation:** Utility AI with personality, memory, and noise. No ML at launch.

## 7. Narrative Generation

**Question:** Hand-written, template-based, or LLM-generated?

| Option | Pros | Cons |
|---|---|---|
| Hand-written + templates (recommended) | Quality, control, offline | Content volume |
| LLM at runtime | Variety | Offline, cost, safety, determinism |
| Hybrid (LLM offline for drafts) | Speed | Review burden |

**Accepted.** Write scenario introductions, event briefings and choices, character biographies, advisor lines, and glossary definitions as authored content. Use templates for newspapers and routine reports, with values taken from the settled turn. Any AI-assisted drafts go through editorial review before inclusion. The shipped game uses local content and deterministic templates. [Event and narrative design](10-content-data-and-events.md)

Before shipping a content change, check that each reachable branch reads coherently, the preview matches the settled consequences, and report values agree with the simulation. Review how the writing represents people, groups, and historical inspirations. Verify revised text in each supported locale where it appears. [Sensitivity and attribution requirements](15-legal-ethics-monetization.md)

## 8. Multiplayer

**Question:** Include multiplayer at launch?

| Option | Pros | Cons |
|---|---|---|
| No (recommended) | Focus, offline, scope | Less social |
| Async | Nice-to-have | Server, cheating, complexity |
| Real-time | Exciting | Huge scope, netcode |

**Accepted.** Launch as an offline single-player game. The post-launch roadmap reserves research time for asynchronous multiplayer. That research will evaluate turn exchange, save compatibility, and the cost of operating and supporting the feature before a release decision. [Launch scope](00-vision-and-scope.md) · [Post-launch roadmap](13-roadmap-team-budget.md#15-post-launch-roadmap)

## 9. Monetization

**Question:** Premium, free-to-play, or subscription?

| Option | Pros | Cons |
|---|---|---|
| Premium (recommended) | Aligns incentives, respects players | Lower reach |
| F2P + ads/IAP | Reach | Undermines depth, ads in sim |
| Subscription | Recurring | Churn, always-online |

**Recommendation:** Premium with free demo and paid expansions. No ads, no pay-to-win.

## 10. Map Fidelity

**Question:** Real admin-1 provinces or a hex grid?

| Option | Pros | Cons |
|---|---|---|
| Real provinces (recommended) | Authenticity, recognition | Data work, irregular shapes |
| Hex grid | Clean simulation, war | Less recognizable |
| Hybrid | Real borders + hex war | Complexity |

**Recommendation:** Real admin-1 polygons for politics/economy; abstract war at province level.

## 11. Language & Localization

**Question:** Which languages at launch?

**Recommendation:** English, Spanish, Portuguese (BR), French, German, Russian, Simplified Chinese, Japanese. Add Arabic, Hindi, Korean, Turkish post-launch based on demand.

## 12. Content Rating

**Question:** Target PEGI 12 or 16?

**Recommendation:** PEGI 12/ESRB T with abstract violence and mature themes. Provide content toggles. Re-evaluate after certification.

## 13. Save Compatibility

**Question:** Guarantee save compatibility across all updates?

**Accepted.** Within a major release, supported standard campaigns must remain playable after an update. A release can keep the original rules or use a tested migration. Major releases will identify supported save versions and any upgrade steps in their release notes. If Ironman ships, its saves will be pinned to their original rules.

Current playtest builds read base-game save rules versions 1 through 59. Versions 1–4 restore by replaying recorded decisions. Versions 5–59 carry snapshots and retain their original rules when continued. An older build rejects a save from a newer rules version and leaves the file available for a compatible build. The compatibility tests restore a checkpoint and compare the finished campaign against an uninterrupted run for every supported rules version. [Save format](adr/0003-save-format.md) · [Compatibility tests](../tests/CampaignSaveTests.cs)

## 14. Modding Scope

**Question:** JSON-only or full scripting?

**Accepted.** Launch mods use validated JSON for content and the declarative trigger and effect rules. Each package declares its schema version, package identity, and compatible base-content version. The loader will report unsupported versions and conflicting edits. A modded campaign must record its ordered package IDs, versions, and content digests so replay can require the same content. Changes to an accepted schema need a versioned reader or a tested migration.

The existing policy validator accepts schema 1 against Harbor Recovery content version 1. The package manager and save dependencies are tracked under K07. The v1.1 milestone can evaluate sandboxed scripting after the data-mod format and compatibility checks ship. [Mod format and roadmap](10-content-data-and-events.md#6-modding--user-content) · [Current sample package](../data/mods/example-port-repairs.json)

## 15. Scope of Intelligence

**Question:** How detailed should espionage be?

| Option | Pros | Cons |
|---|---|---|
| Light (recommended) | Adds flavor, fog of war | Less depth |
| Deep | Intrigue, proxy wars | Complexity, UI |
| None | Simpler | Missed fantasy |

**Recommendation:** Light-to-medium: estimates, 8 operations, exposure risk. Expand post-launch.

## 16. Nuclear Weapons

**Question:** Allow nuclear use?

**Recommendation:** Yes, but rare and catastrophic. Strong taboo, reputation destruction, game-over risks. Abstracted, never graphic.

## 17. Historical Scenarios

**Question:** Include pre-2025 scenarios?

**Recommendation:** Launch with 2025 sandbox + 10 contemporary scenarios. Add historical packs post-launch (Cold War, decolonization, 2008 crisis).

## 18. Platform Expansion

**Question:** PC/console?

**Recommendation:** PC port in v1.1 (same engine), console later if demand. Mobile-first design, but UI scales.

## 19. Team Size

**Question:** Lean (4) or full (8)?

**Recommendation:** 6–8 for 18 months; lean 4 for 24 months. Do not go below 4 for this scope.

## 20. The Biggest Unknown

**Question:** Will players tolerate this much complexity on a phone?

**Recommendation:** The vertical slice answers this. If 7/10 playtesters want more after 45 minutes, proceed. If not, simplify the UI, not the simulation.

---

## Decision Log Template

```
### ADR-XXX: [Title]
- Date:
- Status: proposed / accepted / superseded
- Context:
- Decision:
- Consequences:
- Alternatives considered:
```

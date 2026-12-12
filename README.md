# SOVEREIGN
### The Living Country Simulator — Master Plan v1.0

> **Working title:** SOVEREIGN
> **Platform:** Android first (offline APK/AAB), PC/tablet later
> **Genre:** Grand strategy / political-economic simulation
> **Session:** 10–30 minutes, one month per turn
> **Campaign:** 10–40 hours, 20–100 in-game years
> **Business model:** Premium, one-time purchase. No ads. No pay-to-win. No always-online.
> **Status:** Planning draft — December 2026

---

## Android playtest

The playable build includes three scenarios. **Harbor Recovery** introduces governing Lydora, **The Debt Trap** adds pressure from debt and interest, and **The Green Transition** lets you manage wind, solar, hydro, and fuel-fired generation through drought and grid stress. Fund new solar capacity or cap thermal emissions, and use battery or grain reserves to prepare for shortages.

Download the latest [signed ARM64 playtest build](docs/android-validation.md#physical-device-check). The universal build appears as `sovereign-android-debug` in the **Artifacts** section of a successful [Android workflow run](https://github.com/hassanraza-ai/country_sim/actions/workflows/android.yml). Extract the ZIP and install the APK on your device. See the [playtest guide](docs/s18-playtest.md) for feedback instructions.

## Development

The first greybox is **Harbor Recovery**, a one-year scenario in Lydora. Set income tax and use the monthly report to track output, jobs, prices, and public debt. Set import tariffs and track exports, imports, and duties with two trading partners. Six voter groups react to those outcomes and vote in a three-party election at the end of the year. Inspect 12 Lydoran provinces, follow the economy of 20 AI countries, and read Lydora’s country dossier.

Install the .NET 8 SDK and the [Godot 4.6.3 .NET editor](https://godotengine.org/download/archive/4.6.3-stable/). From the repository root, run:

```sh
./tools/verify.sh
```

Open `game/project.godot` in the .NET editor and press **F6** with `Dashboard.tscn` open or **F5** to run the project. The core tests also run on their own with `dotnet test tests/Sovereign.Core.Tests.csproj -m:1`.

**Save Campaign** preserves the current month and the selected tax policy. **Load Campaign** resumes the saved game and recovers the previous save if the latest file is damaged. The slot is stored on the device.

Use the [development checklist](docs/development-checklist.md) to track the plan in dependency order. See the [development documents](docs/index.md) for the slice scope, decisions, and technical gates. Work on feature branches and use pull requests into `main` once the initial scaffold is in place.

---

## 1. The Pitch

You are the permanent institution behind a nation — not a single president, but the accumulated will of a state. Steer its economy, negotiate its politics, manage its alliances, command its wars, and shape its culture across decades.

**SOVEREIGN is a deterministic, offline, systems-first country simulator.** Every number on screen is produced by a model you can inspect. Every policy has a cost, a delay, a constituency, and a side effect. Every war is fought with logistics, morale, and production — not a dice roll. Every election is won group by group, district by district. Every culture is a living thing that changes how your country behaves.

**Tagline:** *Every number has a cause. Every choice has a cost.*

---

## 2. Why This Game Should Exist

Existing country simulators fall into three camps:

| Camp | Examples | What they do well | What they miss |
|---|---|---|---|
| Spreadsheet politics | Democracy 4, President Simulator | Policy breadth, causal chains | Economy is shallow; world is static |
| Economic grand strategy | Victoria 3, Capitalism Lab | Production, markets, pops | Politics and culture are abstractions |
| Text/narrative politics | Suzerain, NationStates | Character, dilemmas | No systemic simulation underneath |
| Mobile map painters | Nations: Country Simulator, Country Sim | Accessibility, conquest fantasy | Almost no internal society or economy |

**SOVEREIGN's gap:** a mobile-first game with *Victoria-grade economic plumbing*, *Democracy-grade policy causality*, *Suzerain-grade human stakes*, and a *living world* of 200 AI countries — all offline, deterministic, and legible.

The core innovation is **legibility at depth**. Most deep sims are opaque. Most legible sims are shallow. SOVEREIGN ships a **"Why?" inspector** on every metric, a **turn newspaper** that explains the month, and a **causal graph** that shows the chain from decision to outcome.

---

## 3. Design Pillars

### Pillar 1 — Legible Depth
The simulation may be complex; the *interface* must never be. Every metric exposes its top drivers, their weights, and their history. No hidden modifiers. No "because the designer said so."

### Pillar 2 — A Living World
All 200 countries simulate simultaneously at varying levels of detail. Trade flows reroute. Elections change alliances. Droughts become food crises become riots become coups. The world does not wait for the player.

### Pillar 3 — Consequences Over Time
Policies have implementation lags, sunk costs, path dependence, and unintended consequences. A subsidy today is a fiscal cliff in five years. A war won today is a radicalized generation in twenty.

### Pillar 4 — Human Stakes
Ministers have agendas. Rivals have memories. Foreign leaders have personalities. The monthly newspaper, cabinet scenes, and crisis calls turn systems into stories.

### Pillar 5 — Respect the Player
Offline. Pause anytime. Save anytime. No ads, no energy timers, no loot boxes, no data harvesting. One purchase, complete game. Moddable. Accessible.

---

## 4. The Core Loop (30 seconds)

```
┌─────────────────────────────────────────────────────────────┐
│  1. BRIEFING          Read the monthly report, events,      │
│     (2–5 min)         crises, and advisor warnings.         │
├─────────────────────────────────────────────────────────────┤
│  2. GOVERN            Set budget, pass policies, appoint    │
│     (5–20 min)        ministers, negotiate, issue orders.   │
├─────────────────────────────────────────────────────────────┤
│  3. RESOLVE           End turn. Watch the month simulate:   │
│     (5–20 sec)        markets, elections, battles, protests.│
├─────────────────────────────────────────────────────────────┤
│  4. CONSEQUENCES      Read the newspaper, approval shifts,  │
│     (2–5 min)         world reactions, new problems.        │
└─────────────────────────────────────────────────────────────┘
```

**Win condition:** There is no single win. You build a **Legacy Score** across six dimensions — Prosperity, Freedom, Security, Influence, Culture, Sustainability — and try to leave a nation stronger than you found it. Scenarios add explicit objectives. Ironman mode adds permanent failure states.

---

## 5. Scope at a Glance

| Dimension | MVP (Vertical Slice) | v1.0 Launch | Post-Launch |
|---|---|---|---|
| Countries simulated | 1 playable + 20 AI | 200 playable/AI | Custom world generator |
| Provinces | 12 | ~3,500 (admin-1) | Hex/region editor |
| Economic sectors | 8 | 20 | 27 (full ISIC) |
| Population groups | 6 | 24 (age × class × region) | 60+ with culture |
| Policies | 40 | 220 | 400+ via mods |
| Events | 30 | 600+ | 1,500+ |
| Military unit types | 6 | 40 | 80 |
| Treaties / orgs | 4 | 25 | 40 |
| Languages | English | 8 | Community |
| Save size | < 2 MB | < 8 MB | — |
| Turn time (mid-range phone) | < 300 ms | < 2 s | < 1 s |
| APK size | < 60 MB | < 150 MB | Modular packs |

For the vertical-slice playtest, Android APKs over 60 MB are acceptable. Record the measured APK size during S19.

---

## 6. Document Map

Read in this order:

| # | Document | What it covers |
|---|---|---|
| 00 | [Vision & Scope](docs/00-vision-and-scope.md) | Fantasy, audience, pillars, platform constraints, anti-goals |
| 01 | [Core Loop & Time](docs/01-core-loop-and-time.md) | Turn structure, phases, pacing, win/loss, difficulty, scenarios |
| 02 | [Simulation Architecture](docs/02-simulation-architecture.md) | LOD, data-oriented design, determinism, save system, modding, AI |
| 03 | [Economy](docs/03-economy.md) | Production, labor, prices, finance, fiscal policy, central bank, inequality |
| 04 | [Trade & Finance](docs/04-trade-and-finance.md) | Gravity/Armington trade, tariffs, supply chains, currency, capital flows |
| 05 | [Politics](docs/05-politics.md) | Institutions, parties, elections, coalitions, legislation, corruption, coups |
| 06 | [Society & Culture](docs/06-society-and-culture.md) | Demography, class, ethnicity, religion, education, health, media, culture |
| 07 | [Diplomacy & Intelligence](docs/07-diplomacy-and-intelligence.md) | Relations, treaties, orgs, sanctions, espionage, soft power |
| 08 | [War](docs/08-war.md) | Force generation, Lanchester/salvo combat, logistics, occupation, nuclear |
| 09 | [Environment & Resources](docs/09-environment-and-resources.md) | Energy, climate, resources, disasters, green transition |
| 10 | [Content, Data & Events](docs/10-content-data-and-events.md) | Country dataset, event DSL, narrative, scenarios, modding |
| 11 | [UI / UX](docs/11-ui-ux.md) | Mobile-first layout, map modes, charts, "Why?", onboarding, accessibility |
| 12 | [Technology](docs/12-technology.md) | Engine choice, architecture, data formats, performance, build pipeline |
| 13 | [Roadmap, Team & Budget](docs/13-roadmap-team-budget.md) | Milestones, staffing, costs, schedule, risks |
| 14 | [Balancing, QA & Live Ops](docs/14-balancing-qa-and-liveops.md) | Calibration, Monte Carlo, testing, telemetry, patches |
| 15 | [Legal, Ethics & Monetization](docs/15-legal-ethics-monetization.md) | Data licenses, real-world sensitivity, privacy, ratings, pricing |
| 16 | [First 90 Days](docs/16-first-90-days.md) | Concrete execution plan, spikes, milestones, role assignments |
| 17 | [Open Questions](docs/17-open-questions.md) | Unresolved decisions, options, recommendations |
| 18 | [Systems Map](docs/18-systems-map.md) | Dependency graph, interaction matrix, feedback loops |
| A | [Formula Reference](docs/appendix-a-formulas.md) | Every core equation in one place |
| B | [Data Schema](docs/appendix-b-data-schema.md) | Country, province, party, firm, event schemas |
| C | [References & Inspiration](docs/appendix-c-references.md) | Sources, further reading, comparable games |
| D | [Glossary](docs/appendix-d-glossary.md) | 200+ terms across all domains |
| — | [Data Sources & Licenses](SOURCES.md) | License matrix, attribution, provenance log template |

---

## 7. The Ten Decisions That Define the Game

These are the load-bearing choices. Everything else follows from them.

1. **Monthly turns, not real-time.** Mobile players need clean sessions. A month is long enough for economies to move, short enough for a crisis to feel immediate. Wars and crises resolve in daily sub-ticks.
2. **Deterministic simulation with seeded RNG.** Same seed + same inputs = same world. Enables replays, bug reports, competitive scenarios, and reliable saves.
3. **Level-of-detail (LOD) simulation.** Player country and great powers run at full fidelity; the rest of the world runs at reduced fidelity but still moves. This is how 200 countries fit on a phone.
4. **A real production economy, not modifier stacking.** Inputs, labor, capital, energy, intermediates, prices, and trade. No "+10% GDP" buttons without a mechanism.
5. **Politics is group-based, not a single approval bar.** Coalitions of voters, parties, regions, and interest groups. Elections are won and lost in specific places for specific reasons.
6. **War is logistics and morale first, tactics second.** Lanchester/salvo models, supply lines, fuel, ammunition, readiness, and war weariness. No doomstacks.
7. **Culture is a stat that changes behavior.** Values affect fertility, corruption tolerance, protest thresholds, entrepreneurship, military morale, and diplomatic affinity — not just flavor text.
8. **The world is alive.** AI countries have goals, personalities, memories, and alliances. They trade, sanction, spy, and fight without the player.
9. **Everything is inspectable.** Every metric has a "Why?" panel with contributors and history. The simulation is the product.
10. **Premium, offline, complete.** No ads, no energy, no always-online, no data collection. The APK you buy is the game you own.

---

## 8. What Success Looks Like

**Player experience:**
- "I understand why my country is failing, and I have three plausible ways to fix it."
- "I lost the election because I ignored the farmers — and I saw it coming."
- "My war stalled because I ran out of artillery shells, not because of a bad roll."
- "The world changed while I was focused on my budget."

**Product metrics (first 12 months):**
- 4.4+ store rating, 85%+ positive reviews
- 40%+ of players finish their first 10-year campaign
- Median session 18+ minutes, 4+ sessions/week during a campaign
- < 0.5% crash rate, < 2 s average turn on 4 GB devices
- Refund rate below platform average

---

## 9. Start Here

If you are a developer, read **02 (Architecture)** and **12 (Technology)** first, then the domain you are building.

If you are a designer, read **01 (Loop)**, **03 (Economy)**, **05 (Politics)**, and **08 (War)**.

If you are a producer, read **13 (Roadmap)** and **14 (Balancing)**.

If you are an artist or writer, read **06 (Culture)**, **10 (Content)**, and **11 (UI)**.

---

*This plan is a living document. Every number is a starting hypothesis, not a promise. The vertical slice exists to prove or kill the hypotheses before the full build.*

## Project status

See the [workflow and Kanban snapshot](docs/project-board.md) for work available on main, in review, and suggested next.

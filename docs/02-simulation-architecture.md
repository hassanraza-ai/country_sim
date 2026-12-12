# 02 — Simulation Architecture

## 1. Principles

1. **The simulation is a pure library.** It has no dependency on the engine, renderer, or UI. It can run headless in tests and balance tools.
2. **State is explicit and serializable.** Every piece of mutable state lives in typed records that can be saved, diffed, and inspected.
3. **Systems are ordered and deterministic.** Fixed resolution order, stable iteration, seeded RNG.
4. **Level of detail is a first-class concept.** Not every country needs every calculation every month.
5. **Data is separate from code.** Countries, policies, events, and balance numbers live in data files, not hard-coded.
6. **Everything is inspectable.** Every computed metric can report its contributors.

## 2. World Model Overview

```
World
├── Calendar
├── Global
│   ├── commodity prices
│   ├── freight rates
│   ├── interest rates (US/EU/China proxies)
│   ├── climate state
│   ├── tech frontier
│   └── international organizations
├── Countries[200]
│   ├── Identity & geography
│   ├── Government & politics
│   ├── Economy
│   ├── Society
│   ├── Military
│   ├── Diplomacy
│   ├── Environment
│   └── Intelligence
├── Provinces[~3500]
├── TradeFlows[sparse]
├── Treaties[]
├── Wars[]
├── Events[]
├── Characters[]
└── RNG streams
```

### Harbor Recovery world state

`WorldSnapshot` is the engine-independent read boundary. It holds the calendar, country and province records, and the player country ID. The active country owns its budget, economy, politics, and trade snapshots. Trade flows reference partners by country ID. Country and province IDs are keyed from scenario data and published in ID order.

A turn calculates its result from the previous immutable world and publishes a new world after all active systems resolve. Godot reads that snapshot. Version 5 saves persist the whole slice snapshot, while the version 1–4 reader reconstructs worlds from recorded decisions. Version 6 starts with 12 selectable Lydoran provinces and 20 simplified foreign economies. Each foreign economy chooses investment, deficit reduction, or inflation control from its preceding state and resolves output, debt, and inflation with a seed keyed to its country ID. The trade offers retain their bilateral scenario rules. In rules version 23, an economic priority determines how soon a government reacts to inflation or debt. Its latest policy records the action that actually ran. Country dossiers show both and explain the chosen action. [Priority catalog](../data/balance/harbor-ai-priorities-v1.json) Map geometry and deeper AI remain in the [development checklist](development-checklist.md).

## 3. Level of Detail (LOD)

The playable dossiers show the systems represented for each country. Lydora shows detailed domestic coverage. Nearby trading partners show national economic estimates and bilateral relations. Other simulated countries show national economic estimates. The figures are dated by the last settled month, while the opening state is labeled separately.

The single most important performance decision. Three tiers:

### Tier A — Full Simulation (player country + up to 9 great powers + neighbors at war)
- All provinces simulated individually.
- 20 sectors × regions.
- 24 population groups.
- Full politics (parties, districts, coalition, media).
- Full military (formations, equipment, logistics).
- Full diplomacy and intelligence.
- **Cost:** ~15–40 ms/country/month.

### Tier B — Medium Simulation (~40 major countries)
- National aggregates (no province detail except war zones).
- 8 sectors.
- 8 population groups.
- Simplified politics (approval, elections, coalition).
- Military as aggregate strength + readiness.
- **Cost:** ~2–5 ms/country/month.

### Tier C — Low Simulation (~150 countries)
- GDP, population, government type, military strength, relations.
- 4 sectors.
- No internal politics detail; regime stability score.
- **Cost:** ~0.2–0.5 ms/country/month.

### Dynamic promotion/demotion
Promote to Tier A when:
- Player declares war on/with the country.
- Country becomes a great power or regional crisis epicenter.
- Player opens a deep-dive dossier (temporary, for inspection).
- Scenario requires it.

Demote when:
- War ends and 12 months pass.
- Country loses great-power status.
- Player hasn't interacted in 24 months.

**Consistency rule:** Promotion must not create or destroy value. When promoting, derive Tier A state from Tier B aggregates (e.g., distribute GDP across provinces using known shares). When demoting, aggregate back. Document the mapping.

## 4. Data-Oriented Design

Use **Structure of Arrays (SoA)** for hot data, **arrays of structs** for cold/named data.

### Example: country economy hot arrays
```
CountryEconomyArrays:
  gdp:            f64[N]
  gdpGrowth:      f64[N]
  inflation:      f64[N]
  unemployment:   f64[N]
  debtToGdp:      f64[N]
  reservesMonths: f64[N]
  policyRate:     f64[N]
  ...
```

### Why
- Cache-friendly iteration for 200 countries.
- Easy to serialize as columns.
- Easy to compute statistics and diffs.
- Avoids pointer chasing and GC pressure.

### Entity IDs
- Countries: stable integer IDs 0–255 (index into arrays), with string keys (`"USA"`, `"FRA"`).
- Provinces: stable integer IDs, with parent country.
- Parties: stable IDs per country.
- Characters: stable IDs.
- Events: definition ID + instance ID.

Never use hash-map iteration order for simulation. Sort by stable ID before processing.

## 5. Determinism

### 5.1 Requirements
- Same seed + same player inputs + same version = same outcome.
- Across save/load, across devices, across runs.

### 5.2 Implementation
- **Fixed-point or double?** Use `double` for economics (precision), with deterministic rounding to 6 decimal places at system boundaries. Avoid platform-dependent `float` math for state.
- **Seeded RNG:** PCG64 or xoshiro256**, one stream per system per turn:
  ```
  rng = PCG64(seed = hash(worldSeed, turn, systemId, entityId))
  ```
  This makes systems independent and order-insensitive.
- **No wall-clock time, no frame delta, no unordered iteration.**
- **Stable sorting** everywhere.
- **Explicit rounding** for display vs state.
- **Version-locked saves:** store sim version; migrations run on load.
- **Golden tests:** fixed seed + scripted inputs → expected checksum of key state.

### 5.3 Floating-point caveats
- Avoid `sin`, `cos`, `exp`, `pow` in hot loops where possible; use lookup tables or polynomial approximations if cross-platform determinism is required.
- For v1.0, target Android arm64 only; cross-platform determinism can be relaxed for PC later.
- Store RNG state, not just seed, in saves.

## 6. Turn Resolver

### 6.1 Pipeline
```
resolveTurn(world, playerActions):
  applyScheduledEvents(world)
  applyPlayerActions(world)
  for day in 1..daysInMonth:
     if warActive: resolveWarDay(world, day)
     if pandemicActive: resolvePandemicWeek(world, day)
     if financialCrisis: resolveFinanceWeek(world, day)
  resolveFiscal(world)
  resolveMonetary(world)
  resolveProduction(world)
  resolveLabor(world)
  resolvePrices(world)
  resolveTrade(world)
  resolveInvestment(world)
  resolveConsumption(world)
  resolvePolitics(world)
  resolveDiplomacy(world)
  resolveIntelligence(world)
  resolveMilitary(world)
  resolveSociety(world)
  resolveEnvironment(world)
  resolveElections(world)
  triggerEvents(world)
  updateLegacy(world)
  world.turn += 1
```

### 6.2 Error isolation
- Each system runs in a transaction-like scope: if it throws, log, mark the save as "recovered," and continue with previous values for that system.
- Never crash the whole game on a single bad calculation.
- Validation pass after each system in debug builds.

### 6.3 Profiling hooks
- Per-system timing, entity counts, and allocation counters.
- In-game "Simulation Profiler" (developer mode) shows a waterfall of the turn.

## 7. Save System

### 7.1 Format
- **Binary MessagePack** (or FlatBuffers) + **zstd** compression.
- Header: magic, version, checksum, timestamp, scenario ID.
- Sections: world state, country states, province states, event queue, RNG states, player actions, UI state (optional).
- **Save size target:** < 8 MB uncompressed, < 2 MB compressed for v1.0.

### 7.2 Versioning & migration
- Semantic version per schema section.
- Migration functions: `v1 -> v2`, `v2 -> v3`, etc.
- Unknown fields preserved (forward compatibility for mods).
- On load failure: offer "recover" (load last autosave) and "export diagnostics."

### 7.3 Autosave strategy
- Autosave at turn start (before actions) and after resolution.
- Keep 2 autosaves (previous + current) to survive corruption.
- Manual slots: 3 + quicksave.
- Ironman: 1 autosave, no manual, checksummed.

### 7.4 Save integrity
- CRC32/SHA-256 checksum of state.
- Detect tampering in ironman (optional).
- Cloud export/import as a single file; no account.

## 8. Modding

### 8.1 Data mods (no code)
- JSON/CSV files for countries, provinces, policies, events, parties, characters, balance parameters.
- Folder structure:
  ```
  mods/
    my_mod/
      mod.json
      data/
        countries.json
        policies.json
        events/
      localization/
        en.json
      art/
  ```
- Load order: base → mods (sorted) → user overrides.
- Conflict resolution: last wins, with a conflict report.

### 8.2 Scripted events
- A safe expression language for triggers and effects:
  ```
  {
    "id": "drought_01",
    "trigger": {
      "all": [
        {"country.region.south.rainfall": {"lt": 40}},
        {"country.sector.agriculture.share": {"gt": 0.1}},
        {"random": {"chance": 0.15}}
      ]
    },
    "options": [
      {
        "text": "Emergency imports",
        "effects": [
          {"country.food.security": {"add": 5}},
          {"country.budget.balance": {"add": -0.5}},
          {"country.approval": {"add": 2}}
        ]
      }
    ]
  }
  ```
- No arbitrary code execution. Functions are whitelisted.
- Optional Lua for advanced mods (sandboxed, mobile-safe). Decide in v1.1; v1.0 uses JSON logic.

### 8.3 Mod validation
- Schema validation on load.
- "Mod check" screen: errors, warnings, conflicts, missing dependencies.
- Mods can be disabled without deleting saves (warn if save depends on mod).

## 9. AI Architecture

### 9.1 AI countries
Each country has an **AI Director** with:
- **Personality:** aggression, risk tolerance, patience, ideology, honor, greed.
- **Goals:** survival, prosperity, power, ideology, revenge, prestige.
- **Blackboard:** perceived threats, opportunities, alliances, grudges.
- **Memory:** recent events, broken promises, aid given/received.
- **Budget:** actions per month (like the player's PC).

### 9.2 Decision loop
```
for each AI country (Tier A/B):
  updatePerception(world)
  updateGoals()
  scoreActions()
  chooseTopActions(budget)
  execute()
```

Action scoring:
```
utility(action) = Σ goalWeight * expectedGoalContribution
                - risk * riskAversion
                + personalityBias
                + relationshipBias
```
Add noise (seeded) for unpredictability.

### 9.3 Great power grand strategy
- **Hegemon:** preserve primacy, contain rivals, keep alliances.
- **Rising power:** expand influence, secure resources, revise order.
- **Regional power:** dominate neighborhood, balance great powers.
- **Trade state:** maximize commerce, avoid war.
- **Ideological state:** spread ideology, support co-ideologues.
- **Survivalist:** avoid attention, hedge.

### 9.4 AI fairness
- Same information constraints as the player (fog of war).
- No resource cheats except a disclosed efficiency modifier at Hard+.
- AI can make mistakes; personality and noise create variety.
- AI explains its decisions in diplomatic messages ("We cannot accept because...").

### 9.5 Performance
- Tier A/B AI runs every month.
- Tier C AI runs every 3 months with simplified logic.
- Cache perception; invalidate on major events.

## 10. Inspectability Layer

Every metric stored as a `Metric` record:
```
Metric {
  id: "gdp_growth"
  value: 0.003
  previous: 0.001
  contributors: [
    {source: "exports", amount: 0.004, detail: "electronics to DEU"},
    {source: "consumption", amount: 0.002},
    {source: "energy_imports", amount: -0.002},
    {source: "strike", amount: -0.001}
  ]
  history: [ ... 120 months ... ]
  confidence: 0.9
  explanation: "Growth rose on stronger export demand..."
}
```
- Systems write contributors as they compute.
- In release builds, contributors can be sampled/aggregated to save memory.
- The UI reads contributors directly; no reverse engineering.

## 11. Testing Strategy

### 11.1 Unit tests
- Each formula and system in isolation.
- Edge cases: zero population, negative GDP, hyperinflation, debt > 1000% GDP, empty trade matrix.

### 11.2 Property-based tests
- Conservation laws: population adds up, trade flows balance (within tolerance), budget identity holds.
- Invariants: no negative prices, no NaN, approval in [0,100], seats sum to total.

### 11.3 Golden runs
- 10 fixed seeds × 20 years × scripted player actions.
- Store checksums of key aggregates.
- Any change to expected output requires a reviewed diff.

### 11.4 Monte Carlo balance
- 10,000 headless runs with random policies.
- Distribution of outcomes: growth, inflation, debt crises, war frequency, election margins.
- Flag outliers and degenerate strategies.

### 11.5 Fuzz testing
- Random/malformed saves, mods, and event files.
- Ensure graceful failure, no crash, no corruption.

## 12. Performance Techniques

| Technique | Where | Expected gain |
|---|---|---|
| SoA layout | Country/province hot data | 2–4× cache efficiency |
| Sparse trade matrix | Trade clearing | 10–50× vs dense |
| LOD | Whole world | 5–10× |
| Dirty flags | Recompute only changed | 2–5× |
| Lookup tables | exp/pow/log in hot loops | 1.5–3× |
| Object pooling | UI cards, event instances | Less GC |
| Incremental UI | Only redraw changed widgets | Smoother |
| Background thread | Save compression, chart prep | No hitch |
| Data compression | APK assets | Smaller download |
| Texture atlases | Flags, icons | Less memory |

## 13. Repository Structure

```
/country_sim
├── /core                     # Pure simulation library (C#)
│   ├── /World
│   ├── /Economy
│   ├── /Trade
│   ├── /Politics
│   ├── /Diplomacy
│   ├── /Military
│   ├── /Society
│   ├── /Environment
│   ├── /Events
│   ├── /AI
│   └── /Util
├── /game                     # Godot project (UI, map, audio)
│   ├── /scenes
│   ├── /scripts
│   ├── /assets
│   └── /localization
├── /data                     # Base game data
│   ├── /countries
│   ├── /provinces
│   ├── /policies
│   ├── /events
│   ├── /characters
│   ├── /balance
│   └── /localization
├── /tools                    # Python ETL, balance, validators
│   ├── /etl
│   ├── /balance
│   └── /schema
├── /tests
│   ├── /unit
│   ├── /golden
│   └── /fuzz
├── /docs
└── /build
```

## 14. Concurrency

- Simulation is **single-threaded** for determinism.
- Parallelize only:
  - Asset loading
  - Save compression
  - Chart data preparation
  - UI rendering
- If multi-threading the simulation later, use deterministic task partitioning and fixed reduction order. Do not do this in v1.0.

## 15. Telemetry & Debugging (offline-first)

- **No telemetry by default.**
- Developer builds: log system timings, state checksums, event traces.
- Player-facing "Report a Bug" exports a save + last 12 months of logs (opt-in).
- Optional beta telemetry: anonymous, aggregated, opt-in, disclosed. Used only for balance.

## 16. Architecture Decision Records (ADRs)

Keep short ADRs for:
- Engine choice
- Simulation language
- Save format
- Determinism approach
- Modding format
- LOD thresholds
- AI fairness rules
- Data licensing

Each ADR: context, decision, consequences, alternatives.

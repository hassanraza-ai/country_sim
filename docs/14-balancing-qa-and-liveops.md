# 14 — Balancing, QA & Live Operations

> **Design goal:** A simulation is a hypothesis. Balancing is how we test it. QA is how we keep it honest. Live ops is how we keep it alive without compromising the offline promise.

## 1. What "Balance" Means

Balance in a country sim is not "all strategies equally strong." It is:

1. **Plausibility** — outcomes resemble real-world distributions.
2. **Legibility** — the player can understand why an outcome happened.
3. **Meaningful choice** — multiple viable strategies, each with tradeoffs.
4. **No dominant exploit** — no single button wins the game.
5. **Recoverable failure** — mistakes are costly but not always fatal.
6. **Variety** — different countries and playstyles feel different.

## 2. Calibration

### 2.1 Target distributions
Define target ranges for key indicators (see Economy, Politics, War docs). Examples:

| Indicator | Target | Tolerance |
|---|---|---|
| GDP growth (developed) | 0–3% | ±1.5% |
| GDP growth (emerging) | 2–8% | ±3% |
| Inflation (normal) | 0–6% | ±3% |
| Unemployment | 3–15% | ±5% |
| Debt/GDP | 20–120% | ±40% |
| War duration | 3–24 months | ±12 months |
| Incumbent reelection | 55–65% | ±10% |
| Coup frequency (fragile) | 5–15%/year | ±5% |
| Crisis frequency | 1/10–20 years | ±5 years |

### 2.2 Calibration process
1. Pick a baseline year (2025) and real country data.
2. Run the model with historical policies; compare outputs to actual history.
3. Adjust parameters (elasticities, lags, multipliers) to fit.
4. Validate on holdout countries/years.
5. Document parameter provenance and uncertainty.

### 2.3 Parameter management
- All balance numbers in `data/balance/*.csv` or `.json`.
- Named, documented, versioned.
- No magic numbers in code.
- Sensitivity analysis for each parameter.
- A "balance dashboard" shows the effect of changes.

## 3. Monte Carlo Testing

### 3.1 Setup
- 10,000 headless runs.
- Random countries, random policies, random seeds.
- 10–20 year horizons.
- Log key outcomes.

### 3.2 Analysis
- Distribution of GDP, inflation, debt, war, coups.
- Frequency of degenerate outcomes (hyperinflation, permanent stagnation, endless war).
- Strategy win rates (e.g., "always raise taxes" vs "always cut taxes").
- Sensitivity to initial conditions.
- Outlier detection.

### 3.3 Automated flags
- Any indicator outside plausible bounds for > 24 months.
- Any strategy with > 80% win rate.
- Any strategy with < 5% win rate.
- Any country that always collapses or always booms.
- Any event that fires too often/rarely.

## 4. Invariants & Property Tests

The simulation must always satisfy:

| Invariant | Check |
|---|---|
| Population adds up | Cohorts sum to total |
| Budget identity | Revenue - spending = balance |
| Debt dynamics | Debt evolves correctly |
| Trade balance | Exports/imports reconcile |
| Seats sum | Party seats = total seats |
| Approval bounds | 0 ≤ approval ≤ 100 |
| Prices positive | No negative prices |
| No NaN/Inf | All numeric fields finite |
| RNG deterministic | Same seed = same state |
| Save round-trip | Load(save(x)) = x |
| No negative quantities | Production, stocks, etc. |
| Event references | All IDs exist |
| Mod schema | Valid against schema |

Run after every system in debug builds; sample in release.

## 5. Playtesting

### 5.1 Stages
| Stage | Participants | Focus |
|---|---|---|
| Internal | 5–10 | Bugs, clarity, fun |
| Closed alpha | 50–100 | Systems, balance, performance |
| Closed beta | 500–1,000 | Content, difficulty, retention |
| Soft launch | 5k–20k | Monetization, reviews, crashes |
| Global | All | Live balance |

### 5.2 Methods
- Observed sessions (screen recording, think-aloud).
- Surveys (fun, clarity, difficulty, bugs).
- Telemetry (opt-in): turn times, event choices, drop-off points.
- Forums/Discord feedback.
- Content creator previews.

### 5.3 Key questions
- Do players understand the "Why?" panel?
- Do they feel agency?
- Do they recover from failure?
- Do they want one more turn?
- Which systems confuse them?
- Which strategies feel dominant?
- Where do they stop playing?

## 6. Difficulty & Accessibility Testing

- Test Easy, Normal, Hard, Ironman.
- Ensure Easy is not boring and Hard is not impossible.
- Test with colorblind users, screen reader users, low-vision users.
- Test on low-end devices.
- Test one-handed use.
- Test in bright light (contrast).

## 7. Exploit Hunting

Common exploits to test:
- Infinite money loops (borrow → spend → inflate away debt).
- Trade arbitrage (buy low/sell high without cost).
- War score exploits (occupy empty provinces).
- Election manipulation without cost.
- Event choice spam.
- Save-scumming (ironman prevents).
- AI manipulation (repeated demands).
- Policy stacking (mutually exclusive policies).
- Resource infinite loops.
- Population growth hacks.
- Approval freeze.

Mitigations:
- Cooldowns, costs, diminishing returns.
- AI memory and retaliation.
- Ironman mode.
- Balance patches.

## 8. QA Process

### 8.1 Bug severity
| Severity | Definition | SLA |
|---|---|---|
| P0 | Crash, save corruption, game unplayable | Fix immediately |
| P1 | Major feature broken, progression blocked | Fix before release |
| P2 | Minor feature bug, workaround exists | Fix in next patch |
| P3 | Cosmetic, text, minor | Backlog |

### 8.2 Test areas
- New game / country select
- Save/load / autosave / migration
- Turn resolution / determinism
- Economy / budget / trade
- Politics / elections / coalitions
- Diplomacy / treaties / war
- Events / chains / triggers
- UI / navigation / accessibility
- Mods / localization
- Performance / battery / memory
- Store build / install / update

### 8.3 Regression
- Automated golden runs.
- Smoke test on 5 devices.
- Save compatibility from previous version.
- Mod compatibility.

## 9. Telemetry (Opt-In)

### 9.1 What to collect (if opted in)
- Anonymous device tier, OS version.
- Turn timings, frame rates, crashes.
- Event choices (aggregate).
- Session length, progression.
- Difficulty settings.
- No personal data, no location, no identifiers.

### 9.2 What not to collect
- Names, emails, accounts.
- Precise location.
- Contacts, photos, files.
- Advertising ID.
- Any data from children.

### 9.3 Use
- Balance, performance, bugs.
- Never sold.
- Disclosed in privacy policy and Data Safety.

## 10. Patch Process

### 10.1 Cadence
- Hotfix: as needed (P0).
- Monthly: balance + bugs.
- Quarterly: content.

### 10.2 Versioning
- Save compatibility guaranteed within major version.
- Migration for breaking changes.
- Changelog in-game and on store.

### 10.3 Beta channel
- Opt-in beta for testing patches.
- Separate save slot warning.
- Feedback loop.

## 11. Community & Live Ops

### 11.1 Community
- Discord, Reddit, Steam forums (if PC).
- Monthly dev diary.
- Patch notes with reasoning.
- Community scenarios and mods spotlight.
- Bug bounty? Maybe.

### 11.2 Content updates
- New events, policies, countries.
- Scenario packs.
- QoL improvements.
- Performance.

### 11.3 Monetization ethics
- No ads.
- No pay-to-win.
- Paid expansions with substantial content.
- Free QoL and bug fixes.
- No loot boxes, no gacha, no energy.

## 12. Metrics & Health

### 12.1 Product metrics
| Metric | Target |
|---|---|
| Crash-free sessions | > 99.5% |
| ANR rate | < 0.5% |
| Day-1 retention | > 35% |
| Day-7 retention | > 15% |
| Day-30 retention | > 8% |
| Session length | 15–30 min |
| Campaign completion (10 years) | > 25% |
| Store rating | 4.4+ |
| Refund rate | < platform average |
| Review sentiment | > 80% positive |

### 12.2 Simulation health
| Metric | Target |
|---|---|
| Turn time | < 2 s mid-range |
| Memory | < 1.2 GB |
| Save failures | < 0.1% |
| Determinism failures | 0 |
| Invariant violations | 0 |
| Event repetition | < 5% |
| Dominant strategy | None > 40% win rate |

## 13. Balancing Cadence

- **Weekly:** internal playtest, tweak obvious issues.
- **Monthly:** Monte Carlo run, review distributions.
- **Quarterly:** major balance pass, community feedback.
- **Post-launch:** seasonal adjustments based on telemetry (opt-in) and reviews.

## 14. The Balance Philosophy

> **Don't balance for fairness. Balance for meaning.**

A country sim should not be a competitive esport. It should produce interesting, plausible, varied stories. A strategy that works for a resource-rich autocracy should not work for a fragmented democracy. The player should feel the constraints of history, geography, and institutions.

**The test:** after a campaign, can the player tell a coherent story of why their country ended up where it did? If yes, the balance is working — even if the numbers are messy.

# 16 — First 90 Days: Execution Plan

> This is the bridge from plan to production. It assumes a small team (4–8 people) starting from zero. Adjust to your reality, but keep the sequence.

## 1. Weeks 1–2: Alignment

### Deliverables
- [ ] Read the full plan as a team; mark disagreements.
- [ ] Write a one-page **design contract**: pillars, non-negotiables, cut list.
- [ ] Choose engine (recommend Godot 4 + C#) via ADR.
- [ ] Choose simulation language (C#) via ADR.
- [ ] Set up repo, branching, code style, CI skeleton.
- [ ] Create `docs/` index and decision log.
- [ ] Define the vertical slice scope in one page.
- [ ] Pick the slice country and scenario.

### Outputs
- ADR-001: Engine.
- ADR-002: Simulation core language.
- ADR-003: Save format.
- Slice one-pager.
- Repo with `README`, `docs`, `core`, `game`, `data`, `tools`.

## 2. Weeks 3–4: Technical Spikes

### Spikes (timeboxed, 3 days each)
1. **Godot + C# Android build** on a mid-range phone.
2. **3,500-province map** render at 60 fps (simplified geometry).
3. **200-country monthly tick** in C# headless (< 2 s).
4. **Save/load** 8 MB with MessagePack + zstd (< 500 ms).
5. **Chart rendering** with 120-point series.
6. **Background simulation** + responsive UI.
7. **Battery drain** for 1 hour of play.

See the [technical-spike results](technical-spikes.md) for the economy, save-format, map, and chart measurements on Linux.

### Exit criteria
- All spikes pass, or scope adjusted.
- Benchmark numbers documented.
- Go/no-go on engine.

## 3. Weeks 5–8: Core Skeleton

### Simulation
- [ ] World state, country state, province state.
- [ ] Calendar, turn resolver, system pipeline.
- [x] Seeded RNG, determinism tests.
- [x] Save/load with versioning.
- [x] Basic economy: production, labor, prices, budget.
- [x] Basic politics: approval, parties, election.
- [x] Basic trade: gravity flows.
- [ ] Basic war: one theater, Lanchester combat, supply.
- [ ] Event queue and trigger evaluator.

### Data
- [ ] One country dossier (real data, fictional leaders).
- [ ] 12 provinces.
- [x] 8 sectors.
- [x] 6 population groups.
- [ ] 40 policies.
- [ ] 30 events.
- [ ] Balance parameter file.

### UI
- [ ] Map with 3 modes.
- [ ] Nation dashboard.
- [ ] Budget screen.
- [ ] Policy list.
- [ ] Event modal.
- [ ] Newspaper report.
- [ ] "Why?" panel for 5 metrics.

### Outputs
- Playable greybox: 1 year, 1 country.
- Automated test suite.
- Performance report.

## 4. Weeks 9–12: Vertical Slice Polish

### Gameplay
- [ ] Election cycle with campaign and coalition.
- [ ] Short war with logistics and peace.
- [ ] Diplomacy: 5 actions, 3 treaties.
- [ ] Crisis director with 10 events.
- [ ] Advisor with 20 hints.
- [ ] Tutorial (first 30 minutes).
- [ ] Onboarding flow.

### Content
- [ ] 30 events with choices and consequences.
- [ ] 40 policies with effects.
- [ ] 10 characters with portraits.
- [ ] Newspaper templates.
- [ ] Glossary (50 terms).

### Quality
- [ ] Determinism golden tests.
- [ ] Invariant checks.
- [ ] Save/load fuzz.
- [ ] Device testing (3 phones, 1 tablet).
- [ ] Accessibility pass (contrast, text scaling).
- [ ] Performance: turn < 500 ms.
- [x] Record the Android APK size. The ARM64 playtest APK measured 45.7 MB. Playtest builds over 60 MB are acceptable. [Android validation](android-validation.md#screen-profiles)

### Playtest
- [ ] 10 external playtesters.
- [ ] Observe 5 sessions.
- [ ] Survey: fun, clarity, difficulty, bugs.
- [ ] Fix top 10 issues.

### Exit criteria (Gate 1)
- 45-minute playable session.
- 7/10 want to continue.
- 3 cause-and-effect chains understood.
- Election and war feel meaningful.
- No P0 bugs.
- Go/no-go for Alpha.

## 5. Week 13: Retrospective & Scale Decision

### Questions
- Is the core loop fun?
- Is the simulation legible?
- Is performance acceptable?
- Is the data pipeline viable?
- What must change before scaling?

### Outcomes
- **Go:** scale to Alpha (20 countries, full systems).
- **Pivot:** change core loop (e.g., more narrative, less economy).
- **Stop:** if the loop is not fun, do not scale.

### Evidence for the gate review

| Decision input | Available evidence | Remaining evidence |
|---|---|---|
| Offline campaign | The API 35 rehearsal lasted 2,700.10 seconds. It reached West Ridge and the election handover. | Run the physical-phone session. [Playtest packet](s18-playtest.md) |
| Fun and clarity | The tutorial, monthly reports, and election flow passed functional checks. | Collect ten responses, observe five sessions, score the three causal chains, and measure how many players want another turn. [Playtest packet](s18-playtest.md) |
| Device readiness | Four emulator profiles passed. The slowest turn was 108.55 ms, and all profiles restored the handover after a process restart. | Check three phones and one tablet for readability, input, save recovery, and turns under 500 ms. [Android validation](android-validation.md) |
| Issues and scope | The current slice includes the core loop, reports, election, conflict theater, save recovery, and offline play. | Rank and address the playtest issues, retest P0/P1 fixes, and use the cut order if needed. [Roadmap and scope cuts](13-roadmap-team-budget.md#13-cut-list-if-behind-schedule) |

**Decision pending.** Record Go, Pivot, or Stop after reviewing the remaining evidence. Continue development and verification that can run independently of the gate.

## 6. Role Assignments (First 90 Days)

| Role | Weeks 1–4 | Weeks 5–8 | Weeks 9–12 |
|---|---|---|---|
| Director/Designer | Slice scope, design contract | Systems design, balance | Playtest, tuning |
| Simulation Engineer A | Tech spikes, core skeleton | Economy, trade | War, integration |
| Simulation Engineer B | Tech spikes, core skeleton | Politics, events | Diplomacy, AI |
| UI Engineer | Repo, CI, map spike | Map, dashboard, budget | Charts, accessibility |
| Data Engineer | Data audit, schema | Country/province data | Validation, pipeline |
| Writer | Tone guide, event samples | 30 events, characters | Newspaper, tutorial |
| Artist | Style guide, map style | UI art, icons | Portraits, illustrations |
| QA | Test plan | Automated tests | Playtests, bug triage |

## 7. Budget for 90 Days

| Item | Estimate |
|---|---|
| Salaries (6 FTE × 3 months) | $120k–$200k |
| Contract art/audio | $10k–$25k |
| Devices | $3k–$5k |
| Tools/licenses | $2k–$5k |
| Legal/data review | $5k–$10k |
| Contingency | $15k–$30k |
| **Total** | **$155k–$275k** |

## 8. Weekly Rituals

- **Monday:** sprint planning (1 hour).
- **Wednesday:** playable build review (30 min).
- **Friday:** demo + retrospective (1 hour).
- **Daily:** 15-min standup.
- **Monthly:** Monte Carlo balance report.
- **Monthly:** external playtest.

## 9. Definition of Done (Vertical Slice)

A feature is done when:
- [ ] Implemented in the core library.
- [ ] Unit tests pass.
- [ ] Integrated into the game.
- [ ] Visible in the UI with tooltips.
- [ ] Documented in the glossary.
- [ ] Balanced in Monte Carlo.
- [ ] Tested on 3 devices.
- [ ] Localization-ready.
- [ ] No P0/P1 bugs.

## 10. What to Cut First

If the slice is behind:
1. Reduce provinces from 12 to 6.
2. Reduce events from 30 to 20.
3. Reduce policies from 40 to 25.
4. Simplify war to one battle type.
5. Remove intelligence.
6. Remove culture detail.
7. Reduce languages to English only.

**Never cut:** turn loop, "Why?" panel, election, war logistics, save reliability.

## 11. The 90-Day Success Statement

> At the end of 90 days, a new player can pick a country, understand its situation, make three meaningful decisions, see the consequences in a newspaper, win or lose an election, fight a short war, and want to play another year — on a mid-range Android phone, offline, with no crashes.

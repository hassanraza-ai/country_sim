# 13 — Roadmap, Team & Budget

> **Reality check:** A 200-country, 20-sector, full-politics, full-war simulator is a 2–3 year project for a small team. The plan below is aggressive but achievable with disciplined scope and a vertical slice that proves the core before scaling content.

## 1. Development Philosophy

1. **Prove the loop before building content.** A vertical slice with one country and 20 events is worth more than 200 countries with no game.
2. **Build the simulation core headless first.** UI comes second.
3. **Data is a product.** The ETL pipeline and dossiers are as important as code.
4. **Balance continuously.** Monte Carlo from month one.
5. **Ship early, ship often internally.** Weekly builds, monthly playtests.
6. **Cut scope, not quality.** Better to launch with 120 countries and great systems than 200 and broken ones.

## 2. Phase Overview

| Phase | Duration | Goal | Exit criteria |
|---|---|---|---|
| 0. Discovery | 8 weeks | Validate concept, tech, data | Tech spike passes; data audit done; prototype fun |
| 1. Vertical Slice | 16 weeks | One country, one year, core loop | 45-min playable; 7/10 want more |
| 2. Alpha | 24 weeks | Full systems, 20 countries | All systems integrated; stable |
| 3. Beta | 20 weeks | 200 countries, content, balance | Content complete; bugs < 50 P1 |
| 4. Launch | 8 weeks | Certification, marketing, release | Store approval; launch |
| 5. Post-Launch | Ongoing | Updates, DLC, community | Retention, reviews |

**Total to launch: ~76 weeks (18 months) with a 6–8 person team.**

## 3. Phase 0 — Discovery (8 weeks)

### Goals
- Validate that the core loop is fun.
- Validate technical feasibility on Android.
- Audit data availability and licenses.
- Decide engine and architecture.

### Deliverables
- Playable paper/tabletop prototype or greybox.
- Godot + C# tech spike on mid-range Android.
- 200-country monthly tick benchmark.
- 3,500-province map render benchmark.
- Data source audit with licenses.
- Vertical slice design doc.
- Risk register.

### Team
- 1 designer
- 1 engineer
- 1 data engineer (part-time)
- 1 artist (part-time)

### Exit criteria
- Turn < 2 s on mid-range device.
- Map 60 fps.
- Core loop playable in greybox.
- Data pipeline can produce a country dossier.
- Go/no-go decision.

## 4. Phase 1 — Vertical Slice (16 weeks)

### Scope
- 1 playable country (e.g., a mid-income democracy).
- 12 provinces.
- 8 economic sectors.
- 6 population groups.
- 40 policies.
- 30 events.
- 1 election cycle.
- 1 short war.
- 20 AI countries (Tier B/C).
- Basic diplomacy (5 actions, 3 treaties).
- Newspaper report.
- "Why?" panel for 10 metrics.
- Tutorial (first 30 minutes).

### Milestones
| Week | Milestone |
|---|---|
| 2 | Simulation core skeleton (time, state, save) |
| 4 | Economy: production, labor, prices, budget |
| 6 | Politics: approval, parties, election |
| 8 | Trade: simple bilateral flows |
| 10 | War: one theater, combat, logistics |
| 12 | UI: map, dashboard, budget, policies |
| 14 | Events, newspaper, tutorial |
| 16 | Playtest, polish, go/no-go |

### Exit criteria
- 45-minute playable session.
- 7/10 playtesters want to continue.
- Turn < 500 ms.
- No crashes in 2-hour session.
- Three cause-and-effect chains understandable.
- Election and war feel meaningful.

## 5. Phase 2 — Alpha (24 weeks)

### Scope
- 20 countries full (Tier A/B), 200 simulated (Tier C).
- 20 sectors.
- 24 population groups.
- 120 policies.
- 200 events.
- Full politics (coalitions, legislation, courts, corruption, coups).
- Full diplomacy (treaties, orgs, sanctions, intelligence).
- Full war (land, air, sea, logistics, occupation, nuclear).
- Culture, environment, migration.
- Scenario editor (light).
- Mod support (data + events).
- 4 languages.

### Milestones
| Week | Milestone |
|---|---|
| 4 | LOD system, 200-country world |
| 8 | Full economy + trade clearing |
| 12 | Full politics + elections + coalitions |
| 16 | Full diplomacy + intelligence |
| 20 | Full war + peace |
| 24 | Integration, balance pass, alpha build |

### Exit criteria
- All systems integrated.
- 10-year campaign playable.
- No game-breaking bugs.
- Performance targets met on mid-range.
- Content pipeline producing events at scale.

## 6. Phase 3 — Beta (20 weeks)

### Scope
- 200 country dossiers.
- 3,500 provinces.
- 220 policies.
- 600 events.
- 10 scenarios.
- 8 languages.
- Full tutorial and onboarding.
- Accessibility.
- Balance and polish.
- Store assets, marketing.

### Milestones
| Week | Milestone |
|---|---|
| 4 | All countries data-complete |
| 8 | Content complete (events, policies) |
| 12 | Balance pass 1 (Monte Carlo) |
| 16 | Balance pass 2 (playtest) |
| 18 | Localization complete |
| 20 | Release candidate |

### Exit criteria
- Content complete.
- P1 bugs < 50, P0 = 0.
- 4.4+ internal playtest rating.
- Performance and battery targets met.
- Store listing ready.
- Legal/licenses cleared.

## 7. Phase 4 — Launch (8 weeks)

- Certification (Google Play).
- Soft launch (Canada, Australia, Philippines) for 4 weeks.
- Fix issues; tune monetization/pricing.
- Global launch.
- Marketing: trailer, press, influencers, community.
- Launch discount.

## 8. Phase 5 — Post-Launch (ongoing)

### 8.1 Updates
- Bug fixes (weekly for first month).
- Balance patches (monthly).
- QoL improvements.
- New events and policies.
- Mod tools.

### 8.2 DLC / expansions
| Pack | Content | Price |
|---|---|---|
| **Future Shock** | 2030 start, tech scenarios | $4.99 |
| **The Long War** | Cold War scenario, proxy wars | $4.99 |
| **Green Century** | Climate crisis, net-zero | $4.99 |
| **Rise of the South** | Post-colonial scenarios | $4.99 |
| **City Lights** | Urbanization, megacities | $4.99 |
| **Mod Kit+** | Advanced scripting, assets | Free |

### 8.3 Free updates
- New countries/regions.
- New events.
- Accessibility improvements.
- Performance.
- Steam/PC port (v1.1).

## 9. Team

### 9.1 Core team (6–8 people)
| Role | FTE | Responsibilities |
|---|---|---|
| Game director / designer | 1 | Vision, systems design, balance, writing |
| Simulation engineer | 2 | Core C#, economy, politics, war |
| UI/UX engineer | 1 | Godot UI, map, charts, accessibility |
| Data engineer | 1 | ETL, dossiers, validation |
| Technical artist | 1 | Map, UI art, icons, illustrations |
| Writer / narrative designer | 1 | Events, characters, newspaper |
| QA / community | 1 | Testing, bug triage, community |
| Producer (part-time) | 0.5 | Schedule, risks, vendors |

### 9.2 Advisors (part-time)
- Economist (macro/trade)
- Political scientist (comparative politics)
- Military analyst (strategy/logistics)
- Data licensing lawyer
- Sensitivity reader

### 9.3 Outsourcing
- Localization
- Music/SFX
- Additional art
- Store trailer
- QA crowd

## 10. Budget

### 10.1 Rough estimate (18 months, 7 FTE average)
| Category | Low | High |
|---|---|---|
| Salaries (7 FTE × 18 mo) | $700k | $1.2M |
| Advisors/consultants | $30k | $80k |
| Art/audio outsourcing | $40k | $100k |
| Localization | $20k | $50k |
| Tools/licenses | $10k | $25k |
| QA/devices | $15k | $40k |
| Marketing | $50k | $200k |
| Legal/admin | $20k | $50k |
| Contingency (15%) | $130k | $260k |
| **Total** | **~$1.0M** | **~$2.0M** |

### 10.2 Lean scenario (4 people, 24 months)
- $350k–$600k.
- Slower, fewer countries, less content.
- Risk: burnout, longer tail.

### 10.3 Funding options
- Self-funded / publisher advance.
- Grant (cultural/educational game funds).
- Crowdfunding (strong niche community).
- Early access (PC) to fund mobile.
- Revenue-based financing.

## 11. Milestone Schedule (Gantt Summary)

```
Month  1  2  3  4  5  6  7  8  9 10 11 12 13 14 15 16 17 18
Disc   ██
Slice     ████████
Alpha             ████████████
Beta                          ██████████
Launch                                  ████
Post                                      ██████████
```

## 12. Risks & Mitigations

| Risk | Likelihood | Impact | Mitigation |
|---|---|---|---|
| Scope creep | High | High | Lock vertical slice; change control; cut list |
| Simulation not fun | Medium | High | Early playtests; "legibility" focus; advisor |
| Performance on low-end | Medium | High | LOD; C# core; profiling; min spec |
| Data licensing | Medium | High | Audit early; derive; attribute; legal review |
| Real-world sensitivity | Medium | Medium | Fictional leaders; content toggles; sensitivity review |
| Balance complexity | High | Medium | Monte Carlo; automated checks; community |
| Team burnout | Medium | High | Realistic schedule; milestones; buffer |
| Store rejection | Low | High | Early policy review; content rating |
| Competition | Medium | Medium | Differentiation: depth + mobile + offline |
| Marketing reach | High | Medium | Community, influencers, demo, premium positioning |
| Save corruption | Medium | High | Checksums; autosave; migrations |
| Localization quality | Medium | Low | Professional translators; context; review |

### Observed slice risks

| Risk | Evidence | Open verification |
|---|---|---|
| Android presentation and turn timing | All four emulator layouts completed replay and restart recovery. The software-rendered matrix exceeded the 500 ms turn target on each layout. [Measured matrix](https://github.com/hassanraza-ai/country_sim/actions/runs/48720469941) | Check the mid-range ARM64 phone and all S19 physical profiles before closing the performance gate. |
| First-session comprehension and retention | The emulator ran all 12 turns in airplane mode, settled West Ridge, and confirmed the government in 45 minutes. [Offline session results](https://github.com/hassanraza-ai/country_sim/actions/runs/48545474128/artifacts/16409053608) | Observe five external sessions, capture responses from ten participants, and verify the S18 cause-and-effect and continuation targets. |
| Scenario and difficulty balance | A repeatable 4,608-campaign sweep found different top-scoring tax approaches in the two scenarios. Tax relief produced an incumbent majority for every seed across the tested settings. [Balance sweep](https://github.com/hassanraza-ai/country_sim/actions/runs/48721450203) | Compare adaptive player paths and broader election, trade, and spending strategies before alpha. |

## 13. Cut List (If Behind Schedule)

Cut in this order:
1. Number of countries (200 → 120 → 80).
2. Number of scenarios (10 → 5).
3. Languages (8 → 4).
4. Provinces (3,500 → 1,500).
5. Sectors (20 → 12).
6. Intelligence operations depth.
7. Nuclear detail.
8. Mod scripting (JSON only).
9. Tablet-specific layout.
10. Post-launch DLC plans.

**Do not cut:** core loop, "Why?" panel, election model, war logistics, save reliability, offline, no ads.

## 14. KPIs & Gates

### Gate 0 (end of discovery)
- Tech spike passes.
- Prototype fun (6/10).
- Data feasible.

### Gate 1 (end of slice)
- 7/10 want more.
- 45-min session.
- Turn < 500 ms.

### Gate 2 (end of alpha)
- 10-year campaign playable.
- Systems integrated.
- No P0 bugs.

### Gate 3 (end of beta)
- Content complete.
- 4.4+ internal rating.
- Performance targets.

### Gate 4 (launch)
- Store approval.
- Crash-free > 99.5%.
- Refund < platform average.

## 15. Post-Launch Roadmap

| Quarter | Focus |
|---|---|
| Q1 | Stability, balance, reviews, community |
| Q2 | Free content update, mod tools |
| Q3 | First DLC, PC port |
| Q4 | Second DLC, multiplayer research |
| Year 2 | Console, expansion, community scenarios |

## 16. The Honest Assessment

This is an ambitious game. The biggest risks are not technical — they are **design** (making complexity legible and fun) and **scope** (resisting the urge to simulate everything). The vertical slice is the most important phase. If it fails, the project should pivot or stop. If it succeeds, the rest is execution.

**Recommendation:** Build the vertical slice with a small team, prove the loop, then raise/commit for the full build. Do not start with 200 countries.

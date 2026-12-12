# 01 — Core Loop & Time

## 1. Time Model

### 1.1 Master tick: one month
The game advances in **monthly turns**. A month is the atomic unit of player decision-making and the primary simulation step.

Why monthly:
- Long enough for economic and political change to be visible.
- Short enough for crises to feel urgent.
- Fits a 10–30 minute mobile session.
- Maps cleanly to real-world reporting cycles (inflation, unemployment, elections).

### 1.2 Sub-ticks
Some systems need finer resolution:

| System | Sub-tick | Why |
|---|---|---|
| War / combat | 1 day (resolved inside the turn) | Battles need attrition, supply, and morale dynamics |
| Financial crisis | 1 week | Bank runs and currency attacks move fast |
| Pandemics | 1 week | Infection curves |
| Disasters | Instant event, then weekly aftermath | Immediate shock + recovery |
| Elections | 1 day | Count, coalition talks |
| Coups / revolutions | 1 day | Rapid sequence of events |

Implementation: the turn resolver runs **daily sub-steps for flagged systems** and **monthly steps for the rest**. The player sees a compressed timeline animation, not 30 individual decisions.

### 1.3 Calendar
- Start date: **January 2025** (default) or scenario-defined.
- Campaign length: 20 years default (240 turns); 10–100 years configurable.
- Seasons affect agriculture, energy demand, tourism, and campaigning.
- Leap years, election cycles, and term limits are tracked.

### 1.4 Pause and resume
- The game is always paused during player decision-making.
- Ending a turn runs the simulation; the player can watch or skip.
- Autosave at the start of each turn and after resolution.
- Mid-turn saves are allowed (action queue preserved).

When the app opens with existing saves, it selects the latest usable autosave by default and shows its campaign and date. If the current checkpoint is damaged, **Recover campaign** opens the previous copy. Players can choose another save or start a new campaign from the same screen. Manual save writes and slot renaming are available from **Saves** during play.

## 2. Turn Structure

Each turn has four phases. The player can move freely between Briefing and Governance; Resolution is committed when they press **End Month**.

```
┌────────────────────────────────────────────────────────────────────┐
│  PHASE 1: BRIEFING                                                 │
│  • Monthly report (newspaper front page)                           │
│  • Inbox: events, advisor notes, foreign messages                  │
│  • Crisis alerts (must-address items)                              │
│  • World brief (3–5 off-screen developments)                       │
│  • Key indicator deltas with "Why?" links                          │
├────────────────────────────────────────────────────────────────────┤
│  PHASE 2: GOVERNANCE                                               │
│  • Budget: revenues, expenditures, deficit, debt                   │
│  • Policies: enact, repeal, adjust intensity                       │
│  • Cabinet: appoint, fire, task ministers                          │
│  • Diplomacy: treaties, sanctions, aid, summits                    │
│  • Military: recruitment, procurement, deployment, war orders      │
│  • Intelligence: operations, counterintelligence                   │
│  • Regions: infrastructure, autonomy, policing                     │
├────────────────────────────────────────────────────────────────────┤
│  PHASE 3: RESOLUTION (player can watch or skip)                    │
│  • Daily sub-ticks for war/crisis; monthly for the rest            │
│  • Deterministic seeded RNG                                        │
│  • Outputs: new state, event queue, newspaper material             │
├────────────────────────────────────────────────────────────────────┤
│  PHASE 4: CONSEQUENCES                                             │
│  • Newspaper updates, approval shifts, world reactions             │
│  • New events queued for next turn                                 │
│  • Legacy score updated                                            │
└────────────────────────────────────────────────────────────────────┘
```

### 2.1 Action budget
The player cannot do everything every month. Actions consume **Political Capital (PC)** and **Administrative Capacity (AC)**.

| Resource | Regenerates | Spent on | Notes |
|---|---|---|---|
| Political Capital | +2 to +8/month (approval, mandate, crisis) | Policies, decrees, appointments, controversial diplomacy | Surplus carries over up to a cap; deficit blocks actions |
| Administrative Capacity | Fixed by state capacity, bureaucracy, corruption | Implementing policies, running programs, war mobilization | Overuse causes delays and failure |
| Budget | Tax revenue, borrowing | Everything | Hard constraint; deficit affects debt |
| Minister actions | 1–2 per minister/month | Tasking ministers to priorities | Competence affects outcomes |
| Diplomatic actions | 1–3/month | Summits, treaties, pressure | Envoy capacity |

This creates **opportunity cost**: you can afford the policy or the war, not both.

### 2.2 Queued actions
- Policies can be queued with a start month.
- Military orders can be queued for a specific date.
- Diplomacy can be scheduled (e.g., "summit in March").
- At resolution, queued actions execute in a fixed order.

### 2.3 Action ordering (deterministic)
To avoid order-dependent exploits, resolve in this fixed order:

1. Scheduled events and treaty expirations
2. Budget and fiscal transfers
3. Monetary policy and FX
4. Production, labor, and prices
5. Trade clearing
6. Investment and capital flows
7. Consumption and inequality
8. Politics: approval, media, lobbying
9. Diplomacy: AI decisions, sanctions, treaties
10. Intelligence operations
11. Military: recruitment, procurement, deployment
12. War sub-ticks (if at war)
13. Society: education, health, migration, culture
14. Environment: emissions, resources, disasters
15. Elections / coups / succession
16. Event triggers and queue
17. Legacy score and statistics
18. Autosave

Within each step, entities are processed in a stable ID order. RNG is seeded per system per turn.

## 3. Political Capital & Mandate

### 3.1 Political Capital (PC)
PC represents the president/PM's ability to push through their agenda.

**Monthly gain:**
```
PC_gain = base (2)
        + approval_bonus (0–3, scaled by approval above 50%)
        + mandate_bonus (0–2, first 12 months after election)
        + crisis_unity_bonus (0–2, during war/disaster if rally effect)
        - gridlock_penalty (0–3, divided government / coalition instability)
        - scandal_penalty (0–4, active scandal)
```

**Cap:** 30 (or 50 with a strong mandate). Surplus carries over.
**Deficit:** You can go negative, but at -5 you face a confidence vote; at -10 the government falls.

### 3.2 Mandate
After an election, the governing party/coalition has a **mandate** for 12 months:
- +20% policy success chance for policies in their platform.
- +2 PC/month.
- Public expects delivery; unmet promises cause approval decay.

### 3.3 Decrees vs laws
| Tool | Speed | Legitimacy cost | Durability |
|---|---|---|---|
| Decree / executive order | Immediate | High (especially in democracies) | Reversible by next government; court challenges |
| Legislation | 1–6 months | Low if passed | Durable; harder to repeal |
| Constitutional amendment | 6–24 months | Very high | Very durable |
| Treaty | 3–12 months | Medium | Binding; withdrawal costs reputation |

## 4. The Monthly Report (Newspaper)

The report is the primary feedback surface. It is generated from the simulation, not hand-written.

### 4.1 Structure
```
┌──────────────────────────────────────────────────────────────┐
│ THE [COUNTRY] HERALD                    [Month Year]  [☰]  │
├──────────────────────────────────────────────────────────────┤
│ HEADLINE: The single most consequential change this month    │
│ Subhead: Why it happened, in one sentence                    │
│ [Why?] [Full story]                                          │
├──────────────────────────────────────────────────────────────┤
│ SECOND STORY          │  ECONOMY                            │
│ • Election result     │  GDP: +0.3% ▲  Inflation: 4.2% ▲    │
│ • War update          │  Unemployment: 7.1% ▼               │
│ • Scandal             │  Debt/GDP: 68% ▲                    │
├──────────────────────────────────────────────────────────────┤
│ WORLD BRIEF                                                   │
│ • Neighbor holds snap election                                │
│ • Oil prices fall 6%                                          │
│ • Great power signs trade deal                                │
├──────────────────────────────────────────────────────────────┤
│ OPINION: "The government's housing policy is a betrayal"      │
│ LETTERS: Three reader reactions                               │
│ WEATHER: Drought continues in the south                       │
└──────────────────────────────────────────────────────────────┘
```

### 4.2 Headline generation
- Rank changes by **impact score** = magnitude × salience × novelty.
- Templates per domain with variables (country, group, number, minister).
- Tone varies by outlet ideology (government-friendly, opposition, business, tabloid).
- Avoid repetition: cooldowns and synonym pools.

### 4.3 "Why?" panel
For any metric:
```
GDP growth: +0.3% (prev +0.1%)
Top contributors:
  +0.4%  Export demand from [Country] (electronics)
  +0.2%  Government infrastructure spending
  +0.1%  Household consumption
  -0.2%  Energy import prices
  -0.2%  Strike in transport sector
Net: +0.3%
[Show 12-month history] [Show causal graph] [Explain model]
```

## 5. Event Cadence & Pacing

### 5.1 Event types
| Type | Frequency | Player agency | Examples |
|---|---|---|---|
| Ambient | 2–4/turn | None (flavor/world) | Weather, sports, cultural trends |
| Decision | 1–3/turn | Choose option | Cabinet dispute, foreign offer |
| Crisis | 1 every 2–4 turns | Must respond | Protest, border incident, bank run |
| Chain | Triggered | Varies | Drought → food prices → riots |
| Election | Per cycle | Campaign | National, regional, midterm |
| War | Per war | Command | Battles, peace talks |
| Personal | 1 every 3–5 turns | Relationship | Minister scandal, family, health |

### 5.2 The Crisis Director
A meta-system that ensures pacing:
- Tracks **tension** (0–100): rises with unresolved problems, falls with resolution.
- If tension is too low for too long, injects a moderate event.
- If tension is too high, offers a lull (aid offer, good news, ceasefire).
- Respects player difficulty and scenario tone.
- Never cheats: events are drawn from valid pools with weights.

### 5.3 Quiet months
Not every month needs a crisis. Quiet months are for:
- Budget planning
- Long-term investment
- Relationship building
- Reading the world
- Letting policies work

Target: **60% of turns have a meaningful decision; 25% are quiet; 15% are crises.**

## 6. Win, Loss & Legacy

### 6.1 No single win
The game is a sandbox with a score. At the end of the campaign (or when the player retires), a **Legacy Report** evaluates the nation across six dimensions.

### 6.2 Legacy Score
Each dimension 0–100, weighted by scenario:

| Dimension | Measures | Example indicators |
|---|---|---|
| **Prosperity** | GDP per capita, growth, employment, poverty | Real GDP/capita, unemployment, poverty rate |
| **Freedom** | Civil liberties, political rights, rule of law | Freedom index, press freedom, judicial independence |
| **Security** | Internal safety, external defense, stability | Crime, terrorism, war outcomes, coup risk |
| **Influence** | Global standing, alliances, soft power | Alliance count, UN votes, soft power index |
| **Culture** | Cultural vitality, identity, social trust | Cultural exports, trust, education, heritage |
| **Sustainability** | Environment, resources, fiscal health | Emissions, resource depletion, debt/GDP |

**Overall Legacy = weighted average × difficulty multiplier + scenario bonuses.**

Grades: Failing State → Fragile → Stable → Prosperous → Great Power → Civilization Changer.

### 6.3 Loss conditions
| Condition | Trigger | Result |
|---|---|---|
| Election loss | Lost democratic election | You become opposition; can return next cycle (not game over unless ironman "retire" option) |
| No-confidence vote | PC < -10 or coalition collapses | Government falls; snap election or opposition period |
| Coup | Military loyalty low + trigger | Game over in ironman; new regime in sandbox |
| Revolution | Unrest > threshold + no concession | Game over in ironman; regime change |
| State collapse | Multiple failures (debt, security, legitimacy) | Game over |
| Annexation | Lost war + occupied capital | Game over |
| Nuclear annihilation | Nuclear exchange | Game over |
| Assassination | Low security + high profile | Succession crisis; possible game over |

**Design principle:** Failure should be *interesting*, not just a restart. Most losses lead to a new role (opposition, exile, junta) rather than a hard game over. Ironman mode makes failure permanent.

### 6.4 Retirement
At the end of the campaign, the player retires and the Legacy Report is generated. The player can continue in "endless" mode.

## 7. Difficulty

Difficulty changes **constraints and AI behavior**, not hidden dice.

| Setting | Easy | Normal | Hard | Ironman |
|---|---|---|---|---|
| Starting PC | 20 | 10 | 5 | 10 |
| Economic volatility | 0.7× | 1.0× | 1.3× | 1.0× |
| Event severity | 0.7× | 1.0× | 1.3× | 1.0× |
| AI aggression | Low | Normal | High | Normal |
| AI competence | 0.8× | 1.0× | 1.15× | 1.0× |
| Fog of war | Off | Partial | Full | Full |
| Saves | Any | Any | Any | Single autosave |
| Loss | Soft | Soft | Soft | Permanent |

**Custom difficulty:** sliders for economy, politics, war, events, AI, and information.

**No AI cheating:** AI countries use the same models and information (with fog of war). Difficulty adjusts decision quality and risk tolerance, not resource multipliers (except a small, disclosed "AI efficiency" factor at Hard+).

## 8. Scenarios

### 8.1 Sandbox
- Pick any country, any start date (2025 default).
- Custom country generator.
- Adjustable world settings (resource abundance, climate severity, AI aggression).
- No time limit.

### 8.2 Scenario packs (v1.0)
| Scenario | Country | Challenge |
|---|---|---|
| **The Debt Trap** | Middle-income democracy | Avoid default while winning reelection |
| **The Breakup** | Multi-ethnic state | Hold the union together |
| **The Tiger Cub** | Low-income autocracy | Industrialize without losing control |
| **The Old Lion** | Declining great power | Manage relative decline |
| **The Powder Keg** | Small state between rivals | Survive without being crushed |
| **The Green Transition** | Fossil-fuel exporter | Diversify before demand collapses |
| **The Pandemic** | Any | Manage health, economy, and legitimacy |
| **The Coup** | Fragile democracy | Prevent or survive a military takeover |
| **The Reunification** | Divided nation | Peaceful or forceful unification |
| **The Island** | Small island state | Climate adaptation and survival |

### 8.3 Challenge modes
- **One Term:** 4 years, highest legacy.
- **No Borrowing:** balanced budget every year.
- **Autarky:** no trade.
- **Nuclear Taboo:** no nuclear weapons.
- **Democratic Purist:** no decrees, no repression.
- **Speedrun:** highest GDP/capita in 10 years.

## 9. Session Design

### 9.1 Typical session (phone, 15 min)
- 2 min: read report, skim world brief.
- 5 min: adjust budget, decide on 1–2 policies, respond to an event.
- 3 min: diplomacy or military orders.
- 1 min: end turn, watch resolution.
- 4 min: read consequences, plan next turn.

### 9.2 Long session (tablet, 60 min)
- 8–12 turns.
- Deep dives into economy, war, or politics.
- Scenario objectives.
- Mod browsing.

### 9.3 Save/load
- Autosave at turn start and after resolution.
- 3 manual slots + quicksave.
- Ironman: single autosave, no manual saves, no reload.
- Save anywhere, including mid-turn (action queue persisted).
- Cloud backup optional (local export/import file), no account.

Harbor Recovery opens the Saves panel on launch when it finds existing saves. It offers three manual slots, a quicksave, and the latest and previous automatic checkpoints. Quicksave keeps the original save path.

The game stores the opening state on the first launch, captures queued choices before resolving each month, and writes the settled world afterward. It also saves the confirmed government handover. Each file is written to a temporary file and flushed before replacement. If the newest file is missing or fails verification, loading tries its previous copy. The Saves panel identifies which file will be loaded and which month it covers.

Starting a new campaign leaves the existing files available until the first new turn replaces the automatic checkpoints. Manual slots remain separate from the autosave rotation.

## 10. Onboarding

### 10.1 Tutorial (15–25 min)
1. **The Map** — find your country, neighbors, resources.
2. **The Report** — read the newspaper, understand a "Why?" panel.
3. **The Budget** — balance revenue and spending; see consequences.
4. **A Policy** — enact one policy; watch approval and economy react.
5. **An Event** — make a choice with a delayed consequence.
6. **An Election** — campaign, win/lose, form a government.
7. **The World** — sign a trade deal, respond to a foreign crisis.
8. **A War** — deploy, supply, resolve a short conflict (optional).

#### Harbor Recovery first session

New players can start or skip the English tutorial from the opening screen. The Tutorial button reopens it during play. It asks players to set January’s income tax rate, decide whether to fund grain dryer repairs, and settle Cedar Basin’s council dispute after the February accounts close. The review pages use the live campaign’s budget, demand, agricultural output, capacity, and government approval. The selected council response creates its own later briefing in the Herald and Inbox.

The tutorial advances the normal campaign. Closing the tutorial leaves the current month and decisions available in the regular dashboard. Reopening it after loading a campaign resumes from the relevant month or recorded council response.

### 10.2 Guided first year
- Advisor prompts at key moments.
- Objectives: "Keep inflation below 6%," "Pass a budget," "Win the election."
- Tooltips unlock progressively; advanced panels hidden until relevant.

### 10.3 Glossary
- Searchable glossary for every term (GDP, Gini, Lanchester, PR, tariff, etc.).
- Inline definitions on long-press.
- "Explain like I'm 15" toggle.

## 11. Turn Resolution Performance Budget

| Task | Budget (mid-range phone) |
|---|---|
| Load state | 50 ms |
| Fiscal/monetary | 20 ms |
| Production/labor/prices (Tier A) | 120 ms |
| Trade clearing | 150 ms |
| Politics/approval | 40 ms |
| AI diplomacy (200 countries) | 100 ms |
| Military/war sub-ticks | 150 ms |
| Society/environment | 60 ms |
| Events | 30 ms |
| Save | 80 ms |
| **Total** | **< 800 ms** |

Stretch target: **< 2 s** on 4 GB devices, **< 500 ms** on flagship.

## 12. The Core Loop in One Diagram

```
        ┌──────────────┐
        │   BRIEFING   │◄─────────────────────────┐
        └──────┬───────┘                          │
               │                                  │
        ┌──────▼───────┐                          │
        │   GOVERN     │  budget, policy,         │
        │              │  diplomacy, war, intel   │
        └──────┬───────┘                          │
               │                                  │
        ┌──────▼───────┐                          │
        │   RESOLVE    │  deterministic sim       │
        └──────┬───────┘                          │
               │                                  │
        ┌──────▼───────┐                          │
        │ CONSEQUENCES │  newspaper, approval,    │
        │              │  world, legacy           │
        └──────┬───────┘                          │
               │                                  │
               └──────────────────────────────────┘
```

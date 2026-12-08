# 00 — Vision & Scope

## 1. The Fantasy

> You are the long arc of a nation made flesh. Not a hero. Not a tyrant. The institution that persists.

The player is the **Sovereign Office** — an abstraction representing the continuity of the state across governments. You inherit a country with history, problems, and obligations. You do not control every lever; you influence, negotiate, and decide. You can be voted out. You can be overthrown. You can be remembered.

The fantasy has three layers:

1. **The intellectual fantasy** — "I can see how a country actually works." Macroeconomics, trade, coalitions, logistics, demographics, all connected and inspectable.
2. **The dramatic fantasy** — "My decisions have human weight." A minister's betrayal, a city under siege, a generation radicalized by a war I started.
3. **The sandbox fantasy** — "What if?" What if this country liberalized? What if it nationalized its oil? What if it stayed neutral? What if it went nuclear?

## 2. Target Audience

### Primary: The Systems Tourist (60%)
- Age 18–40, plays on phone during commute or before bed
- Has played Democracy 4, Victoria 3, Civilization, or NationStates
- Wants depth but not a spreadsheet; wants to understand, not memorize
- Willing to pay $5–10 for a premium mobile game
- Values offline play and no ads

### Secondary: The Geopolitics Nerd (25%)
- Reads Foreign Affairs, follows elections and wars
- Wants realistic trade, alliances, and military logic
- Will tolerate more complexity if it is legible
- Likely to make content, wikis, and mods

### Tertiary: The Narrative Player (15%)
- Came for Suzerain-like dilemmas and characters
- Needs the human layer to stay engaged
- May play on easy mode with heavy story focus

### Anti-audience
- Players who want a fast conquest game with no internal management
- Players who want a pure text adventure with no numbers
- Players who refuse to read tooltips

## 3. Design Pillars (Expanded)

### 3.1 Legible Depth
**Rule:** If a player cannot answer "why did this happen?" in under 10 seconds, the UI has failed.

Implementation:
- Every metric has a **Why?** panel: top 5 positive contributors, top 5 negative, net change, and a 12-month sparkline.
- Every policy card shows **direct effects**, **indirect effects**, **who supports/opposes**, **cost**, **implementation delay**, and **risk**.
- The turn report is a **newspaper**, not a log: headlines generated from the most consequential changes, with a "what happened / why / what's next" structure.
- A **causal graph** view lets advanced players trace chains (e.g., drought → food prices → urban unrest → police crackdown → international condemnation → aid cut).
- No hidden modifiers. If a number is affected by something, that something is listed.

### 3.2 A Living World
**Rule:** The world must produce at least one interesting change per turn that the player did not cause.

Implementation:
- All countries have goals, personalities, and memory.
- Trade routes reprice and reroute.
- Elections, coups, and wars happen off-screen.
- Great powers pursue grand strategies.
- The player receives a **World Brief** each turn: 3–5 developments, with the option to dig deeper.
- AI countries can surprise the player: a rival democratizes, a ally defects, a small state becomes a tech hub.

### 3.3 Consequences Over Time
**Rule:** Every major decision should have at least one consequence the player did not intend.

Implementation:
- **Implementation lags:** policy effects ramp over 3–24 months.
- **Sunk costs:** infrastructure and institutions are expensive to reverse.
- **Path dependence:** early industrialization shapes comparative advantage for decades.
- **Unintended consequences:** subsidies create dependency; repression creates martyrs; victory creates veterans; aid creates corruption.
- **Generational effects:** education, health, and war trauma persist across cohorts.

### 3.4 Human Stakes
**Rule:** At least once per session, the player should feel something about a person, not a number.

Implementation:
- **Cabinet:** 8–12 ministers with competence, loyalty, ideology, ambition, and secrets.
- **Rivals:** opposition leaders, generals, oligarchs, foreign leaders with memory.
- **Scenes:** election night, cabinet crisis, war cabinet, peace conference, protest standoff, coup attempt.
- **The newspaper:** named journalists, op-eds, scandals, human-interest stories.
- **Consequences:** a minister you fired may become your opponent; a general you humiliated may coup you.

### 3.5 Respect the Player
**Rule:** The player owns the game and their time.

Implementation:
- Fully offline after install.
- Pause and save anytime; autosave each turn; 3 manual slots + ironman.
- No ads, no energy, no timers, no loot boxes, no gacha.
- No account required.
- No telemetry by default; opt-in beta telemetry only.
- Moddable data and events.
- Accessibility: font scaling, colorblind palettes, reduced motion, screen-reader-friendly menus, difficulty customization.

## 4. Platform Constraints (Android First)

| Constraint | Target | Implication |
|---|---|---|
| OS | Android 9+ (API 28) | Covers ~95% of active devices |
| RAM | 3 GB min, 4 GB target | Simulation must fit in < 1.2 GB |
| Storage | < 150 MB APK, < 250 MB installed | Compress art; vector map; share data |
| Screen | 5.5"–13", portrait and landscape | Responsive layout; no tiny tap targets |
| CPU | Mid-range 2020+ (Snapdragon 6-series) | Turn < 2 s; UI 60 fps |
| Battery | < 8% per hour of active play | Avoid continuous simulation; tick on demand |
| Input | Touch only | Large tap targets, swipe, long-press, no hover |
| Network | None required | All data bundled; no cloud dependency |
| Distribution | Google Play + direct APK | AAB for Play; universal APK for sideload |

### Why mobile-first matters
- The core loop is turn-based, which suits short sessions.
- The map and dashboards work well on touch.
- Offline play is a differentiator in the genre.
- Mobile has a large underserved audience for deep sims.

### What we will *not* do on mobile
- No real-time twitch combat.
- No 3D globe with expensive shaders.
- No always-online multiplayer at launch.
- No live-service seasons.

## 5. Scope Boundaries (v1.0)

### In scope
- 200 real-world countries with 2025 baseline data
- ~3,500 admin-1 provinces
- 20 economic sectors, 24 population groups
- 220 policies, 600 events
- Full politics, economy, trade, diplomacy, war, culture, environment
- Single-player, offline, deterministic
- Scenario editor (light), mod support (data + events)
- 8 languages

### Out of scope for v1.0
- Multiplayer (async or real-time)
- 3D graphics
- City-level simulation
- Individual person agents (except named characters)
- Real-time combat
- User-generated content marketplace
- Console/PC launch (planned for v1.1)
- Full historical scenarios before 2025
- Space colonization / sci-fi

### Deliberately abstracted
- Corporate micro-management (firms are aggregated by sector/size)
- Individual voter behavior (groups, not people)
- Tactical battlefield (theater/province level, not squad level)
- Legal case-by-case detail (court rulings are probabilistic)
- Religious doctrine (adherence and institutions, not theology)

## 6. Tone & Content

### Tone
- **Grounded, wry, humane.** The newspaper has personality. The advisor is smart but fallible. The world is serious but not grimdark.
- **No glorification of atrocity.** War is costly, messy, and morally weighty. Civilian harm is modeled and has consequences.
- **No real living politicians.** Use fictional leaders and parties to avoid defamation, harassment, and election interference concerns. Country stats and geography are real.
- **Sensitivity-aware.** Content toggles for scenarios involving ongoing conflicts, genocide, torture, and sexual violence (handled abstractly, never graphically).

### Rating target
- **PEGI 12 / ESRB T** for violence, language, and mature themes.
- War depicted abstractly (map counters, casualty numbers, headlines), not graphically.
- Drug trade, corruption, and prostitution referenced but not depicted.
- Option for "family-friendly" mode that removes profanity and graphic descriptions.

## 7. What Makes It Fun?

Simulation is not automatically fun. The fun comes from:

1. **Agency under constraint** — you have real choices with real tradeoffs.
2. **Legibility** — you understand *why* things happen, so you can plan.
3. **Surprise** — the world does things you didn't expect, but they make sense in hindsight.
4. **Expression** — you can build the country you believe in (social democracy, developmental state, libertarian haven, theocracy, technocracy).
5. **Mastery** — systems reward learning; a good player can steer a poor country to prosperity.
6. **Story** — characters and events make the numbers mean something.
7. **Legacy** — the end-of-campaign report tells the story of your tenure.

### The "one more turn" hooks
- A crisis is unresolved at the end of the month.
- An election is two months away.
- A war is at a tipping point.
- A new technology or policy unlocks.
- A rival's insult demands a response.
- The newspaper teases a scandal.

## 8. Competitive Landscape

| Game | Strength | Weakness | SOVEREIGN's edge |
|---|---|---|---|
| Democracy 4 | Policy causality, accessibility | Shallow economy, static world | Real economy + living world |
| Victoria 3 | Production, pops, markets | Opaque, PC-only, politics abstract | Mobile, legible, politics deep |
| Suzerain | Narrative, character | No systemic sim | Systems underneath the story |
| NationStates | Breadth of issues, community | No real simulation | Actual models, not text choices |
| Nations: Country Simulator | Mobile, map, accessibility | Shallow | Depth without losing accessibility |
| Capitalism Lab | Business depth | Not a country sim | Whole-of-society scope |
| Geopolitics sims | Realism | Often dry or janky | Polish, UX, human layer |

## 9. Player Personas & First 30 Minutes

### Persona A — "The Reformer" (systems tourist)
- Picks a middle-income democracy with a debt problem.
- Wants to fix the economy without losing the election.
- First 30 min: tutorial, budget overview, three policy choices, first election.
- Hook: "I raised taxes, lost the election, and the new government reversed everything. I need to build a coalition next time."

### Persona B — "The Hawk" (geopolitics nerd)
- Picks a regional power with a disputed border.
- Wants to win a war and reshape the region.
- First 30 min: military overview, alliance map, war plan, first skirmish.
- Hook: "My offensive stalled because I didn't stockpile ammunition. I need to fix my supply chain."

### Persona C — "The Storyteller" (narrative player)
- Picks a small country with a charismatic leader.
- Wants to survive a crisis and build a legacy.
- First 30 min: character introductions, a drought, a protest, a foreign aid offer.
- Hook: "I accepted the aid, but the strings attached cost me my health minister."

## 10. Success Criteria for the Vertical Slice

The vertical slice is successful if:
- A new player can complete the tutorial and one year of play in under 45 minutes.
- The player can explain three cause-and-effect chains without opening a wiki.
- The economy reacts plausibly to three policy changes (tax, subsidy, rate hike).
- An election produces a surprising but explicable result.
- A short war is resolved with logistics mattering.
- The turn time is under 500 ms on a 4 GB device.
- 7 of 10 playtesters say "I want to keep playing."

If these fail, we revise the design before scaling content.

## 11. Anti-Goals

We will not:
- Add ads, energy systems, or gacha to "improve monetization."
- Simulate individual humans at 1:1 scale.
- Use LLMs at runtime for core simulation (offline, deterministic, cost).
- Chase photorealistic graphics.
- Build multiplayer before the single-player is excellent.
- Use real living politicians as characters.
- Hide mechanics behind DLC.
- Require an account or internet.
- Add a "win button" that bypasses the simulation.

## 12. The One-Sentence Vision

**SOVEREIGN is a mobile-first, offline, deterministic country simulator where every number has a cause, every choice has a cost, and the world keeps moving without you.**

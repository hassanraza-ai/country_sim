# 10 — Content, Data & Events

> **Design goal:** A simulation is only as good as the world it simulates. The data must be credible, the events must feel authored, and the content pipeline must scale to 200 countries without exploding.

## 1. World Data Strategy

### 1.1 Real world, fictional leaders
SOVEREIGN uses:
- **Real geography:** borders, provinces, terrain, resources, climate.
- **Real aggregate statistics:** population, GDP, trade, military spending, institutions (calibrated to ~2025).
- **Fictional political leaders and parties:** avoids defamation, election interference, and harassment; keeps the game evergreen.
- **Real international organizations and treaties:** with generic names where legally sensitive (e.g., "World Trade Organization" is fine; use real names for public institutions, but avoid implying real current officials' endorsements).
- **Alt-history framing:** "2025, a world very much like ours."

This gives authenticity without the legal and ethical hazards of putting real living politicians in a game where players can assassinate, bribe, or invade them.

### 1.2 Data sources
| Domain | Source | License/Notes |
|---|---|---|
| Population, GDP, trade | World Bank Open Data | CC BY 4.0 |
| Bilateral trade | UN Comtrade, CEPII BACI | Custom/registration; attribute |
| Government finance | IMF WEO, GFS | Attribution required |
| Military spending, arms | SIPRI | Attribution, non-commercial? Check |
| Institutions, democracy | V-Dem, Polity, Freedom House | Check licenses; V-Dem CC BY-SA? |
| Conflict | Correlates of War, UCDP | Attribution |
| Geography | Natural Earth | Public domain |
| Resources | USGS, EIA, BP Statistical Review | Check licenses |
| Culture | Hofstede (do not copy), Inglehart-WVS (check) | Derive original axes |
| Health | WHO, IHME | Attribution |
| Education | UNESCO, World Bank | Attribution |
| Climate | IPCC, World Bank Climate Portal | Attribution |
| Flags | Public domain (most) | Verify per flag |

**Rule:** Every data point in the shipped game has a source, a year, and a license note in `data/SOURCES.md`. When in doubt, derive or approximate rather than copy a proprietary index.

### 1.3 Data pipeline
```
Raw sources → ingest → normalize → impute missing → reconcile → aggregate to game schema
→ calibrate → validate → package (SQLite/JSON) → ship
```

Tools: Python (pandas, geopandas), Jupyter notebooks, schema validators.

### 1.4 Missing data
- Use regional medians, regression imputation, or expert priors.
- Flag imputed values; allow mods to override.
- Never let missing data produce NaN in the simulation.

### 1.5 Baseline year
- Default: **2025**.
- Provide alternate start dates (2000, 1990) as DLC/scenarios if data allows.
- Future scenarios (2030, 2050) use projections.

## 2. Country Dossier

Each country needs ~150–300 data points. Structure:

```
Country {
  identity: name, code, flag, capital, region, governmentType
  geography: area, borders, coastline, terrain, climate, provinces
  demography: population, cohorts, urbanization, ethnic/religious composition
  economy: GDP, GDP/capita, sectors, trade, debt, currency, reserves
  resources: energy, minerals, arable land, water
  military: personnel, equipment, budget, doctrine, nuclear status
  politics: regime, institutions, parties, leaders, election schedule
  society: education, health, inequality, media, crime
  culture: values, language, religion, soft power
  diplomacy: alliances, treaties, disputes, orgs
  environment: emissions, energy mix, climate risk
}
```

### 2.1 Fictional leaders
Generate:
- Name from country-appropriate name pools.
- Age, background, ideology, personality, competence, corruption.
- Party affiliation.
- Portrait (procedural or illustrated).
- Biography (template + data).
- Secrets and ambitions.

### 2.2 Party generation
- Use real party systems where safe? Better: fictional parties with plausible ideologies and names.
- Example: "National Renewal Party," "Social Democratic Alliance," "People's Voice," "Green Future," "Liberty Front."
- Each has ideology, base groups, leadership, history.

### 2.3 Province data
- Admin-1 boundaries (Natural Earth).
- Population, GDP share, resources, terrain, infrastructure, ethnic composition.
- ~3,500 provinces globally; 10–40 per country.
- Tier A provinces get full simulation; others aggregate.

## 3. Event System

### 3.1 Event anatomy
```
Event {
  id
  title
  category (economy, politics, society, diplomacy, war, environment, culture, personal)
  weight
  cooldown
  trigger (conditions)
  context (who, where, why)
  body (narrative text, variables)
  options [ {
    text
    requirements
    effects (immediate, delayed)
    risks
    followUp
    tone
  } ]
  art
  sound
  tags
}
```

### 3.2 Trigger language
JSON-based, safe, composable:
```
{
  "all": [
    {"country.inflation": {"gt": 0.08}},
    {"country.approval": {"lt": 40}},
    {"country.government.type": {"eq": "democracy"}},
    {"random": {"chance": 0.2}}
  ]
}
```
Operators: `eq, ne, gt, gte, lt, lte, in, contains, between`.
Combinators: `all, any, not`.
Functions: `random`, `count`, `avg`, `max`, `min`, `hasPolicy`, `atWar`, `relation`.

### 3.3 Effects
```
{
  "country.approval": {"add": -3},
  "country.budget.balance": {"add": -0.5},
  "group.farmers.grievance": {"add": 5},
  "country.stability": {"add": -2},
  "schedule": {"event": "protest_wave", "inMonths": 2}
}
```
- Immediate and delayed effects.
- Probability-weighted outcomes.
- Hidden effects (discovered later via "Why?").

### 3.4 Event chains
```
drought → food_prices → urban_unrest → crackdown → international_condemnation → aid_cut
```
- Each link has its own trigger and options.
- Chains can branch based on player choices.
- Cooldowns prevent loops.

### 3.5 Event pools
| Pool | Size (v1.0) | Examples |
|---|---|---|
| Economic | 120 | Recession, bank run, oil shock, strike, trade deal |
| Political | 120 | Scandal, coalition crisis, court ruling, coup plot |
| Social | 100 | Protest, epidemic, crime wave, migration, sports |
| Diplomatic | 100 | Border incident, summit, sanctions, alliance offer |
| Military | 80 | War, insurgency, mutiny, arms deal, nuclear scare |
| Environmental | 60 | Drought, flood, heatwave, resource discovery |
| Cultural | 40 | Film success, language law, religious tension |
| Personal | 40 | Minister affair, family, health, assassination |
| **Total** | **~660** | |

### 3.6 Event quality rules
- Every event has a **clear stake** and **meaningful choice**.
- No event with a single obvious "correct" answer unless it's a tutorial.
- Choices have **tradeoffs**, not just good/bad.
- Text is **specific**: names, numbers, places.
- Consequences are **legible** in the "Why?" panel.
- Tone matches the outlet/scene.
- No event repeats within 24 months unless it's a recurring crisis.

### 3.7 The Crisis Director
- Monitors tension, player engagement, and system stress.
- Injects events to maintain pacing.
- Avoids piling crises when the player is already overwhelmed.
- Ensures at least one major decision every 2–3 turns.

### 3.8 Harbor Recovery event flow

The [Harbor Recovery content pack](../data/content/harbor-recovery-v1.json) contains 30 events and 40 one-month programs. Events enter the inbox through economic and conflict conditions, scheduled briefings, or an earlier response. Every event has at least two responses. The council repairs, freight booking, and utility reserve decisions each lead to one of two follow-up briefings. Spending, demand effects, and follow-up timing appear in the decision preview. The newspaper records triggers, choices, and applied effects.

The Policies screen offers programs for production, employment, trade, households, and public services alongside the core tax and tariff choices. Players can fund one program in a turn. A program charges its stated cost and changes demand, capacity, or import availability in the named sector. The budget and the Why? panel show program spending separately.

The pack declares its content version and its required [balance revision](../data/balance/harbor-recovery-v1.json). That revision holds tax increments, trade distance scaling, AI economic assumptions, and the abstract conflict tuning. Opening values and the sector, voter-group, trade-route, and theater definitions come from the archived [Harbor Recovery scenario](../data/scenarios/harbor-recovery.json). Save rules 9 use content revision 1, while rules 1–8 retain their original inputs, event catalog, and decision layout. Publish tuning changes in a new revision and bind a new save rules version to that revision.

Catalog loading checks counts, duplicate IDs and names, sector and import references, valid ranges, delays, and follow-up references. Follow-up IDs must increase along a chain, which prevents a branch from cycling back to its source. The core suite exercises all 40 programs and every option across the 30 events using reachable campaign states.

Save rules 15 introduce a separate balance revision for political capital recovery, the monthly administrative capacity allowance, and action costs by program category, diplomatic action, and West Ridge order. [Harbor Recovery governance balance](../data/balance/harbor-governance-v1.json)

Save rules 17 bind the initial cabinet roster, minister competence, and six task definitions to the cabinet balance revision. Task costs draw from the shared government resources, while competence scales savings and sector effects. Each minister can carry out one task per month. [Harbor Recovery cabinet balance](../data/balance/harbor-cabinet-v1.json)

### 3.9 Harbor Recovery guide and crisis director

The [briefing pack](../data/content/harbor-briefings-v1.json) adds ten crises with two responses each. The director checks the settled economy, conflict, diplomacy, and election calendar. It favors current pressure over fallback dates, leaves at least one full turn between alerts, and waits while another crisis is open or the inbox is crowded with recent briefings.

Use Guide for 20 advisor hints, ten character dossiers, the searchable 59-term glossary, and the Herald archive. The Herald publishes a dated issue after each turn using templates for briefings, decisions, effects, crises, budget results, diplomacy, elections, and the handover. The Nation screen links directly to earlier issues.

Save rules 12 retain the current crisis and dated stories. Older campaigns keep their original event catalog and reporting rules. The [portrait notes](harbor-portraits.md) record the cast and generation prompts.

## 4. Narrative & Writing

### 4.1 Voice
- **The newspaper:** wry, grounded, occasionally poetic.
- **Advisors:** distinct personalities (hawk, dove, technocrat, populist, idealist).
- **Foreign leaders:** formal, cultural, strategic.
- **Protesters/ordinary people:** human, specific, not caricatures.

### 4.2 Text generation
- Template-based with variable slots.
- Synonym pools and sentence variants to avoid repetition.
- Context-aware: mentions actual country, leader, numbers, recent events.
- Localization-friendly: no concatenated grammar; use ICU MessageFormat.

### 4.3 Named characters
- Cabinet ministers, opposition leaders, generals, oligarchs, journalists, foreign leaders.
- Each has a dossier, portrait, voice, agenda, secrets.
- Relationships evolve; characters remember.
- Deaths, retirements, betrayals, scandals.

### 4.4 The newspaper
- Front page: 1 lead story, 2–3 secondary.
- Sections: economy, politics, world, society, culture, sport.
- Opinion, letters, cartoons (illustrated).
- Tone varies by outlet.
- Generated from simulation state and event outcomes.

## 5. Scenarios

### 5.1 Scenario definition
```
Scenario {
  id, name, description, difficulty
  startDate
  country
  worldOverrides (resources, alliances, crises)
  objectives (primary, secondary, hidden)
  specialEvents
  victoryConditions
  defeatConditions
  modifiers
  narrativeIntro
}
```

### 5.2 Scenario types
- **Historical-ish:** a country in a recognizable situation.
- **Crisis:** a specific challenge (debt, pandemic, war).
- **Sandbox:** no objectives, full freedom.
- **Challenge:** constraints (no borrowing, autarky).
- **What-if:** alternate history.

### 5.3 Objectives
- Primary: survive, grow, win election, win war, join alliance.
- Secondary: reduce inequality, decarbonize, improve education.
- Hidden: surprise twists.
- Timed: 4-year term, 10-year decade.

## 6. Modding & User Content

### 6.1 Data mods
- Countries, provinces, policies, events, parties, characters, balance.
- JSON/CSV; schema-validated.
- Load order; conflict detection.

The policy mod validator loads an ordered list of JSON files against Harbor Recovery content revision 1. Each file declares its schema version, mod ID, base content version, and full replacements for existing policy IDs. Two mods that replace the same program produce a diagnostic naming the earlier mod and the conflicting file. The validator also reports malformed JSON, unknown sectors, duplicate titles, and unsupported values. The prototype produces an in-memory policy catalog for validation. Campaign selection and save compatibility for active mods remain separate work. [Sample policy mod](../data/mods/example-port-repairs.json)

```sh
dotnet build tools/mod-check/Sovereign.ModCheck.csproj -c Release -m:1 --disable-build-servers
dotnet tools/mod-check/bin/Release/net8.0/Sovereign.ModCheck.dll data/mods/example-port-repairs.json
```

### 6.2 Event mods
- JSON event definitions with trigger/effect DSL.
- Localization files.
- Art assets (optional).

### 6.3 Script mods (v1.1)
- Sandboxed Lua for advanced logic.
- API for reading state and scheduling effects.
- No network, no filesystem beyond mod folder.

### 6.4 Mod distribution
- Import `.zip` from device storage.
- In-game mod manager: enable/disable, load order, validation.
- Share via file, not a marketplace (v1.0).

### 6.5 Mod compatibility
- Semantic versioning.
- Deprecation warnings.
- Save compatibility checks.

## 7. Localization

### 7.1 Languages (v1.0)
English, Spanish, Portuguese (Brazil), French, German, Russian, Simplified Chinese, Japanese.

### 7.2 Localization rules
- ICU MessageFormat for plurals/gender.
- No hard-coded strings.
- Context notes for translators.
- Pseudo-localization testing.
- Font support (CJK, Cyrillic, Arabic later).
- Text expansion (German +30%).

The first-session tutorial uses English, Spanish, French, and Brazilian Portuguese Godot gettext catalogs, selected through the system locale. Translator notes describe the arguments for formatted messages. Scenario content such as the policy and crisis names comes from the English campaign data. The dashboard smoke test checks English fallback, translated tax lessons, the French funding lesson, and the English tax lesson with expanded pseudolocalization. It checks formatted tax values, choice explanations, and access to the primary action. [English catalog](../game/locale/tutorial.en.po) · [Spanish catalog](../game/locale/tutorial.es.po) · [French catalog](../game/locale/tutorial.fr.po) · [Brazilian Portuguese catalog](../game/locale/tutorial.pt_BR.po)

### 7.3 Cultural adaptation
- Sensitive topics localized carefully.
- Date/number formats.
- Currency display.
- Historical references checked.

## 8. Content Pipeline & Tools

### 8.1 Tools
- **Event editor:** visual editor with trigger/effect builders, preview, validation.
- **Country editor:** edit dossier, see derived stats.
- **Balance spreadsheet:** import/export CSV.
- **Localization manager:** string extraction, translation status.
- **Scenario editor:** objectives, overrides, events.
- **Validator:** schema, references, balance warnings.

### 8.2 Workflow
```
Design → Write → Data → Validate → Playtest → Iterate → Localize → Ship
```

### 8.3 Content budget
| Content | v1.0 target | Writer-weeks |
|---|---|---|
| Events | 600 | 40 |
| Policies | 220 | 20 |
| Countries | 200 dossiers | 30 |
| Characters | 2,000 | 25 |
| Newspaper templates | 200 | 8 |
| Scenarios | 10 | 12 |
| Tutorial | 1 | 6 |
| Glossary | 300 terms | 4 |

## 9. Content Quality Checklist

For every event:
- [ ] Does it have a clear stake?
- [ ] Are the choices meaningfully different?
- [ ] Are the consequences legible?
- [ ] Is the text specific and well-written?
- [ ] Does it respect the tone and rating?
- [ ] Is it localized-ready?
- [ ] Does it avoid real-person defamation?
- [ ] Is it balanced (no dominant strategy)?
- [ ] Does it interact correctly with other systems?
- [ ] Has it been playtested?

## 10. Data Ethics

- Attribute sources.
- Do not use proprietary indices without permission.
- Avoid stereotypes in generated content.
- Represent countries with nuance, not caricature.
- Include content warnings for sensitive scenarios.
- Allow players to disable sensitive content.
- Do not use real living politicians.
- Do not depict graphic atrocities.
- Consult sensitivity readers for conflict-related content.

## 11. Example: Event Definition

```json
{
  "id": "econ_oil_shock_01",
  "title": "Oil Prices Spike After Gulf Incident",
  "category": "economy",
  "weight": 10,
  "cooldown": 24,
  "trigger": {
    "all": [
      {"world.oilPriceChange": {"gt": 0.25}},
      {"country.energy.importDependence": {"gt": 0.4}}
    ]
  },
  "body": "Crude prices jumped 31% overnight after an attack on a tanker in the Gulf. Your energy minister warns that pump prices could rise within weeks. The opposition is already calling for a fuel tax cut.",
  "options": [
    {
      "text": "Release strategic reserves",
      "effects": [
        {"country.energy.price": {"add": -0.08}},
        {"country.budget.balance": {"add": -0.2}},
        {"country.approval": {"add": 2}}
      ]
    },
    {
      "text": "Cut fuel taxes temporarily",
      "effects": [
        {"country.inflation": {"add": -0.4}},
        {"country.budget.balance": {"add": -0.6}},
        {"country.approval": {"add": 4}},
        {"country.environment.emissions": {"add": 0.5}}
      ]
    },
    {
      "text": "Accelerate renewables",
      "effects": [
        {"country.energy.renewableShare": {"add": 1}},
        {"country.budget.balance": {"add": -0.4}},
        {"group.business.approval": {"add": -2}},
        {"schedule": {"event": "green_jobs_boom", "inMonths": 18}}
      ]
    }
  ]
}
```

## 12. Content Risks

| Risk | Mitigation |
|---|---|
| Repetitive events | Large pool, cooldowns, variants |
| Tone-deaf content | Sensitivity review, content toggles |
| Real-world bias | Multiple perspectives, fictional leaders |
| Localization errors | Professional translators, context notes |
| Balance exploits | Playtesting, Monte Carlo |
| Content bloat | Modular packs, post-launch updates |
| Legal issues | Licenses, attribution, no real politicians |

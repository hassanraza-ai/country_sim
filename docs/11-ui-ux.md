# 11 — UI / UX

> **Design goal:** A phone screen is not a spreadsheet. The interface must make a deep simulation feel calm, legible, and even beautiful. Every screen answers one question and offers one next step.

## 1. UX Principles

1. **One question per screen.** The overview answers "how is my country?"; the economy screen answers "why?"; the budget answers "what can I afford?"
2. **Progressive disclosure.** Show the headline; tap for detail; long-press for the model.
3. **Thumb-first.** Primary actions at the bottom; destructive actions require confirmation.
4. **No dead ends.** Every alert links to the relevant screen and a suggested action.
5. **Charts over tables.** Sparklines, bars, and maps before numbers.
6. **Color with meaning, not decoration.** Consistent semantic colors; colorblind-safe palettes.
7. **Motion with purpose.** Turn resolution animates causality, not confetti.
8. **Readable at a glance.** Minimum 14 sp body text; scalable to 200%.
9. **Works offline, one-handed, in bright sunlight.**
10. **Respect the player's time.** No forced waits, no artificial friction.

## 2. Information Architecture

```
Root
├── Map (home)
│   ├── World view
│   ├── Country view
│   └── Province view
├── Nation
│   ├── Overview
│   ├── Economy
│   ├── Politics
│   ├── Society
│   ├── Military
│   ├── Environment
│   └── Regions
├── World
│   ├── Countries
│   ├── Diplomacy
│   ├── Organizations
│   ├── Trade
│   └── Conflicts
├── Decisions
│   ├── Inbox
│   ├── Policies
│   ├── Budget
│   ├── Cabinet
│   └── Intelligence
└── Menu
    ├── Save/Load
    ├── Settings
    ├── Glossary
    ├── Mods
    └── Credits
```

### 2.1 Bottom navigation (5 tabs)
| Tab | Icon | Purpose |
|---|---|---|
| Map | Globe | Geography, military, trade routes |
| Nation | Flag | Domestic dashboard |
| World | Handshake | Diplomacy, AI countries |
| Decide | Gavel | Inbox, policies, budget |
| Menu | ☰ | Save, settings, glossary |

On tablets, use a left rail with labels; on phones, bottom tabs.

## 3. Home Screen: The Map

### 3.1 Map modes
| Mode | Shows | Use |
|---|---|---|
| Political | Countries, borders, alliances | Orientation |
| Terrain | Mountains, rivers, climate | War, infrastructure |
| Population | Density, cities | Society, unrest |
| Economy | GDP, industry, trade | Investment |
| Resources | Oil, gas, minerals, water | Strategy |
| Infrastructure | Roads, rail, ports, power | Logistics |
| Military | Deployments, bases, fronts | War |
| Unrest | Protests, insurgency, crime | Security |
| Diplomacy | Relations, alliances, sanctions | Foreign policy |
| Culture | Language, religion, identity | Society |
| Environment | Emissions, climate risk | Green policy |
| Trade routes | Flows, chokepoints | Trade |

### 3.2 Map interaction
- **Tap** a country/province → dossier card.
- **Long-press** → compare with home country.
- **Pinch** to zoom; **drag** to pan.
- **Two-finger tap** → reset view.
- **Layer button** → map modes.
- **Search** → country, city, resource.

### 3.3 Map visual style
- Vector polygons with subtle terrain shading.
- Country fills by map mode (choropleth).
- Borders: thin, high contrast.
- Icons: resource, military, unrest, trade.
- Labels: country names at zoom; cities at closer zoom.
- Performance: simplified geometry by zoom level (LOD).

### Harbor Recovery map and screens

The opening map uses authored polygons for fictional Lydora, keyed to the province IDs in the campaign. Political mode shows boundaries, Population shades the modeled headcounts, and Terrain shows the atlas classifications. Tapping a polygon opens its province details. The province picker gives keyboard and touch users another way to locate the same information.

The Nation, Budget, Policies, and Inbox tabs keep common tasks accessible during every monthly turn. Budget shows settled revenue, spending by source, balance, and debt. Policies contains the actions supported by the current campaign. The event modal previews a briefing and queues the selected response for the next resolution after confirmation.

## 4. Nation Dashboard

### 4.1 Layout (phone portrait)
```
┌────────────────────────────────────┐
│ [Flag] Country Name      [Turn 24] │
│ Government: Coalition    [⚙]       │
├────────────────────────────────────┤
│ APPROVAL 52% ▲   PC 14   STABILITY │
│ [sparkline]      [sparkline]       │
├────────────────────────────────────┤
│ GDP +0.3%  Inflation 4.2%  Unemp 7%│
│ [spark]    [spark]         [spark] │
├────────────────────────────────────┤
│ ⚠ 3 alerts                         │
│ • Energy prices rising             │
│ • Coalition partner unhappy        │
│ • Election in 8 months             │
├────────────────────────────────────┤
│ [Economy] [Politics] [Society]     │
│ [Military] [Environment] [Regions] │
└────────────────────────────────────┘
```

### 4.2 Cards
Each card:
- Big number + delta + sparkline.
- Color-coded trend.
- Tap → detail screen.
- Long-press → "Why?" panel.
- Swipe → compare to peers.

### 4.3 The "Why?" panel
```
┌────────────────────────────────────┐
│ Why did GDP growth change?         │
│ +0.3% (prev +0.1%)                 │
├────────────────────────────────────┤
│ ▲ Exports +0.4%                    │
│   Electronics to Germany           │
│ ▲ Consumption +0.2%                │
│   Wage growth, confidence          │
│ ▼ Energy imports -0.2%             │
│   Oil price +12%                   │
│ ▼ Transport strike -0.1%           │
├────────────────────────────────────┤
│ [12-month history] [Causal graph]  │
│ [Explain model]                    │
└────────────────────────────────────┘
```

### Harbor Recovery metric explanations

The Why? tab shows monthly output, employment, unemployment, the consumer price index, monthly inflation, government approval, revenue, spending, budget balance, and public debt. Pick a metric and month to see its value, change, contributors, and all recorded months on the chart. Nation opens the panel at output and Budget opens it at the budget balance.

Output, jobs, and prices use changes recorded for individual sectors. Approval uses weighted voter-group effects, including approval limits. Budget items use settled income tax, duties, and spending. Contributions explain the selected month’s change when a previous reading exists. For inflation they explain the month’s rate, and for the first settled budget they explain the value itself. Opening positions appear where a baseline exists.

The twelve resolved months and opening position are derived from the campaign’s results. Existing saves recover history using the recorded decisions and original simulation rules.

## 5. Economy Screen

### 5.1 Sections
- **Overview:** GDP, growth, inflation, unemployment, debt.
- **Sectors:** output, employment, productivity, exports.
- **Labor:** participation, wages, skills, migration.
- **Prices:** CPI, core, food, energy, housing.
- **Fiscal:** revenue, spending, deficit, debt.
- **Monetary:** rate, money, credit, FX.
- **Finance:** banks, credit, NPLs, markets.
- **Inequality:** Gini, poverty, classes.
- **Trade:** exports, imports, partners, tariffs.

### 5.2 Budget planner
```
┌────────────────────────────────────┐
│ BUDGET 2026                        │
│ Revenue  $1.24T  ▲ 2.1%            │
│ Spending $1.38T  ▲ 4.0%            │
│ Deficit  -$140B  (4.2% GDP)        │
│ Debt     $2.1T   (63% GDP)         │
├────────────────────────────────────┤
│ Health      [====----] $320B       │
│ Education   [===-----] $210B       │
│ Defense     [=====---] $280B       │
│ Infra       [==------] $120B       │
│ Welfare     [====----] $260B       │
│ R&D         [=-------] $60B        │
├────────────────────────────────────┤
│ [Tax rates] [Borrow] [Forecast]    │
│ [Confirm budget]                   │
└────────────────────────────────────┘
```
- Sliders show live impact on deficit, approval, growth.
- "Forecast" shows 1-year and 5-year projections with uncertainty.
- Warnings for unsustainable paths.

### 5.3 Policy cards
```
┌────────────────────────────────────┐
│ [Icon] National Childcare Program  │
│ Cost: $12B/year   Time: 6 months   │
│                                    │
│ ▲ Female participation +2.1%       │
│ ▲ Fertility +0.08                  │
│ ▲ Approval: families +6            │
│ ▼ Budget deficit -0.4% GDP         │
│                                    │
│ Support: 62%  Opposition: 21%      │
│ [Enact] [Details] [Compare]        │
└────────────────────────────────────┘
```

## 6. Politics Screen

### 6.1 Overview
- Approval by group (bar chart).
- Government stability.
- Upcoming elections.
- Political capital.
- Coalition partners.

### 6.2 Parliament
- Seat semicircle by party.
- Coalition builder: tap parties to add/remove; shows majority.
- Vote forecast for bills.
- Opposition activity.

### 6.3 Election night
- Results map by region.
- Seat count animation.
- Coalition calculator.
- Leader speeches.
- Market reaction.

### 6.4 Group dossier
- Population, income, education, grievance.
- Approval and trend.
- Demands and red lines.
- Historical relationship.

## 7. World Screen

### 7.1 Country list
- Sortable by relation, GDP, military, ideology.
- Search and filter.
- Flags and key stats.

### 7.2 Country dossier
- Leader, government, ideology.
- Relations dimensions (radar).
- Treaties, alliances, disputes.
- Trade, aid, sanctions.
- Military estimate (uncertainty).
- Intelligence assessment.

### 7.3 Diplomacy
- Messages from leaders.
- Actions: visit, summit, treaty, aid, sanction, spy.
- Treaty negotiation screen.
- Organization voting.

### 7.4 Conflict
- Active wars, front lines.
- Casualties, war score.
- Peace proposals.
- Intervention options.

## 8. Military Screen

### 8.1 Overview
- Personnel, equipment, readiness.
- Budget, procurement, R&D.
- Deployments, bases.
- Threat assessment.
- Nuclear status.

### 8.2 War room
- Theater map.
- Force comparison.
- Logistics: supply routes, stockpiles.
- Orders: advance, hold, retreat, reinforce.
- Casualties, morale, war weariness.
- Peace negotiation.

### 8.3 Procurement
- Equipment catalog with cost, time, tech.
- Domestic vs import.
- Industrial base.
- Corruption risk.

## 9. Society Screen

- Population pyramid.
- HDI, Gini, poverty.
- Education, health, media, crime.
- Culture radar (values).
- Migration, diaspora.
- Regions.

## 10. Environment Screen

- Emissions, temperature.
- Energy mix and prices.
- Resources and depletion.
- Water, food.
- Disaster risk.
- Climate policy.

## 11. Decisions / Inbox

### 11.1 Inbox
- Categorized: urgent, important, info.
- Each item: source, summary, actions.
- Swipe to archive; tap to open.
- Filters by domain.

### 11.2 Event modal
- Illustration/header.
- Narrative text.
- 2–4 choices with costs/benefits.
- Advisor comments (optional).
- Confirm.

### 11.3 Advisor
- A persistent character (or council) with recommendations.
- "You should..." with rationale.
- Can be ignored; may be wrong.
- Personality and bias.

## 12. Visual Design System

### 12.1 Color
- **Background:** deep navy/charcoal (#0F1720) or light parchment (#F6F1E7) theme.
- **Primary:** teal (#1FA8A0) for positive/action.
- **Warning:** amber (#E0A100).
- **Danger:** coral (#D9534F).
- **Info:** blue (#3B82F6).
- **Neutral:** slate grays.
- **Semantic:** green = good, red = bad, but never rely on color alone; use icons and labels.

### 12.2 Typography
- **Headings:** a serif for newspaper/identity (e.g., Source Serif, Noto Serif).
- **UI:** a humanist sans (e.g., Inter, Noto Sans).
- **Numbers:** tabular figures.
- **Minimum sizes:** 14 sp body, 12 sp captions, 20 sp headings.
- **Scaling:** up to 200%; layouts reflow.

### 12.3 Iconography
- Simple line icons, 24 px grid.
- Consistent metaphors: globe, flag, handshake, gavel, factory, shield.
- Custom icons for resources, sectors, ideologies.

### 12.4 Illustration
- Editorial illustrations for events (not photos).
- Maps and charts as data art.
- Portraits: stylized, diverse, not photoreal.
- Avoid graphic violence.

### 12.5 Motion
- Turn resolution: map pulses, charts animate, newspaper slides in.
- 200–400 ms transitions.
- Reduced-motion option.
- No gratuitous animation.

## 13. Accessibility

- **Colorblind modes:** deuteranopia, protanopia, tritanopia palettes.
- **Text scaling:** 100–200%.
- **Screen reader:** labels for all controls; reading order; charts have text summaries.
- **Contrast:** WCAG AA.
- **Touch targets:** ≥ 48 dp.
- **Reduced motion.**
- **Dyslexia-friendly font option.**
- **Simple language mode** (shorter sentences, fewer jargon terms).
- **Subtitles/captions** for any voiced content.
- **Pause anytime.**
- **Difficulty customization.**

## 14. Onboarding Flow

```
1. Welcome → choose country or scenario
2. Map tour → find your country, neighbors
3. Dashboard tour → approval, GDP, alerts
4. First decision → a simple event with two choices
5. Budget → adjust one slider, see impact
6. First turn → end month, read newspaper
7. First policy → enact, see effects
8. First election → campaign, result
9. First diplomatic contact → message, response
10. Free play with advisor hints
```

- Skippable.
- Contextual tips for the first 12 turns.
- Glossary links inline.
- "Explain this" button on every panel.

## 15. Screen Inventory (v1.0)

| Screen | Priority | Notes |
|---|---|---|
| Splash / load | P0 | Fast, offline |
| Main menu | P0 | New, continue, scenarios, mods, settings |
| Country select | P0 | Map + list, search, difficulty |
| Map | P0 | 12 modes, zoom, labels |
| Nation dashboard | P0 | Cards, alerts |
| Economy | P0 | Tabs, charts |
| Budget | P0 | Sliders, forecast |
| Policies | P0 | List, filters, cards |
| Politics | P0 | Approval, parliament, elections |
| Groups | P1 | Dossiers |
| World | P0 | Country list, dossier |
| Diplomacy | P0 | Messages, actions, treaties |
| Organizations | P1 | Voting, membership |
| Trade | P0 | Flows, tariffs, partners |
| Military | P0 | Overview, procurement |
| War room | P0 | Map, orders, logistics |
| Peace conference | P1 | Terms, ratification |
| Society | P1 | Pyramid, HDI, culture |
| Environment | P1 | Energy, climate, resources |
| Regions | P1 | Autonomy, unrest |
| Intelligence | P1 | Operations, estimates |
| Inbox | P0 | Events, messages |
| Event modal | P0 | Choices |
| Newspaper | P0 | Turn report |
| Election night | P0 | Results, coalition |
| Cabinet | P1 | Ministers, tasks |
| Scenarios | P1 | List, objectives |
| Mod manager | P2 | Enable/disable, validation |
| Settings | P0 | Audio, text, accessibility, language |
| Glossary | P1 | Search, terms |
| Legacy report | P1 | End of campaign |
| Save/load | P0 | Slots, autosave, export |
| Tutorial | P0 | Guided |
| Credits | P2 | Attributions |

## 16. UX Metrics

| Metric | Target |
|---|---|
| Time to first meaningful decision | < 5 min |
| Tutorial completion | > 80% |
| Screen load time | < 300 ms |
| Tap target errors | < 1% |
| "Why?" panel usage | > 40% of sessions |
| Session length | 15–30 min |
| Day-1 retention | > 35% |
| Day-7 retention | > 15% |
| Crash-free sessions | > 99.5% |
| Accessibility audit | WCAG AA |

## 17. Wireframe: Turn Resolution

```
┌────────────────────────────────────┐
│  RESOLVING: March 2027             │
│  ████████████░░░░  62%             │
│                                    │
│  ✓ Budget passed                   │
│  ✓ Markets cleared                 │
│  ✓ Election campaign underway      │
│  ⟳ Border incident...              │
│                                    │
│  [Skip animation]                  │
└────────────────────────────────────┘
```

Then the newspaper slides in:
```
┌────────────────────────────────────┐
│ THE HERALD          March 2027     │
│ ─────────────────────────────────  │
│ BORDER CRISIS DEEPENS               │
│ Troops mobilized after patrol clash │
│ [Why?] [Full story]                │
│ ─────────────────────────────────  │
│ ECONOMY: Inflation 4.2% ▲          │
│ WORLD: Ally calls for restraint    │
│ [Continue]                         │
└────────────────────────────────────┘
```

## 18. Design Anti-Patterns to Avoid

- Tiny text and dense tables on phone.
- Hidden mechanics that only appear in tooltips.
- Modal overload (one event after another).
- Punishing the player for not reading a wiki.
- Fake urgency (timers) in a turn-based game.
- Pay-to-win shortcuts.
- Gratuitous graphs without insight.
- Inconsistent terminology.
- Unskippable animations.
- Dark patterns.

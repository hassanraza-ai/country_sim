# 18 — Systems Map & Interaction Matrix

> The hardest part of a country simulator is not any single system — it is the wiring between them. This document maps the dependencies, feedback loops, and "if you change X, expect Y" relationships.

## 1. High-Level Dependency Graph

```
                    ┌──────────────┐
                    │  GEOGRAPHY   │
                    │ terrain,     │
                    │ resources,   │
                    │ climate      │
                    └──────┬───────┘
                           │
        ┌──────────────────┼──────────────────┐
        ▼                  ▼                  ▼
┌──────────────┐   ┌──────────────┐   ┌──────────────┐
│   ECONOMY    │◄─►│    TRADE     │◄─►│  DIPLOMACY   │
│ production   │   │ flows, FX,   │   │ relations,   │
│ labor, prices│   │ tariffs      │   │ treaties     │
└──────┬───────┘   └──────┬───────┘   └──────┬───────┘
       │                  │                  │
       ▼                  ▼                  ▼
┌──────────────┐   ┌──────────────┐   ┌──────────────┐
│   FISCAL     │   │   FINANCE    │   │     WAR      │
│ budget, debt │   │ credit, FX   │   │ logistics,   │
│ taxes        │   │ crises       │   │ combat       │
└──────┬───────┘   └──────┬───────┘   └──────┬───────┘
       │                  │                  │
       └──────────────────┼──────────────────┘
                          ▼
                 ┌────────────────┐
                 │    POLITICS    │
                 │ approval,      │
                 │ elections,     │
                 │ coalitions     │
                 └────────┬───────┘
                          │
                          ▼
                 ┌────────────────┐
                 │    SOCIETY     │
                 │ demography,    │
                 │ culture,       │
                 │ education,     │
                 │ health         │
                 └────────┬───────┘
                          │
                          ▼
                 ┌────────────────┐
                 │  ENVIRONMENT   │
                 │ energy,        │
                 │ climate,       │
                 │ resources      │
                 └────────────────┘
```

## 2. Interaction Matrix

Rows = source system; columns = affected system. `●●●` = strong, `●●` = moderate, `●` = weak.

| From \ To | Economy | Trade | Finance | Fiscal | Politics | Society | War | Diplomacy | Environment |
|---|---|---|---|---|---|---|---|---|---|
| **Economy** | — | ●●● | ●●● | ●●● | ●●● | ●●● | ●●● | ●● | ●●● |
| **Trade** | ●●● | — | ●●● | ●● | ●● | ●● | ●●● | ●●● | ●● |
| **Finance** | ●●● | ●●● | — | ●●● | ●● | ●● | ●● | ●● | ● |
| **Fiscal** | ●●● | ●● | ●● | — | ●●● | ●●● | ●●● | ●● | ●● |
| **Politics** | ●●● | ●● | ●● | ●●● | — | ●●● | ●●● | ●●● | ●● |
| **Society** | ●●● | ●● | ● | ●●● | ●●● | — | ●●● | ●● | ●● |
| **War** | ●●● | ●●● | ●● | ●●● | ●●● | ●●● | — | ●●● | ●●● |
| **Diplomacy** | ●● | ●●● | ●● | ● | ●● | ● | ●●● | — | ●● |
| **Environment** | ●●● | ●● | ● | ●● | ●● | ●●● | ●● | ●● | — |

## 3. Key Feedback Loops

### 3.1 Growth loop (positive)
```
Investment → Capital → Output → Income → Savings → Investment
```
- Amplified by education, institutions, trade.
- Constrained by diminishing returns, inflation, debt.

### 3.2 Inflation spiral (positive)
```
Prices ↑ → Wage demands ↑ → Costs ↑ → Prices ↑
```
- Central bank tightening breaks it, at the cost of unemployment.
- Expectations and credibility matter.

### 3.3 Debt spiral (positive)
```
Deficit ↑ → Debt ↑ → Risk premium ↑ → Interest ↑ → Deficit ↑
```
- Austerity or growth breaks it.
- Default/restructuring resets it with pain.

### 3.4 Political business cycle (positive)
```
Election → Stimulus → Growth → Approval → Reelection → More stimulus
```
- Inflation and debt accumulate.
- Independent central bank or fiscal rules constrain.

### 3.5 Protest spiral (positive)
```
Grievance → Protest → Repression → Radicalization → More protest
```
- Concessions or reform can break it.
- Security force defection can trigger revolution.

### 3.6 War spiral (positive)
```
Threat → Arms race → Insecurity → War → More threat
```
- Alliances and arms control can break it.
- Economic interdependence can dampen it (or create leverage).

### 3.7 Resource curse (positive)
```
Resource boom → Currency appreciation → Manufacturing decline → Dependence → Volatility
```
- Sovereign wealth fund, diversification, fiscal rules mitigate.

### 3.8 Demographic transition (negative/balancing)
```
Income ↑ → Fertility ↓ → Aging → Labor shortage → Migration/automation
```
- Slow, path-dependent.
- Pension and health costs rise.

### 3.9 Education loop (positive)
```
Education → Productivity → Income → More education
```
- Long lags.
- Brain drain can leak the benefits.

### 3.10 Trust loop (positive)
```
Trust → Cooperation → Growth → Trust
```
- Corruption and inequality erode it.
- Crises can reset it.

## 4. "If You Change X, Expect Y" Table

| Change | Short-term | Medium-term | Long-term | Who notices |
|---|---|---|---|---|
| Raise income tax | Revenue ↑, approval ↓ | Investment ↓, evasion ↑ | Growth ↓, inequality ↓ | Rich, business, workers |
| Raise VAT | Revenue ↑, inflation ↑ | Consumption ↓ | Informal economy ↑ | Poor, consumers |
| Raise tariffs | Protected output ↑, revenue ↑ | Prices ↑, retaliation | Productivity ↓, trade ↓ | Producers, consumers |
| Raise minimum wage | Wages ↑, approval ↑ | Prices ↑, youth unemployment ↑ | Informality ↑ | Workers, business, youth |
| Cut defense | Budget ↑, approval mixed | Readiness ↓, deterrence ↓ | War risk ↑ | Military, hawks |
| Raise defense | Readiness ↑, jobs ↑ | Budget ↓, debt ↑ | War risk ↓ or arms race | Military, doves |
| Print money | Growth ↑, inflation ↑ | Currency ↓, credibility ↓ | Hyperinflation risk | Everyone |
| Raise rates | Inflation ↓, currency ↑ | Investment ↓, unemployment ↑ | Growth ↓ | Savers, borrowers |
| Cut rates | Growth ↑, currency ↓ | Inflation ↑, bubbles | Crisis risk | Borrowers, savers |
| Subsidize industry | Output ↑, jobs ↑ | Fiscal cost, inefficiency | Productivity mixed | Workers, competitors |
| Privatize | Revenue ↑, efficiency ↑ | Prices ↑, layoffs | Inequality ↑ | Consumers, workers |
| Nationalize | Control ↑, popularity ↑ | Investment ↓ | Efficiency ↓ | Investors, nationalists |
| Open trade | Prices ↓, variety ↑ | Competition ↑, jobs ↓ | Productivity ↑ | Consumers, producers |
| Sanction rival | Rival hurts, approval ↑ | Retaliation, trade ↓ | Alliance shifts | Exporters, hawks |
| Build infrastructure | Jobs ↑, debt ↑ | Productivity ↑ | Growth ↑ | Everyone |
| Invest in education | Spending ↑ | Skills ↑ | Growth ↑, inequality ↓ | Youth, employers |
| Raise pensions | Approval ↑, poverty ↓ | Fiscal cost ↑ | Debt ↑ | Elderly, youth |
| Relax immigration | Labor ↑, growth ↑ | Social tension | Culture shifts | Business, nativists |
| Censor media | Control ↑, approval ↑ (short) | Trust ↓, protests | Legitimacy ↓ | Media, citizens |
| Build nuclear | Deterrence ↑, prestige ↑ | Sanctions, arms race | Taboo, risk | Everyone |
| Start war | Rally ↑, casualties | Economy ↓, debt ↑ | Trauma, instability | Everyone |

## 5. System Ownership (Who Owns What)

| System | Primary owner | Consumers |
|---|---|---|
| Calendar/turn | Simulation lead | All |
| Economy | Economy designer | Politics, war, society |
| Trade | Economy designer | Diplomacy, war |
| Fiscal | Economy designer | Politics, society |
| Finance | Economy designer | All |
| Politics | Politics designer | Society, diplomacy, war |
| Society | Society designer | Economy, politics, war |
| Culture | Society designer | Diplomacy, politics |
| Diplomacy | Diplomacy designer | War, trade, politics |
| War | War designer | Economy, politics, diplomacy |
| Environment | Environment designer | Economy, society, war |
| Events | Narrative lead | All |
| UI | UI lead | All |
| AI | AI engineer | Diplomacy, war, trade |

## 6. Data Flow Rules

1. **One source of truth.** Each state variable is owned by one system; others read, not write.
2. **Explicit interfaces.** Systems communicate through typed state, not globals.
3. **No circular writes.** If A reads B and B reads A, one must lag (use previous turn's value).
4. **Deterministic order.** Fixed pipeline (see Architecture).
5. **Contributors recorded.** Every metric change writes its cause.
6. **Clamp at boundaries.** No negative prices, populations, stocks.
7. **Lag where needed.** Policy effects, investment, education, and culture have delays.

## 7. Feedback Loop Design Rules

- **Every positive loop needs a brake.** Growth → inflation; war → weariness; repression → radicalization.
- **Every negative loop needs a cost.** Austerity → recession; central bank tightening → unemployment.
- **Delays create oscillation.** Tune adjustment speeds to avoid wild swings.
- **Player actions should enter at multiple points.** A tax change affects budget, demand, approval, investment.
- **The world should push back.** AI countries, markets, and voters react.

## 8. Traceability Matrix (Pillars → Features)

| Pillar | Features that deliver it |
|---|---|
| Legible depth | "Why?" panel, causal graph, newspaper, tooltips, forecasts |
| Living world | 200 AI countries, trade clearing, elections, wars, crises |
| Consequences over time | Policy lags, debt dynamics, demography, culture, war trauma |
| Human stakes | Characters, ministers, scandals, election night, peace conference |
| Respect the player | Offline, no ads, save anytime, accessibility, mods, premium |

## 9. Integration Checklist

Before integrating a new system:
- [ ] State schema defined and versioned.
- [ ] Read/write ownership clear.
- [ ] Pipeline position chosen.
- [ ] Determinism preserved.
- [ ] Contributors recorded for "Why?".
- [ ] Invariants defined.
- [ ] UI surface designed.
- [ ] Events can reference it.
- [ ] AI can use it.
- [ ] Balance parameters externalized.
- [ ] Tests written.
- [ ] Documentation updated.

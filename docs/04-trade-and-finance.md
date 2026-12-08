# 04 — Trade & International Finance

> **Design goal:** Trade should feel like plumbing — mostly invisible when it works, catastrophic when it doesn't, and always political.

## 1. Why Trade Matters in SOVEREIGN

Trade is the bridge between the domestic economy and the world. It determines:
- What a country can consume versus produce
- Its exposure to global shocks
- Its vulnerability to sanctions and blockades
- Its currency and balance-of-payments stability
- Its diplomatic leverage and strategic autonomy

A country that trades well grows faster, but is exposed. A country that autarkizes is safe from embargoes but poor. That tension is the gameplay.

## 2. Model Architecture

```
Production (domestic)
      │
      ▼
Domestic supply ──► Domestic demand
      │                  ▲
      ▼                  │
Export supply      Import demand
      │                  ▲
      └──► Bilateral trade clearing ◄──┘
                  │
                  ▼
         Trade flows, prices, tariffs
                  │
                  ▼
         Current account, FX, reserves
```

### 2.1 Two-layer approach
1. **Gravity baseline** — a fast, stable estimate of trade structure based on size, distance, borders, and agreements. Used for Tier C countries and as a prior.
2. **Armington clearing** — price-based allocation for Tier A/B countries and strategic goods. Used for the player's country and all major trade relationships.

## 3. The Gravity Model (Baseline)

### 3.1 Equation
```
X_ij = G * (Y_i^α * Y_j^β) / D_ij^θ * exp(γ * FTA_ij - δ * tariff_ij + ζ * border_ij + η * language_ij + ...)
```

- `X_ij` = exports from i to j
- `Y` = GDP (or sectoral output)
- `D` = distance (great-circle, adjusted for logistics)
- `FTA` = free trade agreement dummy
- `tariff` = average tariff rate
- `border`, `language`, `colonial ties`, `currency union` = dummies
- `α, β ≈ 1`, `θ ≈ 1.0–1.5`

### 3.2 Sectoral gravity
Run separately for each tradeable sector:
```
X_ij,s = G_s * (Y_i,s^α * Y_j^β) / D_ij^θ * exp(γ_s * FTA - δ_s * tariff_ij,s) * competitiveness_i,s
```
- `competitiveness_i,s` = relative unit cost, quality, reliability.
- Sector-specific distance elasticities: bulk goods (low), high-value goods (lower), services (higher, but digital reduces).

### 3.3 Why keep gravity?
- Fast for 200 × 200 × 20.
- Captures structural patterns (neighbors trade more).
- Stable baseline prevents wild oscillations.
- Can be calibrated to real 2025 trade data.

### 3.4 Harbor Recovery implementation

Lydora trades with Northshore and Eastmark. Each route starts with monthly export orders and import supply from the scenario data. Market size increases both offers, and the distance factor is `1 / (1 + distance_km / 1000)`. Imported supply falls as tariffs rise.

Foreign orders feed into sector production, which is limited by capacity and labor. Domestic demand has first claim on output, and trading partners share any exportable surplus in proportion to their orders. Imports fill domestic shortages within each supplier's available offer. The consumer price index incorporates freight and duties on imported goods. Export values use the previous month's domestic price index, and the budget records import duties as revenue.

The [Harbor Recovery scenario](../data/scenarios/harbor-recovery.json) sets the monthly tariff options at 1%, 5%, and 15%. Exchange rates and multilateral clearing remain later milestones.

## 4. Armington Trade Clearing (Detail)

### 4.1 Setup
For each importer `j` and good `s`:
- Total demand `D_j,s` (intermediate + final + government + investment).
- Domestic price `p_j,s`.
- Import price from `i`: `p_ij,s = p_i,s * (1 + tariff_ij,s) * transport_ij * (1 + nonTariff_ij,s) * fx_ij`.
- Quality/reliability factor `q_i,s` (reputation, contract enforcement, lead time).

### 4.2 Import shares
```
share_ij,s = (q_i,s / p_ij,s)^σ / Σ_k (q_k,s / p_kj,s)^σ
```
- `σ` = Armington elasticity (3–8 for most goods, higher for homogeneous commodities).
- Domestic goods are one of the sources (`i = j`, no tariff/transport).

### 4.3 Exports
```
X_ij,s = share_ij,s * D_j,s
```
- Sum over `j` gives total exports of `i`.
- Iterate 2–4 times to update incomes and demand (fixed point).
- Dampen updates (0.5) to avoid oscillation.

### 4.4 Market clearing
- If export supply < export demand, price rises or rationing occurs.
- If export supply > demand, inventories build or price falls.
- Strategic goods can be rationed by policy (export controls).

### 4.5 Transport costs
```
transport_ij = base * distance^0.3 * (1 / infrastructureQuality) * freightRateIndex * chokepointRisk
```
- `base` calibrated so average trade cost ~10–20% of value.
- `freightRateIndex` moves with fuel, shipping capacity, crises.
- `chokepointRisk` rises with conflict (Suez, Hormuz, Malacca, Panama).

## 5. Trade Policy

### 5.1 Tariffs
- Ad valorem by sector and partner.
- Revenue = tariff × import value.
- Effects: raises consumer prices, protects domestic producers, retaliation risk, smuggling.
- Optimal tariff exists for large countries but invites retaliation.

### 5.2 Non-tariff barriers
- Quotas, licenses, standards, sanitary rules, local content requirements, procurement rules.
- Modeled as a cost markup and a quantity cap.
- Can be disguised protectionism; disputes in WTO-like system.

### 5.3 Export controls
- Strategic goods: weapons, dual-use tech, energy, food, pharmaceuticals.
- Can be used as coercion; hurts exporter revenue; encourages substitution.

### 5.4 Subsidies
- Production subsidies lower export prices; can trigger anti-dumping cases.
- Export subsidies are restricted under trade rules (but often evaded).

### 5.5 Trade agreements
| Type | Effects | Political cost |
|---|---|---|
| Bilateral FTA | Tariff cuts, rules of origin, services | Domestic producers may object |
| Customs union | Common external tariff, free internal trade | Loss of sovereignty |
| Common market | + labor/capital mobility | High political integration |
| Currency union | Stable exchange rates, shared monetary policy | Loss of independent monetary policy |
| Sectoral deal | Specific goods (e.g., agriculture) | Narrow but intense lobbying |

### 5.6 Rules of origin
- Prevent transshipment; add compliance cost.
- Model as a small trade cost for FTA benefits when supply chains cross borders.

### 5.7 Dispute resolution
- WTO-like panel: rulings, retaliation authorized.
- Reputation cost for ignoring rulings.
- Smaller countries rely on rules; great powers bend them.

## 6. Comparative Advantage & Competitiveness

### 6.1 Sources
- Factor endowments (labor, capital, resources, land)
- Technology and productivity
- Infrastructure and logistics
- Institutions and contract enforcement
- Currency valuation
- Scale and clusters
- Brand and quality

### 6.2 Revealed comparative advantage (RCA)
```
RCA_i,s = (X_i,s / X_i) / (X_world,s / X_world)
```
- Used for UI ("your country is competitive in textiles") and AI decisions.
- Dynamic: can be built via industrial policy, but with time and cost.

### 6.3 Product space / complexity
- Economies diversify into nearby products (relatedness).
- Complexity index predicts growth.
- Industrial policy can target adjacent industries with higher success probability.
- Modeled as a tech tree of sectors, not individual products (for performance).

## 7. Global Supply Chains

### 7.1 Critical goods
Track strategic dependence for:
- Food (calories, fertilizer)
- Energy (oil, gas, coal, uranium)
- Pharmaceuticals and medical supplies
- Semiconductors and advanced components
- Weapons and spare parts
- Critical minerals (lithium, cobalt, rare earths)
- Water (virtual water in food)

### 7.2 Chokepoints
| Chokepoint | Share of trade | Risk |
|---|---|---|
| Strait of Hormuz | ~20% of oil | Conflict, blockade |
| Strait of Malacca | ~30% of container trade | Piracy, conflict |
| Suez Canal | ~12% of trade | Blockage, conflict |
| Panama Canal | ~5% of trade | Drought, capacity |
| Bosphorus | Grain, oil | Conflict |
| Taiwan Strait | Semiconductors, shipping | Conflict |
| Bab el-Mandeb | Shipping | Piracy, conflict |

Effects:
- Closure raises freight rates, delays, prices.
- Countries dependent on the route suffer more.
- Military control of chokepoints is strategic.

### 7.3 Friend-shoring / diversification
- Policy: diversify imports, build domestic capacity, stockpile.
- Costs: higher prices, lower efficiency.
- Benefits: resilience, strategic autonomy.

### 7.4 Supply chain shocks
- A shock to one country's production propagates through the IO matrix and trade network.
- Example: semiconductor shortage → auto production down → steel demand down → mining down.
- Model with a few iterations of input shortage propagation.

## 8. Sanctions & Economic Statecraft

### 8.1 Types
| Type | Effect | Evasion difficulty |
|---|---|---|
| Tariff | Price increase | Low (rerouting) |
| Export control | Blocks specific goods | Medium |
| Import ban | Blocks specific goods | Medium |
| Asset freeze | Financial | High |
| SWIFT/financial cutoff | Banking | High |
| Secondary sanctions | Threatens third parties | Very high |
| Full embargo | All trade | Very high |
| Travel ban | People | Low |

### 8.2 Effectiveness
```
effectiveness = f(tradeShare, financialLeverage, allianceCoordination, targetResilience, evasionNetworks)
```
- Sanctions hurt but rarely coerce alone.
- Target can adapt: import substitution, smuggling, new partners.
- Sanctions create domestic political backlash in the target (rally effect) or pressure (elite splits).

### 8.3 Costs to sender
- Lost exports, higher prices, diplomatic costs, alliance friction.
- Secondary sanctions strain relations with third countries.

### 8.4 Countersanctions
- Target retaliates with its own export controls (e.g., energy, food, minerals).
- Asymmetric interdependence: who hurts more?

## 9. Balance of Payments & Currency

### 9.1 Current account
```
CA = TradeBalance + ServicesBalance + PrimaryIncome + SecondaryIncome
```
- Trade balance: goods exports - imports.
- Services: tourism, transport, finance, ICT.
- Primary income: investment income, remittances (secondary), compensation.
- Secondary income: remittances, aid.

### 9.2 Capital account
```
KA = FDI + Portfolio + OtherInvestment + ReserveChanges
```
- `CA + KA = 0` (approximately).

### 9.3 Exchange rate regimes
| Regime | Behavior | Crisis risk |
|---|---|---|
| Free float | Market clears | Volatility, overshooting |
| Managed float | Interventions smooth | Reserves depletion |
| Peg | Fixed | Speculative attacks |
| Crawling peg | Gradual adjustment | Backward-looking |
| Currency board | Hard fix | No monetary autonomy |
| Dollarization | Foreign currency | No seigniorage |

### 9.4 Real exchange rate
```
REER = nominalRate * (foreignPrices / domesticPrices)
```
- Appreciation hurts exports, helps imports.
- Depreciation helps exports (J-curve), hurts import-dependent sectors and foreign-currency debt.

### 9.5 Currency crisis model
Vulnerability:
```
vuln = w1*(reserves/imports < 3) + w2*(CA deficit > 4% GDP)
     + w3*(shortTermDebt/reserves > 1) + w4*(overvaluation)
     + w5*(political instability)
```
Trigger: speculative attack, terms-of-trade shock, contagion.
Outcome: devaluation, default, capital controls, IMF program.

### 9.6 Dollarization / currency substitution
- High inflation → households hold foreign currency.
- Reduces seigniorage and monetary control.
- Hard to reverse.

## 10. Capital Flows & FDI

### 10.1 FDI
```
FDI = f(marketSize, growth, openness, institutions, infrastructure, stability, incentives)
```
- Greenfield vs mergers.
- Technology spillovers to domestic firms.
- Can be politically sensitive (foreign ownership).

### 10.2 Portfolio flows
```
Portfolio = f(interestRateDifferential, riskAppetite, growth, FX expectations)
```
- Volatile; sudden stops.
- Contagion across emerging markets.

### 10.3 Capital controls
- Reduce volatility and preserve policy space.
- Deter long-term investment; signal distrust.
- Temporary controls during crises can be effective.

### 10.4 Sovereign wealth funds
- Save resource revenues; stabilize budget; invest abroad.
- Governance matters; corruption risk.

## 11. Trade Blocs & International Economic Institutions

### 11.1 Blocs
- Regional trade agreements (EU-like, USMCA-like, ASEAN-like, AfCFTA-like).
- Common markets with labor mobility.
- Monetary unions.
- Resource cartels (OPEC-like).
- Development banks.

### 11.2 Institutions
- **WTO-like:** rules, dispute settlement, accession.
- **IMF-like:** balance-of-payments support, conditionality, surveillance.
- **World Bank-like:** development loans, technical assistance.
- **BIS-like:** banking standards.
- **Regional development banks.**

### 11.3 Membership effects
- Market access, credibility, financing, technical help.
- Sovereignty costs, policy constraints, fees.
- Voting power and leadership.

## 12. Trade & Geopolitics

### 12.1 Economic interdependence
- Trade raises the cost of war (liberal peace hypothesis) but also creates leverage and vulnerabilities.
- Dependence asymmetry = power.
- Weaponized interdependence: chokepoints, payment systems, data.

### 12.2 Economic coercion ladder
1. Diplomatic protest
2. Investigation / anti-dumping case
3. Tariff increase
4. Export control
5. Sanctions
6. Financial cutoff
7. Blockade
8. War

### 12.3 Allies and trade
- Allies trade more, share technology, coordinate sanctions.
- Alliances can distort trade (friend-shoring).
- Trade with rivals creates security dilemmas.

## 13. Implementation Details

### 13.1 Trade matrix
- Sparse: each country has ~20–40 significant partners per sector.
- Store as `TradeFlow[from, to, sector]` with value, quantity, price, tariff, transport cost.
- Recompute annually for Tier C; monthly for Tier A/B.

### 13.2 Clearing algorithm (pseudocode)
```
for iter in 1..3:
  for j in importers:
    for s in sectors:
      D = demand(j, s)
      denom = sum over sources k of (q_k / p_kj)^σ
      for i in sources(j, s):
        share = (q_i / p_ij)^σ / denom
        flow[i,j,s] = share * D
  update incomes and demand
  dampen prices
```

### 13.3 Performance
- 60 countries × 60 × 20 × 3 iterations = 216k operations — trivial.
- 200 countries × 20 × 3 with sparse partners — fine.
- Cache distance matrix and tariff matrix.
- Update transport costs monthly, not per iteration.

### 13.4 Data
- UN Comtrade for baseline bilateral flows (HS chapters aggregated to sectors).
- BACI (CEPII) for reconciled flows.
- WTO for tariffs.
- World Bank for GDP, trade openness.
- IMF for balance of payments.
- Natural Earth for distance/borders.

## 14. UI Surfaces

### 14.1 Trade dashboard
- Exports/imports by partner and sector (Sankey or stacked bars).
- Trade balance, current account, terms of trade.
- Top export destinations and import sources.
- Dependency heatmap: critical goods and suppliers.
- Tariff schedule editor.
- FTA negotiation screen.
- Sanctions screen.

### 14.2 Map modes
- Trade routes (thickness = value).
- Resource flows.
- Chokepoints and risk.
- Sanctions and embargoes.
- Currency unions.

### 14.3 Alerts
- "Your pharmaceutical imports are 80% from one country."
- "A blockade of the Strait of Hormuz would raise your energy costs by 40%."
- "Retaliation expected if you raise steel tariffs."

## 15. Example: Tariff Decision

**Player action:** 25% tariff on imported steel.

```
Immediate:
  steel imports -30%
  domestic steel price +18%
  tariff revenue +0.3% GDP
  steel producers' profits +12%, approval +3 in steel regions

6 months:
  construction costs +4%
  auto exports -2% (higher input costs)
  retaliation: trading partners tariff your exports
  export sectors' approval -4

2 years:
  domestic steel capacity +8% (investment)
  productivity -1% (less competition)
  downstream industries shrink 2%
  net GDP -0.2%
  political gain in steel belt, loss in auto belt
```

The player can see this in the policy card's forecast, with uncertainty bands.

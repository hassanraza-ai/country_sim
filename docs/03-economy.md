# 03 — Economy

> **Design goal:** A production economy deep enough that a player can reason about it, simple enough to run 200 countries on a phone, and legible enough that every number has a cause.

## 1. Model Choice

SOVEREIGN uses a **hybrid macro model**:

| Layer | Approach | Why |
|---|---|---|
| Long run | Solow/endogenous growth with human capital and TFP | Structural change, convergence, productivity |
| Medium run | Sectoral input–output with CES production | Realistic supply chains, bottlenecks |
| Short run | Keynesian demand with sticky prices/wages | Recessions, stimulus, unemployment |
| Open economy | Armington trade + UIP + current account | Trade, FX, capital flows |
| Distribution | Deciles/classes + Gini | Inequality, poverty, political feedback |
| Finance | Aggregate banking sector + credit cycle | Crises, credit crunches |
| Fiscal | Detailed revenue/expenditure + debt dynamics | Budget politics |

We deliberately avoid a full DSGE or CGE solver. Those are opaque, fragile, and overkill for a game. Instead, we use **calibrated behavioral equations** with explicit elasticities, tuned to produce plausible dynamics.

## 2. Sectors

### 2.1 v1.0 sector list (20)

The launch catalog combines textiles and apparel (TEX) and wood and paper (WOD) with other manufacturing (MAN). Education (EDU) and health and social work (HLT) join public administration and defense (GOV) in the production accounts. Education and health also have independent social indicators and policy levers.

| ID | Sector | Key inputs | Tradeable | Notes | Harbor Recovery |
|---|---|---|---|---|---|
| AGR | Agriculture, forestry, fishing | land, water, labor, fuel | Yes | Weather-sensitive | AGR |
| MIN | Mining & quarrying | capital, energy, labor | Yes | Resource rents | EXT |
| OIL | Oil & gas extraction | capital, labor | Yes | Cartel dynamics | EXT |
| FOD | Food, beverages, tobacco | AGR, labor, energy | Yes | Subsistence demand | MAN |
| CHM | Chemicals & pharmaceuticals | energy, MIN, R&D | Yes | Strategic | MAN |
| MET | Basic metals | MIN, energy | Yes | Cyclical | MAN |
| MAC | Machinery & equipment | MET, electronics | Yes | Capital goods | MAN |
| ELE | Electronics & optical | R&D, MET, CHM | Yes | Tech ladder | MAN |
| AUT | Transport equipment | MET, ELE, MAC | Yes | Autos, ships, aircraft | MAN |
| MAN | Other manufacturing, textiles, wood & paper | mixed materials, labor, energy | Yes | Labor-intensive and consumer goods | MAN |
| UTL | Electricity, gas, water | fuel, capital | Partly | Natural monopoly | UTL |
| CON | Construction | MET, wood products (MAN), labor | No | Investment-driven | CON |
| TRD | Wholesale & retail | MAN, transport | No | Margins | TRD |
| TRA | Transport & storage | fuel, infrastructure | Partly | Logistics | TRD |
| HOR | Accommodation & food | labor, FOD | Partly | Tourism | OTH |
| ICT | Information & communication | capital, skills | Partly | Productivity spillovers | OTH |
| FIN | Finance & insurance | capital, skills | Partly | Credit, crises | PUB |
| GOV | Public administration, education & health | labor, budget | No | State capacity, human capital, health | PUB |
| ART | Arts, entertainment, recreation | labor, culture | Partly | Soft power | OTH |
| OTH | Other services | labor | No | — | OTH |

The versioned catalog maps every draft sector to one launch sector and every launch sector to one of Harbor Recovery’s eight aggregates. The mapping is for comparing and aggregating data. [Sector catalog](../data/economy/launch-sectors-v1.json)

### 2.2 Sector state
Per country, per sector:
```
output (real)
capacity
capitalStock
labor
avgWage
unitCost
price
inventory
exports
imports
investment
TFP
technologyLevel
markup
capacityUtilization
```
Per region (Tier A), the same arrays, with national aggregation.

## 3. Production

### 3.1 Production function
For sector `s`, region `r`, country `c`:

```
Y = A * [ α * K^ρ + (1-α) * (h*L)^ρ ]^(1/ρ)
```

- `Y` = real output
- `A` = total factor productivity (TFP)
- `K` = capital stock
- `L` = employment
- `h` = human capital index (skills, health)
- `α` = capital share (sector-specific, ~0.25–0.5)
- `ρ` = substitution parameter; `σ = 1/(1-ρ)` is the elasticity of substitution (0.5–1.5)

MVP simplification: Cobb–Douglas (`ρ → 0`) for most sectors:
```
Y = A * K^α * (h*L)^(1-α)
```

### 3.2 Intermediates
Each sector uses intermediates from others via a **Leontief input–output matrix** `A` (sector × sector):

```
M_s = Σ_j a_{s,j} * Y_j
```

- `a_{s,j}` = input of sector `s` needed per unit of output in sector `j`.
- Calibrated from OECD input–output tables (aggregated).
- Imports can substitute for domestic intermediates, depending on price and availability.
- Bottleneck rule: if a critical input is unavailable, output is capped:
  ```
  Y_max = min(Y_capacity, M_available / a_critical)
  ```

The Green Transition clears industrial inputs from stock carried over from the previous month. Manufacturing and construction compete for extraction materials, and construction also uses manufactured goods. Extraction and manufacturing reserve a share of current production for next month. Only the rest can meet domestic orders or go to exports. The Nation screen reports stock changes and binding inputs. [Industrial balance values](../data/balance/industrial-inputs-v1.json)

When local stock falls short, factories can import materials using up to 25% of foreign supply available on each route. The normal tariff and diplomatic restrictions apply. Stock imported for industry goes into production or inventory, and any unused share of foreign supply stays available to the consumer market. [Industrial import balance values](../data/balance/industrial-imports-v1.json)

Extraction in The Green Transition starts with 68 modeled units underground. Each unit produced uses one unit of reserves. The Nation screen shows what remains and whether depletion is limiting output. Material already extracted and placed in industrial stock remains available. [Extraction balance values](../data/balance/extraction-reserves-v1.json)

### 3.3 Capacity and utilization
```
capacity = capitalStock * capacityPerUnitCapital * infrastructureQuality
utilization = clamp(demand / capacity, 0, 1.1)
output = min(demand, capacity * utilizationLimit)
```
- `utilizationLimit` ~1.05 (overwork possible at a cost).
- Low utilization → layoffs, low investment.
- High utilization → inflation pressure, investment boom.

In The Green Transition, Machine tool maintenance, Quarry conveyor repair, and Water meter replacement add lasting capacity from the following month. Restored capacity loses 5% of its remaining bonus each month, and each sector can carry a bonus of up to 12%. The programs still provide their immediate operational effects. [Capacity balance values](../data/balance/capacity-investment-v1.json)

### 3.4 TFP growth
```
Δlog(A) = g_tech + g_learning + g_institutions + g_trade + shock
```
- `g_tech`: global frontier growth (exogenous, ~1.5%/year) × catch-up factor.
- `g_learning`: experience curve (cumulative output).
- `g_institutions`: education, rule of law, competition, infrastructure.
- `g_trade`: openness, imported capital goods, FDI spillovers.
- `shock`: weather, war, sanctions, disasters.

Catch-up:
```
g_catchup = λ * (A_frontier / A) ^ θ
```
Poor countries grow faster if institutions allow absorption.

### 3.5 Investment
```
I = I0 + κ * (expectedReturn - realInterestRate) + δ * (utilization - normal) + confidenceEffect
```
- `expectedReturn` from sector profitability.
- `realInterestRate` = policy rate - expected inflation.
- `confidenceEffect` from politics, war risk, corruption.
- Investment is constrained by savings, credit, and imports of capital goods.
- Investment becomes capital next period: `K_{t+1} = K_t * (1 - depreciation) + I`.

### 3.6 Sectoral dynamics
- **Agriculture:** weather shock, yields, land, water; food security.
- **Mining/Oil:** reserves, extraction cost, depletion, resource rents, price shocks.
- **Manufacturing:** technology ladder, scale economies, global demand, supply chains.
- **Utilities:** capacity, fuel costs, grid reliability, subsidies.
- **Construction:** investment cycle, housing, infrastructure.
- **Services:** income elasticity, urbanization, digital adoption.
- **Finance:** credit growth, leverage, bubbles.
- **Public services:** budget, staffing, quality.

## 4. Labor Market

### 4.1 Labor force
```
workingAge = population[15..64]
participation = base + f(femaleEducation, childcare, culture, policy, wages)
laborForce = workingAge * participation + migrants
```
- Participation varies by gender, age, region, education.
- Retirement age policy affects participation.
- Informal work is tracked separately.

The Green Transition starts with 65% labor-force participation. Low unemployment and rising real wages encourage people to enter the labor force. The Return-to-work services program raises participation by 0.6 percentage points for the month. The Nation screen shows the labor force and participation rate. The Why? screen distinguishes changes in employment and changes in the labor force. [Labor balance values](../data/balance/labor-participation-v1.json)

Manufacturing, utilities, and extraction in The Green Transition have separate pools of qualified workers. Output can hit a skills limit while a sector still has equipment capacity. Apprenticeships and technician programs expand the matching pool from the following month. Added skills decline by 4% per month without further training. [Skills balance values](../data/balance/sector-skills-v1.json)

### 4.2 Employment
```
laborDemand_s = output_s / laborProductivity_s
totalDemand = Σ laborDemand_s
employment = min(laborForce, totalDemand)
unemployment = (laborForce - employment) / laborForce
```
- Mismatch: skills and geography can leave vacancies unfilled while unemployment is high.
- Structural unemployment floor (2–5%) depends on institutions.

### 4.3 Wages
```
w_t = w_{t-1} * (1 + π_expected + productivityGrowth + Phillips(unemploymentGap) + unionPower + minimumWageEffect)
```
- `Phillips` = `-β * (unemployment - NAIRU)`, with asymmetry (wages sticky downward).
- Minimum wage raises low-end wages but can increase unemployment among low-skilled.
- Public sector wages set a benchmark.
- Wage catch-up after inflation.

The Green Transition adjusts sector wages using last month’s inflation and hiring relative to each sector’s opening level. Pay can rise by at most 1.5% or fall by at most 0.3% per month. Opening employment shares weight the national wage index. Real wages divide that index by consumer prices, and the resulting change contributes to household demand the next month. [Wage balance values](../data/balance/wages-v1.json)

The Nation screen also shows real wage income by household group, indexed to each group’s opening wage income. The calculation allocates all sector payroll using fixed shares, then adjusts for consumer prices. This measure covers employment income. Pensions, business profits, and other income sources are outside this calculation. [Household allocation values](../data/balance/household-wages-v1.json)

### 4.4 NAIRU
- Estimated per country from institutions, demographics, and history.
- Rises with long-term unemployment, informality, and mismatch.
- Falls with active labor market policy, education, and flexibility.

### 4.5 Migration
- Domestic: rural → urban, driven by wage gaps and services.
- International: push (conflict, poverty, repression) and pull (wages, safety, visas).
- Brain drain: skilled emigration reduces human capital but generates remittances.
- Refugees: sudden inflows, fiscal cost, social tension, diaspora networks.

## 5. Prices & Inflation

### 5.1 Price setting
For each sector:
```
unitCost = (wageBill + capitalCost + intermediateCost + energyCost + taxes) / output
desiredPrice = unitCost * (1 + markup)
price_t = price_{t-1} + adjustmentSpeed * (desiredPrice - price_{t-1}) + demandPressure
```
- `adjustmentSpeed` ~0.2–0.5/month (sticky).
- `markup` depends on competition, regulation, and market power.
- `demandPressure` = `κ * (demand/supply - 1)`.

### 5.2 CPI
```
CPI = Σ_s weight_s * price_s
```
Weights from household consumption basket, updated slowly.

The Green Transition displays headline inflation for the full basket and core inflation for the basket excluding agriculture and food, and utilities. The Why? screen attributes changes in core inflation to each included sector.

### 5.3 Inflation
```
π = Σ_s weight_s * Δlog(price_s)
```
Report:
- Headline CPI
- Core (ex food/energy)
- Food inflation
- Producer prices
- Import prices
- Wage growth
- Inflation expectations (adaptive + anchored by central bank credibility)

### 5.4 Hyperinflation
If money growth and fiscal deficits are extreme:
```
π_t = π_{t-1} + γ * (deficitMonetization) + expectations
```
- Threshold effects: above ~40%/month, behavior changes (dollarization, barter).
- Central bank independence and fiscal dominance determine risk.

## 6. Fiscal Policy

### 6.1 Revenue
```
Revenue = personalIncomeTax + corporateTax + VAT + tariffs + excise
        + propertyTax + payrollTax + resourceRents + capitalGains
        + nonTaxRevenue
```
Each:
```
revenue = rate * base * compliance * (1 - evasion) * administrativeEfficiency
```
- **Compliance** depends on trust, enforcement, corruption, informal economy.
- **Laffer curve:** very high rates reduce the base.
- **Resource rents:** price × production × royalty rate; volatile.
- **Tariffs:** rate × imports; retaliation and smuggling.

In The Debt Trap, income tax applies to settled output. Collection starts at 100% and falls by 0.3 percentage points for each approval point below 55 at the start of the month. Selecting Tax increase costs another 2 percentage points of compliance. Collection stays at or above 85%. The forecast uses the same rule with output estimated before the demand shock. [Balance values](../data/balance/tax-compliance-v1.json)

### 6.2 Expenditure
| Category | Driver | Notes |
|---|---|---|
| Health | policy target, population, cost growth | Outcomes depend on efficiency |
| Education | enrollment, teachers, capital | Long-run human capital |
| Infrastructure | investment plan | Capital stock, maintenance |
| Defense | threat, doctrine, commitments | Equipment, personnel |
| Pensions | retirees, replacement rate | Demographic pressure |
| Welfare | unemployment, poverty, policy | Stabilizers |
| Subsidies | policy | Fiscal cost, distortions |
| Public wages | headcount, wage index | Patronage risk |
| R&D | policy | TFP growth |
| Debt interest | debt × rate | Compounds |
| Administration | state capacity | Corruption leakage |

### 6.3 Budget balance
```
Balance = Revenue - Expenditure
PrimaryBalance = Balance + Interest
```
- Deficit financing: domestic bonds, foreign bonds, central bank, multilateral loans, asset sales.
- Crowding out: high domestic borrowing raises rates.
- Fiscal multiplier: 0.5–1.5 depending on state of economy, openness, monetary stance.

### 6.4 Debt dynamics
```
D_t = D_{t-1} * (1 + i) + PrimaryDeficit_t
DebtRatio_t = D_t / GDP_t
```
Approximation:
```
Δ(debt/GDP) ≈ (i - g) * debt/GDP - primaryBalance/GDP + stock-flow adjustments
```
- `i` = effective interest rate (weighted average, with rollover).
- `g` = nominal GDP growth.
- If `i > g`, debt snowballs without primary surpluses.

### 6.5 Risk premium & crisis
```
spread = base + β1 * max(0, debt/GDP - threshold)
       + β2 * (1 / reservesMonths)
       + β3 * inflation
       + β4 * (1 - governance)
       + β5 * warRisk
```
- Rising spread → higher interest → higher deficit → crisis spiral.
- **Default:** player choice or forced when reserves exhausted and no lender.
- **IMF-style bailout:** loans with conditionality (austerity, reforms), unpopular.
- **Restructuring:** haircuts, maturity extension, reputation cost.

The Debt Trap uses a 4.8% base annual rate. Each month it divides opening public debt by twelve times the opening monthly output. The annual premium rises by 0.5 percentage points for every percentage point above a 14% debt ratio, up to a 6-point premium. The budget forecast and monthly accounts both show the opening ratio, base rate, and premium. [Balance values](../data/balance/debt-pricing-v1.json)

The Debt Trap’s borrowing limit is 18% of annualized opening output. If the month would close above that limit, lenders force a write-down to 16.5% and voter-group approval takes an eight-point penalty. The budget shows the write-down as a change in debt. Revenue, spending, and the primary balance still reflect the month’s operations. [Restructuring balance values](../data/balance/debt-restructuring-v1.json)

### 6.6 Fiscal rules
Optional policy: balanced-budget rule, debt brake, expenditure ceiling. Provides credibility but reduces countercyclical space.

## 7. Monetary Policy & Central Bank

### 7.1 Regime
| Regime | Description | Tradeoffs |
|---|---|---|
| Independent inflation targeter | Central bank sets rate | Credibility, but less fiscal financing |
| Dependent central bank | Government influence | Political business cycle, inflation risk |
| Currency board / hard peg | Fixed exchange rate | No independent monetary policy |
| Managed float | Interventions | FX reserves management |
| Free float | Market-determined | Volatility, imported inflation |
| Dollarization | Uses foreign currency | No seigniorage, no lender of last resort |

### 7.2 Policy rate
Taylor-style rule (with inertia):
```
i* = r_neutral + π + 0.5*(π - π_target) + 0.5*(outputGap)
i_t = 0.8*i_{t-1} + 0.2*i* + politicalPressure + crisisNoise
```
- Central bank independence affects weight on target vs political pressure.
- Zero lower bound: unconventional policy (QE) if available.
- Forward guidance affects expectations.

The Green Transition starts with a 4% annual policy rate. The government sets a 2% easing rate, a 6% tightening rate, or the 4% neutral rate. It can also maintain the previous rate. An announcement takes effect in the following month. Easing adds 0.24 percentage points to monthly demand growth and tightening subtracts the same amount. [Monetary balance values](../data/balance/monetary-policy-v1.json)

### 7.3 Money & credit
```
M2 growth = f(policyRate, reserve requirements, credit demand, FX intervention)
creditGrowth = f(M2, bank capital, risk appetite, regulation)
```
- Credit boom → asset prices, investment, imports, inflation.
- Credit crunch → recession, NPLs, bank failures.

In The Green Transition, higher policy rates attract deposits and reduce demand for loans. Banks limit loans to 85% of deposits. Unfilled loan demand reduces monthly demand growth. The Budget forecasts deposits, loans, and restrictions from the rate already in force. The Why? screen explains changes in bank balances and the funding ratio. [Banking balance values](../data/balance/banking-v1.json)

### 7.4 Exchange rate
Uncovered interest parity with frictions:
```
E_t+1/E_t = (1 + i_domestic) / (1 + i_foreign) * riskPremium
```
Plus trade balance and intervention:
```
Δlog(E) = -φ * currentAccount/GDP + ψ * (reservesTarget - reserves) + noise
```
- Depreciation improves competitiveness (J-curve) but raises import prices and debt service if foreign-currency debt.
- Pass-through to CPI ~0.2–0.5.

### 7.5 Reserves
```
reserves_t = reserves_{t-1} + currentAccount + capitalInflows - intervention + aid
```
- Import cover = reserves / monthly imports. Below 3 months = vulnerable.
- Currency crisis if reserves fall and peg is defended.

## 8. Financial Sector

### 8.1 Banks (aggregate)
The Green Transition now tracks bank equity. Banks retain a share of loan income and write off more loans when opening unemployment or policy rates are high. A 10% equity requirement can limit lending before the deposit funding limit binds. The Budget explains which limit restricts lending and forecasts equity and write-offs. [Bank capital balance values](../data/balance/bank-capital-v1.json)

```
assets = loans + securities
liabilities = deposits + wholesale funding + equity
capitalRatio = equity / riskWeightedAssets
NPLs = f(unemployment, interest rates, property prices, lending standards)
```
- Credit supply depends on capital, NPLs, regulation, confidence.
- Bank runs if confidence collapses (deposit insurance matters).
- Bailouts: fiscal cost, moral hazard.

### 8.2 Asset markets
- **Housing:** prices = f(income, interest rates, supply, credit, speculation); bubbles and crashes.
- **Equities:** index = f(profits, rates, risk appetite); wealth effect on consumption.
- **Bonds:** yields = policy rate + term premium + risk premium.

### 8.3 Capital flows
- FDI: long-term, sensitive to institutions, growth, openness.
- Portfolio: volatile, sensitive to rates and risk.
- Sudden stops: capital flight, currency crisis, recession.
- Capital controls: reduce volatility but deter investment.

### 8.4 Crises
Types:
- **Banking crisis:** credit boom, NPLs, bank failures, bailout.
- **Currency crisis:** peg defense, reserves depletion, devaluation.
- **Debt crisis:** default/restructuring.
- **Twin crises:** banking + currency.
- **Inflation crisis:** fiscal dominance, hyperinflation.

Each has a probability model driven by vulnerabilities, with a trigger event. Crises are rare but memorable.

## 9. Inequality, Poverty & Human Development

### 9.1 Distribution
Track income shares by decile (or 5 classes: poor, lower-middle, middle, upper-middle, rich).

```
Gini = f(education, taxes, transfers, labor institutions, informality, asset ownership, discrimination)
```
- Policy effects: progressive taxes and transfers reduce Gini; regressive subsidies increase it; inflation hurts the poor.
- Wealth inequality is stickier than income inequality.

### 9.2 Poverty
```
povertyRate = share of population below poverty line
```
Lines: $2.15, $3.65, $6.85/day (PPP), plus national line.
- Growth elasticity of poverty ~1.5–3, varies by inequality.
- Crises push near-poor back into poverty.

### 9.3 Human development
```
HDI = (lifeExpectancyIndex * educationIndex * incomeIndex)^(1/3)
```
- Education index: mean years + expected years.
- Income index: log GDP/capita.
- Health: life expectancy.

### 9.4 Social mobility
- Education quality, inequality, geography, caste/ethnicity, gender.
- Low mobility → persistent inequality → political instability.

## 10. Informal Economy

- Share of GDP and employment not registered/taxed.
- Drivers: taxes, regulation, corruption, weak enforcement, agriculture, informality trap.
- Effects: lower tax base, lower productivity, worker vulnerability, underreported output.
- Policy: simplification, incentives, enforcement, amnesty. Too much enforcement can hurt livelihoods.

## 11. Business Cycle & Shocks

### 11.1 Cycle
- Investment cycle (3–8 years)
- Credit cycle (5–15 years)
- Commodity cycle (5–20 years)
- Political cycle (election-driven stimulus)
- Global cycle (trade, rates, demand)

### 11.2 Shocks
| Shock | Effect |
|---|---|
| Oil price spike | Inflation up, importers hurt, exporters boom |
| Global recession | Exports down, commodity prices down |
| Natural disaster | Capital destruction, output loss, fiscal cost |
| Pandemic | Labor supply down, demand shift, health crisis |
| Sanctions | Trade costs up, finance restricted |
| War | Uncertainty, destruction, fiscal strain |
| Tech breakthrough | TFP boost, disruption |
| Commodity discovery | Dutch disease risk |

### 11.3 Dutch disease
Resource boom → currency appreciation → manufacturing competitiveness falls → deindustrialization. Policy: sovereign wealth fund, fiscal rules, diversification.

## 12. Economic Policy Levers (Player)

### Fiscal
- Tax rates (income, corporate, VAT, tariffs, property, resource)
- Spending levels (health, education, infrastructure, defense, welfare, R&D, subsidies)
- Deficit and debt strategy
- Sovereign wealth fund
- Industrial policy / subsidies
- Price controls
- Minimum wage
- Pension age

### Monetary
- Policy rate (if independent, influence only)
- Reserve requirements
- FX intervention
- Capital controls
- Exchange rate regime
- Quantitative easing (advanced)

### Structural
- Business regulation
- Labor market flexibility
- Competition policy
- Privatization / nationalization
- Trade openness
- Infrastructure investment
- Education and skills
- R&D funding
- Property rights and rule of law
- Bankruptcy law

### Trade
- Tariffs, quotas, export controls
- FTAs, customs unions
- Sanctions and embargoes
- Currency manipulation
- Strategic stockpiles
- Supply chain diversification

## 13. Economic Indicators (UI)

### Dashboard
- Real GDP and growth
- GDP per capita
- Inflation (headline/core)
- Unemployment
- Debt/GDP
- Budget balance
- Current account
- Reserves (months of imports)
- Policy rate
- Exchange rate
- Gini
- Poverty rate
- HDI
- Business confidence
- Consumer confidence
- Credit growth
- Housing prices

### Charts
- 12-month and 10-year views
- Compare to peers
- Forecast (model-based, with uncertainty)

## 14. Calibration Targets

The economy should produce plausible distributions, not exact predictions.

| Indicator | Target range (normal times) |
|---|---|
| Real GDP growth | 0–6% (developed 0–3%, emerging 2–8%) |
| Inflation | 0–6% (crises 10–100%+) |
| Unemployment | 3–15% (crises 15–30%) |
| Debt/GDP | 20–120% (crises 150%+) |
| Current account | -8% to +8% of GDP |
| Gini | 25–60 |
| Poverty ($6.85) | 1–80% |
| Business cycle length | 5–10 years |
| Crisis frequency | 1 per 10–20 years per country |
| Fiscal multiplier | 0.5–1.5 |

## 15. Known Simplifications (and Why)

| Simplification | Reason | Mitigation |
|---|---|---|
| Aggregated firms | Performance, legibility | Sector × size classes |
| No full DSGE | Opaque, fragile | Calibrated behavioral equations |
| 20 sectors | Mobile performance | Expand to 27 post-launch |
| Annual capital stock | Slow variable | Monthly investment flow |
| No individual banks | Performance | Aggregate + named major banks |
| No full IO table | Data/complexity | Aggregated matrix + critical inputs |
| Rational expectations not assumed | Realism, gameplay | Adaptive expectations + credibility |

## 16. Example: A Policy Chain

**Player action:** Raise minimum wage by 20%.

```
Month 1:
  low-wage workers' income +8%
  firm unit costs +3% in labor-intensive sectors
  consumer demand +1.5%
  approval among workers +4, among business -3

Month 3:
  prices +1.2% (pass-through)
  youth unemployment +0.8% (labor demand response)
  informal hiring +1%
  inflation expectations +0.3%

Month 6:
  real wages +2% (partially eroded by inflation)
  central bank raises rate 0.5%
  investment -0.5%
  poverty -0.6%

Month 12:
  employment -0.4% in textiles, +0.2% in services
  approval net +1 (workers gain, business loses, consumers feel prices)
  election risk shifts in industrial districts
```

This is the kind of chain the "Why?" panel should expose.

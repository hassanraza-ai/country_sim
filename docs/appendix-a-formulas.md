# Appendix A — Formula Reference

> All formulas are starting points for implementation and calibration, not immutable truths. Parameters live in data files.

## Notation

| Symbol | Meaning |
|---|---|
| `t` | Time (month) |
| `c` | Country |
| `r` | Region / province |
| `s` | Sector |
| `g` | Population group |
| `p` | Party |
| `i, j` | Countries (trade) |
| `Y` | Output / GDP |
| `K` | Capital stock |
| `L` | Labor |
| `A` | Total factor productivity |
| `h` | Human capital |
| `p` | Price (context-dependent) |
| `π` | Inflation |
| `i` | Interest rate (context-dependent) |
| `E` | Exchange rate |
| `D` | Debt or demand (context-dependent) |
| `σ` | Elasticity of substitution |
| `ε` | Elasticity |
| `β` | Coefficient |

---

## 1. Production

### 1.1 CES production
```
Y = A * [ α * K^ρ + (1-α) * (h*L)^ρ ]^(1/ρ)
σ = 1 / (1 - ρ)
```
- `α` ∈ [0.2, 0.5]
- `σ` ∈ [0.5, 1.5]
- `ρ` = (σ-1)/σ

### 1.2 Cobb–Douglas (special case)
```
Y = A * K^α * (h*L)^(1-α)
```

### 1.3 Intermediates (Leontief)
```
M_s = Σ_j a_{s,j} * Y_j
```
- `a_{s,j}` from input–output tables.
- Value added = `Y - Σ M`.

### 1.4 Capacity utilization
```
u = clamp(D / capacity, 0, u_max)
output = min(D, capacity * u_max)
```

### 1.5 TFP growth
```
Δlog A = g_tech + λ*(A_frontier/A)^θ + g_inst + g_trade + shock
```

### 1.6 Capital accumulation
```
K_{t+1} = K_t * (1 - δ) + I_t
```

### 1.7 Investment
```
I = I0 + κ*(r_expected - r_real) + δ*(u - u_normal) + confidence
```

---

## 2. Demand & Prices

### 2.1 Linear Expenditure System (LES)
```
p_i * c_i = p_i * γ_i + β_i * (Y - Σ_j p_j * γ_j)
```
- `γ_i` = subsistence quantity.
- `β_i` = marginal budget share, Σβ = 1.

### 2.2 Price adjustment
```
p_t = p_{t-1} + κ*(p_desired - p_{t-1}) + λ*(D/S - 1)
p_desired = unitCost * (1 + markup)
```

### 2.3 Unit cost
```
unitCost = (w*L + r*K + Σ p_m*M + energyCost + taxes) / Y
```

### 2.4 CPI
```
CPI = Σ_s w_s * p_s
π = Δlog CPI
```

### 2.5 Phillips curve (wages)
```
w_t = w_{t-1} * (1 + π_e + g_prod - β*(u - u_n) + union + minWage)
```

### 2.6 Taylor rule
```
i* = r_n + π + 0.5*(π - π*) + 0.5*(y - y*)
i_t = ρ*i_{t-1} + (1-ρ)*i* + pressure
```

### 2.7 Fisher equation
```
r_real ≈ i - π_e
```

### 2.8 Exchange rate (UIP + flow)
```
E_{t+1}/E_t = (1+i_d)/(1+i_f) * riskPremium
Δlog E = -φ*(CA/GDP) + ψ*(reservesTarget - reserves) + noise
```

---

## 3. Fiscal

### 3.1 Revenue
```
R = Σ_k rate_k * base_k * compliance_k * (1 - evasion_k) * adminEff
```

### 3.2 Budget balance
```
B = R - G
PrimaryB = B + interest
```

### 3.3 Debt dynamics
```
D_t = D_{t-1}*(1+i) + PrimaryDeficit_t
Δ(D/Y) ≈ (i - g)*D/Y - PrimaryB/Y + SFA
```

### 3.4 Risk premium
```
spread = base + β1*max(0, D/Y - threshold) + β2/reservesMonths
       + β3*π + β4*(1-governance) + β5*warRisk
```

### 3.5 Fiscal multiplier
```
ΔY = multiplier * ΔG
multiplier ∈ [0.5, 1.5]
```

### 3.6 Laffer curve
```
Revenue = rate * base(rate)
base'(rate) < 0 for rate > rate*
```

---

## 4. Labor

### 4.1 Labor force
```
LF = workingAge * participation + migrants
participation = base + f(education, childcare, culture, wages)
```

### 4.2 Employment
```
L_demand_s = Y_s / laborProductivity_s
E = min(LF, Σ L_demand_s)
u = (LF - E)/LF
```

### 4.3 NAIRU
```
u_n = f(institutions, demographics, mismatch, longTermUnemployment)
```

### 4.4 Okun's law
```
Δu ≈ -0.5*(ΔY/Y - g_potential)
```

---

## 5. Inequality & Poverty

### 5.1 Gini (discrete)
```
G = (Σ_i Σ_j |x_i - x_j|) / (2*n^2*μ)
```

### 5.2 Poverty headcount
```
P = (1/N) * Σ_i 1[y_i < line]
```

### 5.3 HDI
```
HDI = (LEI * EI * II)^(1/3)
LEI = (LE - 20)/(85 - 20)
EI = (MYS/15 + EYS/18)/2
II = (log(GDPpc) - log(100))/(log(75000) - log(100))
```

### 5.4 Social mobility
```
mobility = f(educationQuality, inequality, geography, discrimination)
```

---

## 6. Trade

### 6.1 Gravity
```
X_ij = G * (Y_i^α * Y_j^β) / D_ij^θ * exp(γ*FTA - δ*tariff + ζ*border + ...)
```

### 6.2 Armington share
```
share_ij = (q_i / p_ij)^σ / Σ_k (q_k / p_kj)^σ
p_ij = p_i*(1+tariff_ij)*transport_ij*(1+NTB_ij)*fx_ij
```

### 6.3 Trade flow
```
X_ij,s = share_ij,s * D_j,s
```

### 6.4 Transport cost
```
transport_ij = base * D^0.3 * (1/infra) * freightIndex * chokepointRisk
```

### 6.5 Current account
```
CA = TB + SB + PI + SI
```

### 6.6 Real exchange rate
```
REER = E * (P_foreign / P_domestic)
```

### 6.7 Marshall–Lerner
```
|ε_exports| + |ε_imports| > 1 → depreciation improves trade balance
```

### 6.8 RCA
```
RCA_i,s = (X_i,s / X_i) / (X_world,s / X_world)
```

---

## 7. Politics

### 7.1 Ideology distance
```
d(a,b) = sqrt( Σ_k w_k*(a_k - b_k)^2 )
```

### 7.2 Congruence
```
congruence = exp(-d^2 / (2σ^2))
```

### 7.3 Group approval
```
A_g = σ(β0 + β1*Δincome + β2*employment + β3*(π*-π)
      + β4*services + β5*security - β6*corruption
      + β7*congruence + β8*valence - β9*repression + ε)
```

### 7.4 National approval
```
A = Σ_g w_g * A_g
```

### 7.5 Vote utility
```
U_gp = β_econ*econ_gp + β_id*congruence(g,p) + β_val*valence_p
     + β_grp*affinity_gp + β_camp*campaign_gp + β_inc*incumbent
     + β_tac*viability_p + ε
```

### 7.6 Vote share (logit)
```
s_p = exp(λU_p) / Σ_q exp(λU_q)
```

### 7.7 Turnout
```
turnout_g = base_g + β1*competitiveness + β2*grievance - β3*alienation
```

### 7.8 Effective number of parties
```
ENP = 1 / Σ s_p^2
```

### 7.9 Coalition utility
```
U_p = officePayoff*seatShare + policyInfluence - ideologyCost*distance
```

### 7.10 Government stability
```
stability = f(majority, dispersion, economy, scandals, shocks)
```

### 7.11 Coup risk
```
coupRisk = f(loyalty, grievance, legitimacy, crisis, foreignInfluence)
```

### 7.12 Protest probability
```
P(protest) = f(grievance, mobilization, opportunity, repression, contagion)
```

---

## 8. War

### 8.1 Lanchester square law
```
dA/dt = -β*B
dB/dt = -α*A
αA^2 - βB^2 = constant
```

### 8.2 Lanchester linear law
```
dA/dt = -β*B/A? → linear: dA/dt = -β*B
```
(For area fire, attrition depends on enemy strength; outcome based on αA₀ - βB₀.)

### 8.3 Mixed attrition
```
casualties_A = k * B^m * quality_B * supply_B * morale_B * terrain / protection_A
m ∈ [0.5, 1.5]
```

### 8.4 Salvo model
```
strike_A = N_A * p_hit_A * warhead_A * sortieRate_A
defense_B = N_B * p_intercept_B * readiness_B
damage_B = max(0, strike_A - defense_B)
```

### 8.5 Effective power
```
P_eff = P_raw * readiness * morale * training * doctrine
      * supply * terrain * airSupport * EW * intel
```

### 8.6 Supply ratio
```
supplyRatio = min(available, transport, demand) / demand
```

### 8.7 Combat power degradation
```
if supplyRatio < 0.8: readiness *= supplyRatio^0.5
if supplyRatio < 0.5: morale -= 1
if supplyRatio < 0.2: collapse risk
```

### 8.8 War weariness
```
weariness = f(casualties, duration, hardship, censorship, opposition, goals)
```

### 8.9 War score
```
warScore = w1*territory + w2*casualties + w3*economy + w4*support + w5*morale
```

### 8.10 Deterrence
```
deterrence = capability * credibility * communication
```

---

## 9. Demography

### 9.1 Cohort projection
```
P_{a+1,t+1} = P_{a,t} * (1 - mortality_a) + netMigration_a
P_{0,t+1} = births_t * (1 - infantMortality)
births = Σ_a fertility_a * women_a
```

### 9.2 Fertility
```
TFR = f(income, femaleEducation, urbanization, childMortality, culture, policy)
```

### 9.3 Life expectancy
```
e0 = ∫ S(a) da
S(a) = exp(-∫ mortality(x) dx)
```

### 9.4 Dependency ratio
```
DR = (young + old) / workingAge
```

### 9.5 Migration
```
flow_ij = f(wageGap, employmentGap, safety, freedom, diaspora, visa, distance)
```

---

## 10. Health

### 10.1 SIR model
```
S' = -β*S*I/N
I' = β*S*I/N - γ*I
R' = γ*I
R0 = β/γ
```

### 10.2 Mortality with capacity
```
mortality = baseMortality * (1 + max(0, I/capacity - 1)*severity)
```

### 10.3 Health production
```
health = f(spending, doctors, beds, medicine, access, education, environment)
```

---

## 11. Environment

### 11.1 Emissions
```
E = Σ_s activity_s * intensity_s
```

### 11.2 Temperature
```
ΔT = λ * log2(CO2/CO2_pre) + naturalVariability
λ ≈ 3°C (range 2–5)
```

### 11.3 Climate damage
```
damage = f(ΔT) * exposure * vulnerability
```

### 11.4 Resource depletion
```
R_{t+1} = R_t - production + discoveries
cost = f(1/R)
```

### 11.5 Disaster risk
```
risk = hazard * exposure * vulnerability
```

---

## 12. Culture & Soft Power

### 12.1 Cultural distance
```
d_culture = sqrt( Σ w_k*(x_k - y_k)^2 )
```

### 12.2 Soft power
```
softPower = w1*culture + w2*values + w3*aid + w4*education
          + w5*media + w6*diaspora + w7*reputation
          - w8*repression - w9*atrocities
```

### 12.3 Cultural change
```
Δvalues = generationalReplacement + shock + policy + media
```

### 12.4 Social cohesion
```
cohesion = f(trust, inequality, fractionalization, polarization, identity, institutions)
```

---

## 13. Legacy Score

### 13.1 Dimension scores
```
Prosperity = normalize(GDPpc, growth, unemployment, poverty)
Freedom = normalize(civilLiberties, politicalRights, ruleOfLaw)
Security = normalize(crime, terrorism, warOutcomes, coupRisk)
Influence = normalize(alliances, UNvotes, softPower)
Culture = normalize(culturalExports, trust, education, heritage)
Sustainability = normalize(emissions, resources, debt, climateAdaptation)
```

The Green Transition allocates 45 Sustainability points to debt relative to annualized output, 15 to the fraction of monthly accounts in balance, 25 to low emissions intensity, and 15 to the reservoir buffer. Zero average emissions earn full emissions credit, and four or more modeled units per 100 units of domestic output earn zero. For the reservoir, divide mean month-end stock by storage capacity. Both averages cover the settled turns of the campaign. [Balance values](../data/balance/environmental-legacy-v1.json)

### 13.2 Overall
```
Legacy = Σ w_d * Dimension_d * difficultyMultiplier + scenarioBonus
```

### 13.3 Grade thresholds
```
< 30: Failing State
30–45: Fragile
45–60: Stable
60–75: Prosperous
75–90: Great Power
90+: Civilization Changer
```

---

## 14. Utility Functions

### 14.1 Normalization
```
normalize(x, min, max) = clamp((x - min)/(max - min), 0, 1)
```

### 14.2 Logistic
```
σ(x) = 1 / (1 + exp(-x))
```

### 14.3 Softmax
```
softmax(x_i) = exp(x_i) / Σ_j exp(x_j)
```

### 14.4 Gini (alternative)
```
G = 1 - Σ_i (X_i - X_{i-1})*(Y_i + Y_{i-1})
```
(Lorenz curve approximation.)

---

## 15. Parameter Table (Starting Values)

| Parameter | Symbol | Range | Default |
|---|---|---|---|
| Capital share | α | 0.2–0.5 | 0.33 |
| Elasticity of substitution | σ | 0.5–1.5 | 1.0 |
| Depreciation | δ | 0.02–0.08 | 0.05/yr |
| Price adjustment | κ | 0.1–0.5 | 0.3/mo |
| Phillips slope | β | 0.1–0.5 | 0.25 |
| NAIRU | u_n | 2–8% | 5% |
| Fiscal multiplier | m | 0.5–1.5 | 1.0 |
| Trade elasticity | σ_trade | 3–8 | 5 |
| Distance elasticity | θ | 0.8–1.5 | 1.2 |
| Risk premium slope | β1 | 0.01–0.05 | 0.02 |
| Approval sensitivity | β | 0.5–2.0 | 1.0 |
| War attrition | k | 0.01–0.1 | 0.05/day |
| Supply threshold | — | 0.2–0.8 | 0.5 |
| Climate sensitivity | λ | 2–5 | 3 |
| Soft power weight | w | 0.1–0.3 | 0.2 |

---

## 16. Determinism Notes

- Round state values to 6 decimals after each system.
- Use fixed iteration order (sorted IDs).
- Seed RNG per system per turn:
  ```
  rng = PCG64(hash(seed, turn, systemId, entityId))
  ```
- Avoid transcendental functions in hot loops unless using deterministic approximations.
- Store RNG state in saves.
- Golden tests compare checksums, not floats.

# 08 — War

> **Design goal:** Wars are won by logistics, morale, and production — not by a single battle roll. The player should feel the weight of ammunition, fuel, casualties, and time. War should be the most expensive thing a country can do.

## 1. Principles

1. **War is a continuation of politics.** Every war has goals, constraints, and an exit.
2. **Logistics decides campaigns.** Supplies, fuel, ammunition, spare parts, and transport.
3. **Morale is a resource.** Casualties, duration, home front, ideology, and leadership.
4. **Technology matters, but so does quantity.** A few advanced systems can be overwhelmed by mass.
5. **Occupation is harder than conquest.** Resistance, insurgency, and legitimacy.
6. **Nuclear weapons change everything.** Deterrence, escalation, and taboo.
7. **No clean victories.** Every war leaves scars: debt, trauma, refugees, radicalization, reputation.

### Harbor Recovery conflict slice

The fictional West Ridge dispute opens in April. Its theater tracks six abstract unit groups, supply stock, morale, and the other side’s resolve. Daily ticks consume supply and record changes in unit readiness as pressure or shortages. The monthly dashboard shows both causes. Funding extra supplies adds to the budget; a ceasefire request after the first month can produce mutual withdrawal. A monitored truce ends a prolonged dispute. The scenario defines a 75-day limit.

## 2. Force Structure

### 2.1 Personnel
| Category | Description |
|---|---|
| Active personnel | Full-time soldiers |
| Reserves | Trained part-time, mobilization |
| Paramilitary | Gendarmerie, militias, internal troops |
| Conscripts | Mandatory service |
| Contractors / PMCs | Private military companies |
| Special forces | Elite units |
| Intelligence personnel | Military intelligence |

### 2.2 Equipment categories
- **Land:** tanks, armored vehicles, artillery, MLRS, air defense, drones, engineering, transport.
- **Air:** fighters, bombers, transport, helicopters, UAVs, tankers, AWACS.
- **Sea:** carriers, destroyers, frigates, submarines, patrol boats, amphibious, mines.
- **Strategic:** ballistic missiles, cruise missiles, nuclear warheads, early warning.
- **Cyber/space:** cyber units, satellites, EW.
- **Logistics:** trucks, rail, fuel, ammunition, medical.

### 2.3 Equipment quality
Each equipment type has:
- Quantity
- Technology level (0–100)
- Readiness (% functional)
- Maintenance status
- Ammunition stock
- Spare parts
- Crew training

### 2.4 Formations
- Divisions, brigades, regiments, battalions.
- Templates: armor, mechanized, infantry, artillery, airborne, marine, special ops.
- Support: logistics, medical, engineering, signals, intelligence.
- Named formations with history and morale (Tier A).

### 2.5 Doctrine
| Doctrine | Focus | Tradeoffs |
|---|---|---|
| Attrition | Mass, firepower | High casualties, supply-heavy |
| Maneuver | Speed, encirclement | Requires training, logistics |
| Blitzkrieg | Combined arms, breakthrough | Coordination-intensive |
| Guerrilla | Asymmetric, terrain | Weak in conventional battles |
| Fortress | Defense, fortifications | Passive, costly |
| Air superiority | Air power | Expensive, weather-dependent |
| Naval | Sea control | Limited land impact |
| Nuclear deterrence | Second strike | Taboo, escalation |

## 3. Military Budget & Procurement

### 3.1 Budget
```
DefenseBudget = personnel + operations + procurement + maintenance + R&D + basing + aid
```
- Personnel: pay, benefits, pensions.
- Operations: fuel, training, deployments.
- Procurement: new equipment (multi-year).
- Maintenance: readiness.
- R&D: technology.

### 3.2 Procurement
- Domestic production vs imports.
- Cost, delivery time, technology transfer, political strings.
- Corruption and kickbacks.
- Industrial base: can you build spares and ammunition?

### 3.3 Mobilization
```
mobilizationCapacity = f(population, reserves, equipment stocks, industry, transport, time)
```
- Partial vs full mobilization.
- Economic cost: labor diverted, production disrupted.
- Political cost: conscription unpopular.

### 3.4 Military-industrial complex
- Defense industry as economic sector.
- Exports, jobs, lobbying.
- Sanctions and supply chain dependencies.

## 4. Combat Model

### 4.1 Strategic layer
- Theaters, fronts, provinces.
- Objectives: cities, ports, capitals, resources, chokepoints.
- Supply lines from home to front.

### 4.2 Operational layer
- Each province has terrain, fortifications, infrastructure, defenders, attackers.
- Combat resolved daily.
- Front line advances based on combat outcomes.

### 4.3 Tactical abstraction
No real-time tactical battles. Combat is resolved by a model with:
- Force ratio
- Firepower
- Protection
- Mobility
- Training
- Morale
- Supply
- Terrain
- Air support
- Electronic warfare
- Intelligence

### 4.4 Lanchester models
For aimed fire (modern combat):
```
dA/dt = -β * B
dB/dt = -α * A
```
Solution: `αA² - βB² = constant` (square law). Concentration matters.

For area fire (artillery, indirect):
```
dA/dt = -β * B / A?  → linear law
```
Actually linear law: `dA/dt = -β * B`, with attrition proportional to enemy strength but not own; the outcome depends on `αA₀ - βB₀`.

Use a **mixed model**:
```
casualties_A = k * (B^m) * quality_B * supply_B * morale_B * terrain_B / protection_A
```
- `m` between 0.5 and 1.5 depending on engagement type.
- Stochastic: Poisson draw around expected casualties.

### 4.5 Salvo model (air/naval/missiles)
```
strikePower_A = N_A * p_hit_A * warhead_A * sortieRate_A
defense_B = N_B * p_intercept_B * readiness_B
damage_B = max(0, strikePower_A - defense_B)
```
- Missile salvos, air strikes, naval engagements.
- Saturation attacks can overwhelm defense.
- Ammunition depletion matters.

### 4.6 Force multiplier
```
effectivePower = rawPower * readiness * morale * training * doctrine * supply * terrain * airSupport * EW * intel
```
Each multiplier 0.5–1.5; compounding creates large differences.

### 4.7 Attrition and replacements
- Casualties: killed, wounded, captured, missing.
- Equipment losses: destroyed, damaged, captured.
- Replacements: manpower, equipment production, imports.
- Fatigue: units degrade over time without rest.

### 4.8 Weather & terrain
- Terrain: plains, hills, mountains, forests, urban, desert, swamp, river.
- Weather: winter, mud, rain, heat, storms.
- Effects on mobility, air support, supply, attrition.

## 5. Domains

### 5.1 Land
- Frontline combat, breakthroughs, encirclement.
- Artillery, armor, infantry, drones.
- Fortifications, mines, trenches.
- Urban combat: costly, slow, civilian harm.

### 5.2 Air
- Air superiority: fighters, SEAD, AWACS.
- Close air support: helps ground.
- Strategic bombing: infrastructure, morale, economy.
- Air defense: SAMs, interceptors.
- Drones: reconnaissance, strike, loitering munitions.
- Attrition: pilots, aircraft, airbases.

### 5.3 Naval
- Sea control, sea denial.
- Blockade: trade, supplies.
- Anti-ship missiles, submarines, carriers.
- Amphibious operations.
- Chokepoints.

### 5.4 Cyber & space
- Cyber attacks on command, infrastructure, economy.
- Espionage, disruption, deception.
- Satellites: reconnaissance, communications, navigation.
- Anti-satellite weapons.
- Attribution and escalation.

### 5.5 Information
- Propaganda, disinformation, psychological operations.
- Media control, censorship.
- Morale, recruitment, international support.

### 5.6 Nuclear
- Arsenals, delivery systems, doctrine.
- Deterrence, second strike, launch on warning.
- Escalation ladder, red lines.
- Fallout, casualties, climate effects.
- Taboo: first use causes massive reputation loss.

## 6. Logistics

### 6.1 Supply chain
```
Factory → depot → rail/road → front → unit
```
- Fuel, ammunition, food, water, medicine, spare parts.
- Transport capacity, infrastructure, distance.
- Interdiction by air/naval/partisans.

### 6.2 Supply model
```
supplyAvailable = production + stockpile + imports - civilianUse
supplyDelivered = min(supplyAvailable, transportCapacity, demand)
supplyRatio = supplyDelivered / demand
```
- `supplyRatio < 0.8` → readiness and morale decay.
- `supplyRatio < 0.5` → combat power halved.
- `supplyRatio < 0.2` → collapse, surrender, desertion.

### 6.3 Critical supplies
- Ammunition (artillery, missiles, small arms)
- Fuel
- Spare parts
- Food/water
- Medical
- Winter equipment

### 6.4 Strategic stockpiles
- Pre-war stockpiling.
- Wartime production surge.
- Imports and allies.
- Sabotage and blockade.

### 6.5 Economic conversion
- Civilian industry to military production.
- Conscription of labor.
- Rationing.
- Inflation, shortages, black markets.

## 7. Morale & Home Front

### 7.1 Unit morale
```
morale = base + training + leadership + supply + victories - casualties - fatigue - ideologyMismatch
```
- Low morale → desertion, surrender, poor performance.
- Elite units have higher baseline.

### 7.2 War weariness
```
weariness = f(casualties, duration, economicHardship, censorship, opposition, warGoalsClarity)
```
- High weariness → protests, draft resistance, political pressure for peace.
- Rally effect early; fatigue later.

### 7.3 Propaganda
- Boosts morale and support short-term.
- Erodes trust if lies are exposed.
- Censorship and information control.

### 7.4 Casualties
- Killed, wounded, missing, POWs.
- Demographic impact: lost young men, widows, orphans.
- Trauma, radicalization, veterans' issues.

### 7.5 Civilian impact
- Displacement, refugees, casualties, infrastructure damage.
- War crimes and atrocities (abstracted, with consequences).
- International condemnation, sanctions, tribunals.

## 8. Occupation & Insurgency

### 8.1 Control
```
control = f(militaryPresence, localCollaboration, services, repression, resistance)
```
- Occupied provinces have control percentage.
- Low control → insurgency, sabotage, attacks.

### 8.2 Resistance
```
resistance = f(nationalism, grievance, ethnicTies, repression, foreignSupport, terrain)
```
- Guerrilla tactics, IEDs, assassinations.
- Counterinsurgency: hearts and minds, local forces, development.
- Repression: short-term control, long-term radicalization.

### 8.3 Counterinsurgency
- Troop density, intelligence, local governance, economic development.
- Costs: money, casualties, time, legitimacy.
- Success is slow and uncertain.

### 8.4 War crimes & accountability
- Atrocities damage reputation, trigger investigations, sanctions, tribunals.
- Command responsibility.
- Post-war justice and reconciliation.

## 9. Nuclear Weapons

### 9.1 Acquisition
- Research, fissile material, delivery systems, testing.
- Time: years; cost: high; detection: likely.
- Non-proliferation regime: inspections, sanctions, strikes.

### 9.2 Deterrence
```
deterrence = arsenal * survivability * credibility * communication
```
- Second-strike capability: submarines, mobile launchers, hardened silos.
- Mutually assured destruction.
- Extended deterrence: protecting allies.

### 9.3 Escalation
- Tactical vs strategic use.
- Red lines, launch on warning, delegation.
- Accidents and miscalculation.
- Fallout, humanitarian catastrophe, climate effects.

### 9.4 Proliferation cascade
- One state going nuclear can trigger neighbors.
- Alliances may weaken or strengthen.

## 10. War Termination & Peace

### 10.1 War score
```
warScore = f(territoryControl, casualties, economicDamage, internationalSupport, morale, time)
```
- Each side has a score; negotiations reflect relative position.
- Domestic politics constrain acceptable terms.

### 10.2 Ceasefire
- Temporary halt; monitoring; violations.
- Can freeze conflict (frozen conflict).

### 10.3 Peace treaty
- Territory, reparations, disarmament, guarantees, tribunals, reconstruction.
- Ratification; implementation; spoilers.

### 10.4 Post-war
- Reconstruction costs.
- Refugees, displaced persons.
- Veterans, trauma, radicalization.
- Debt, inflation, destroyed capital.
- Political consequences: regime change, blame, purge, reform.
- International order: alliances, norms, deterrence.

## 11. Proxy War & Foreign Intervention

- Arms, money, training, intelligence to proxies.
- Foreign fighters, PMCs.
- Sanctions, no-fly zones, humanitarian intervention.
- Escalation risk: proxy → direct conflict.
- Blowback: proxies turn against patrons.

## 12. War AI

### 12.1 Strategic AI
- War goals: territory, regime change, resources, security, prestige.
- Assess balance: forces, logistics, alliances, economy, morale.
- Choose strategy: blitz, attrition, blockade, insurgency, limited war.
- Manage escalation: avoid great-power intervention, nuclear thresholds.

### 12.2 Operational AI
- Allocate forces to fronts.
- Concentrate strength, defend key points.
- Logistics prioritization.
- Reserves, rotations, reinforcements.

### 12.3 Peace AI
- Accept terms when war score is bad and costs are high.
- Exploit player weakness.
- Use mediation and face-saving exits.

## 13. War UI

### 13.1 War room
- Front lines, theaters, objectives.
- Force comparison: personnel, equipment, readiness, supply.
- Logistics map: supply routes, depots, interdiction.
- Casualties, war weariness, war score.
- Diplomacy: allies, mediators, sanctions.

### 13.2 Unit management
- Formations, templates, deployment.
- Readiness, morale, supply, experience.
- Reinforcements, rotations.

### 13.3 Battle resolution
- Daily tick animation (optional).
- Casualty reports, territory changes, supply status.
- "Why?" panel: force ratio, supply, morale, terrain, air support.

### 13.4 Peace conference
- Terms, concessions, guarantees, reparations.
- Domestic ratification forecast.
- International reaction.

## 14. Balance Targets

| Metric | Target |
|---|---|
| War duration | 3–24 months (limited), 1–5 years (major) |
| Casualties (major war) | 0.5–5% of population |
| Defense budget share | 1–10% GDP (war 15–40%) |
| Logistics impact | 20–50% of combat power variance |
| Nuclear use frequency | < 1% of games (but possible) |
| Coup risk during war | 2–10%/year (if losing) |
| War weariness threshold | 12–36 months |
| Post-war reconstruction | 5–20% of GDP |

## 15. Example: A War That Stalls

**Situation:** You invade a neighbor to secure a resource-rich province. You have more tanks and aircraft.

```
Month 1:
  Rapid advance. Air superiority. Enemy retreats.
  International sanctions begin. Allies waver.

Month 3:
  Supply lines stretch. Fuel and ammunition consumption high.
  Enemy switches to insurgency. Drones destroy supply trucks.
  Casualties rise. War weariness starts.

Month 6:
  Offensive stalls. Artillery ammunition low.
  Domestic opposition grows. Sanctions hurt economy.
  Enemy receives foreign arms.

Month 9:
  You can:
    (a) Mobilize more, escalate, risk great-power intervention
    (b) Negotiate ceasefire, keep some territory
    (c) Withdraw, lose prestige but end war
  Each choice has domestic, economic, and diplomatic consequences.
```

The player's pre-war stockpile and industrial base determine whether month 6 is a stalemate or a breakthrough.

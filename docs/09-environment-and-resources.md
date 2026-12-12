# 09 — Environment & Resources

> **Design goal:** Nature is a creditor that always collects. Resources fuel growth, but depletion, pollution, and climate change create long-run constraints that the player cannot ignore forever.

## 1. Why Environment Is a System

- Energy powers production and transport.
- Water and land feed people.
- Minerals build technologies and weapons.
- Emissions change the climate, which changes agriculture, disasters, and health.
- Resource dependence shapes politics, corruption, and foreign policy.
- Environmental degradation creates migration, conflict, and fiscal costs.

Environment is not a "green" side system. It is the material base of everything else.

## 2. Energy

### 2.1 Energy balance
```
Primary energy supply = domestic production + imports - exports
Primary energy consumption = Σ sectors (industry, transport, buildings, agriculture)
Electricity = generated from coal, gas, oil, nuclear, hydro, wind, solar, biomass, geothermal
```

### 2.2 Energy sources
| Source | Cost | Emissions | Security | Notes |
|---|---|---|---|---|
| Coal | Low | Very high | High (domestic) | Air pollution |
| Oil | Medium | High | Low (imports) | Transport, petrostate |
| Gas | Medium | Medium | Medium | Heating, power, fertilizer |
| Nuclear | High capex | Very low | High | Waste, proliferation, accidents |
| Hydro | High capex | Low | High | Drought risk, displacement |
| Wind | Medium | Very low | Medium | Intermittent |
| Solar | Falling | Very low | Medium | Intermittent, land |
| Biomass | Low | Medium | High | Land competition |
| Geothermal | Medium | Very low | High | Location-specific |

In The Green Transition, available wind supplies the grid first. Thermal plants meet the remaining requirement within their generation capacity, available fuel, and the grid’s monthly limit. Wind availability varies by month. Extraction sets aside fuel for the following month. Power plants can buy up to the unused portion of the industrial import allowance, one fifth of which is reserved for fuel. Fuel shortages reduce domestic utility output, which can increase utility imports or put upward pressure on prices. [Power balance values](../data/balance/power-generation-v1.json)

### 2.3 Energy demand
- Grows with income, population, industrialization, urbanization.
- Efficiency reduces intensity.
- Prices and policy shape demand.
- Electrification of transport and heating.

### 2.4 Energy security
- Import dependence.
- Supplier concentration.
- Chokepoints.
- Strategic reserves. In The Green Transition, Winter fuel landing slots reserve a larger share of the shared extraction import allowance for power plants. Factories and construction can draw less imported stock when they compete for the same shipments. [Fuel priority balance values](../data/balance/fuel-priority-v1.json)
- The utility shortage history explains how much demand remained after electricity imports. The power plant fuel import history attributes fuel purchases to their suppliers.
- Grid reliability. When the utility board tests its reserve plan, hiring standby generators raises thermal capacity for one turn. A voluntary agreement instead reduces electricity demand for the month. The follow-up decisions can extend the rental or renew the savings. [Utility response balance values](../data/balance/utility-response-v1.json)

The Why? screen charts how wind, solar, hydro, and thermal plants share domestic generation. The renewable electricity chart shows each renewable source's contribution to the total. Solar output follows the season. Wind and solar dispatch before thermal generation, within available grid capacity. [Solar balance values](../data/balance/solar-generation-v1.json)

The Green Transition also uses run-of-river hydro. Incoming water determines how much the turbines can generate before the grid calls on thermal power. Dry months reduce hydro supply and can increase pressure on fuel and electricity imports. The water used to calculate river flow continues into the agricultural reservoir. [Hydro balance values](../data/balance/hydro-generation-v1.json) The power plant fuel chart accounts for opening stock, imports, fuel burned, and the amount reserved from domestic extraction.

### 2.5 Energy transition
- Renewables buildout; storage; grid upgrades. In The Green Transition, Solar installation grants fund additional capacity that comes online the following month. The new panels remain subject to seasonal sunlight and the grid limit. [Solar investment balance values](../data/balance/solar-investment-v1.json)
- Grid maintenance crews restore capacity immediately and leave another 4.5% of base grid capacity available from the following month. That bonus wears down by 5% per month. Projects that restore grid capacity share a 12% cap. The program also raises utility demand growth by 0.6 percentage points in the funded month. The trade forecast and settled economy report show unused grid capacity and how much demand was served domestically, served through imports, or left unmet. [Grid investment balance values](../data/balance/capacity-investment-v2.json)
- Grid batteries store wind power when funded. Charging diverts some current supply and loses a share in conversion. Later turns draw from stored energy when generators fall short, within the grid limit. [Grid storage balance values](../data/balance/grid-storage-v1.json)
- Nuclear option.
- Fossil phase-out; stranded assets.
- Costs, jobs, politics.
- Transition speed depends on investment, technology, and policy.

### 2.6 Energy shocks
- Price spikes (oil, gas).
- Supply cuts (war, sanctions, embargo).
- The Green Transition forecasts a late-season wind lull that cuts available wind generation. The grid turns to other generators and imports where available. [Wind lull balance values](../data/balance/wind-lull-v1.json)
- Infrastructure attacks.
- Effects: inflation, recession, protests, geopolitical leverage.

## 3. Resources

### 3.1 Resource categories
- **Energy:** oil, gas, coal, uranium.
- **Minerals:** iron, copper, bauxite, nickel, zinc, gold, silver.
- **Critical minerals:** lithium, cobalt, rare earths, graphite, manganese.
- **Agriculture:** arable land, water, fertilizer, fisheries, forests.
- **Water:** freshwater, groundwater, rivers, desalination.

### 3.2 Reserves & depletion
```
reserves_t+1 = reserves_t - production_t + discoveries_t
production = f(reserves, extractionCapacity, price, technology)
```
- Depletion raises extraction cost.
- New technology/discoveries extend reserves.
- Peak production; decline curves.

### 3.3 Resource rents
```
rent = (price - extractionCost) * production
```
- Rents can be taxed; sovereign wealth funds.
- Dutch disease; corruption; conflict ("resource curse").
- Diversification policy.

### 3.4 Resource nationalism
- Nationalization, royalties, local content requirements.
- Investor backlash, arbitration, sanctions.
- Political popularity vs investment.

### 3.5 Critical minerals & supply chains
- Concentration of production (e.g., rare earths, cobalt).
- Export controls as leverage.
- Recycling, substitution, stockpiles.
- Strategic autonomy.

## 4. Agriculture & Food

### 4.1 Production
```
foodOutput = f(land, water, fertilizer, labor, machinery, technology, weather)
```
- Yields rise with technology, irrigation, inputs.
- Weather shocks: drought, flood, heat, frost.
- Pests and disease.

The Green Transition limits marketable farm output to cultivable area times the seasonal yield. A share of settled construction converts available land for development in the next month, down to the protected area. Grain dryer repairs and cold storage improve the share of the harvest that can go to market. [Cultivable land balance values](../data/balance/cultivable-land-v1.json)

### 4.2 Food security
```
foodSecurity = f(domesticProduction, imports, stocks, affordability, distribution)
```
- Calories per capita; malnutrition; famine risk.
- Import dependence; export bans during crises.
- Food prices and political stability.

Cooperative grain reserves can buy part of a surplus before exports. Stored grain spoils over time, and reserves release grain when farms fall short, before the market fills any remaining gap with imports. [Grain reserve balance values](../data/balance/grain-reserves-v1.json)

The Green Transition reports how much food demand is served by farms, reserve releases, and market imports, how much goes unmet, and what the wage index can buy at food prices. The trade forecast shows those figures before the monthly demand shock, and the metric history attributes settled coverage to each supply source.

### 4.3 Diet transition
- As incomes rise, demand shifts to meat, dairy, processed food.
- Health effects (obesity, heart disease).
- Land and water footprint.

### 4.4 Fisheries & forests
- Renewable resources with depletion thresholds.
- Overfishing, deforestation, biodiversity loss.
- Policy: quotas, protected areas, reforestation.

## 5. Water

- Freshwater availability per capita.
- Agriculture uses ~70%, industry ~20%, domestic ~10%.
- Scarcity, pollution, groundwater depletion.
- Transboundary rivers: cooperation or conflict.
- Desalination: energy-intensive, expensive.
- Water pricing and rights.

The Green Transition tracks a shared agricultural reservoir. Seasonal rainfall recharges it, surplus water spills when it reaches capacity, and farming draws water according to actual output. When available water is low, farm production falls and food imports can fill part of the shortfall. Water meter replacement reduces the water required per unit of agricultural output for the month. [Water balance values](../data/balance/agricultural-water-v1.json)

The grid battery and grain stock charts in Why? trace opening balances, additions, losses, and releases for each settled month. The Lydora Herald reports when either reserve supplies a shortfall and how much remains.

The reservoir chart in Why? traces changes from the opening stock through each settled month. It attributes the stock to recharge, weather anomalies, spill, and farm withdrawals.

Water meter replacement also lowers the water required per unit of farm output in future months. Installed savings wear down gradually, and repeat investment can add capacity up to the balance limit. The drought outlook accounts for those installed savings. [Water efficiency balance values](../data/balance/water-efficiency-v1.json)

## 6. Climate

### 6.1 Emissions
```
emissions = Σ sources (energy, industry, agriculture, land use, waste)
```
- CO2, methane, nitrous oxide, fluorinated gases.
- Per capita and per GDP intensity.
- Historical responsibility vs current emissions.

The Green Transition reports modeled emissions from thermal fuel use, manufacturing, and agriculture. Why? shows each source’s contribution to monthly emissions, emissions per million residents, and emissions per 100 units of domestic output. All three charts use scenario emissions units. [Emissions balance values](../data/balance/emissions-v1.json)

### 6.2 Concentration & temperature
Simplified:
```
ΔT = climateSensitivity * log2(CO2 / CO2_preindustrial) + naturalVariability
```
- Climate sensitivity ~3°C per doubling (range 2–5).
- Lag between emissions and warming.
- Tipping points: ice sheets, permafrost, Amazon, coral.

### 6.3 Impacts
| Impact | Effect |
|---|---|
| Heat | Health, labor productivity, agriculture |
| Drought | Water, food, energy (hydro), migration |
| Flood | Infrastructure, displacement, fiscal cost |
| Storms | Damage, insurance, reconstruction |
| Sea level | Coastal cities, salinization, displacement |
| Ocean acidification | Fisheries, ecosystems |
| Species loss | Ecosystem services, agriculture |

### 6.4 Adaptation
- Infrastructure (dikes, drainage, cooling).
- Crop varieties, irrigation. Drip irrigation grants fund water savings from the following month. The savings combine with water meter upgrades, wear down over time, and reduce projected farm withdrawals. [Water efficiency balance values](../data/balance/water-efficiency-v2.json)
- Early warning, insurance.

The Green Transition's drought outlook projects the next three months under wetter and drier recharge assumptions. It holds current farm demand constant, projects withdrawals at the installed efficiency, and shows how wetter or drier conditions change available hydro capacity. The forecast stops at the campaign handover. [Drought outlook balance values](../data/balance/drought-outlook-v1.json)
- Managed retreat.
- Costs rise with warming.

### 6.5 Mitigation
- Carbon tax, cap-and-trade. The Green Transition's thermal emissions standard caps emissions from domestic fossil generation for one turn. Renewables continue supplying the grid, and utilities may import more power if their domestic output falls. [Emissions standard balance values](../data/balance/emissions-standard-v1.json)
- Renewable subsidies, nuclear.
- Efficiency standards.
- Land use, reforestation.
- International cooperation, climate finance.
- Political economy: losers (fossil workers, consumers) vs winners (green industry).

### 6.6 Climate politics
- Public concern rises with extreme weather.
- Fossil interests resist.
- International pressure and agreements.
- Border carbon adjustments.

## 7. Pollution

- Air pollution: health, productivity, visibility.
- Water pollution: health, fisheries, tourism.
- Soil contamination.
- Plastic waste.
- Noise, light.
- Policy: regulation, pricing, technology.

The Green Transition tracks local air pollution from fuel-fired generation and manufacturing. Some pollution disperses each month and the rest carries over. The pollution present at the start of the month reduces feasible farm and factory output. The Nation dashboard and its metric history show the stock, its sources, and how much disperses. [Air pollution balance values](../data/balance/air-pollution-v1.json)

## 8. Disasters

### 8.1 Types
- Geophysical: earthquake, volcano, tsunami.
- Meteorological: hurricane, tornado, storm, heatwave, cold wave.
- Hydrological: flood, drought, landslide. The Green Transition includes a forecast dry spell from May to August and a recovery in September and October. The anomaly changes reservoir recharge, which can reduce farm output and leave more food demand to imports. The Lydora Herald reports unusual recharge alongside domestic food coverage. [Dry spell balance values](../data/balance/dry-spell-v1.json)
- Biological: pandemic, crop disease, locusts.
- Technological: industrial accident, nuclear.
- Conflict-related.

### 8.2 Probability
```
risk = hazard * exposure * vulnerability
```
- Hazard: natural frequency, climate intensity.
- Exposure: population and assets in harm's way.
- Vulnerability: infrastructure quality, governance, preparedness.

### 8.3 Response
- Early warning, evacuation, emergency services.
- Fiscal cost, international aid.
- Reconstruction; build back better.
- Political consequences: blame, competence, solidarity.

### 8.4 Cascading effects
- Power outage → water → health → economy.
- Supply chain disruption.
- Migration, unrest.

## 9. Environment → Other Systems

| Environmental factor | Economy | Politics | War | Diplomacy |
|---|---|---|---|---|
| Energy prices | Inflation, growth | Approval | Logistics | Leverage |
| Resource rents | Budget, Dutch disease | Corruption, conflict | War goals | Resource diplomacy |
| Food security | Inflation, poverty | Unrest | Manpower | Aid, embargoes |
| Water scarcity | Agriculture, industry | Regional tension | Conflict | Transboundary disputes |
| Climate impacts | Damage, adaptation costs | Protest, migration | Instability | Climate diplomacy |
| Pollution | Health, productivity | Approval | — | Reputation |
| Disasters | Fiscal shock | Blame, solidarity | — | Aid, solidarity |

## 10. Environmental Policy Levers

- Carbon tax / cap-and-trade.
- Renewable subsidies and auctions.
- Nuclear licensing.
- Efficiency standards.
- Fuel economy standards.
- Building codes.
- Public transport.
- Land use and reforestation.
- Water pricing.
- Fishing quotas.
- Protected areas.
- Disaster preparedness.
- Climate adaptation investment.
- International climate finance.
- Border carbon adjustment.

## 11. UI Surfaces

- **Environment dashboard:** emissions, temperature, energy mix, resource depletion, water stress, disaster risk.
- **Energy:** supply/demand, prices, imports, capacity, transition.
- **Resources:** reserves, production, rents, depletion.
- **Food:** production, imports, stocks, prices, security.
- **Climate:** projections, impacts, adaptation, mitigation.
- **Disasters:** risk map, preparedness, response.
- **Map modes:** resources, energy infrastructure, climate risk, water, forests. The Resource map marks cropland, the quarry, and ports in Lydora. When the national outlook shows a possible farm water shortage, cropland highlights the warning and the legend names the month.

## 12. Balance Targets

The power balance sweep ran six strategies across seeds 2025–2056. Emissions and unmet demand are per-campaign averages in scenario units. [Verification run](https://github.com/hassanraza-ai/country_sim/actions/runs/48929255333)

| Strategy | Renewable share | Thermal emissions | Unmet utility demand |
|---|---:|---:|---:|
| Baseline | 60.1% | 6.98 | 0.17 |
| Solar investment | 68.3% | 5.55 | 0.17 |
| Autumn emissions standard | 64.2% | 5.86 | 2.15 |
| Solar and autumn standard | 71.2% | 4.82 | 1.21 |
| Prepared reserves | 59.7% | 7.04 | 0.17 |
| Reserves and autumn standard | 63.1% | 6.12 | 1.51 |

The reserves strategy purchases grain in January and March and charges the grid batteries in July and August. With the autumn emissions standard in effect, it supplied an average of 0.68 units of stored electricity and 0.48 units of grain. The average unmet utility demand fell from 2.15 units with the standard alone to 1.51 units with the reserves prepared. [Verification run](https://github.com/hassanraza-ai/country_sim/actions/runs/48929255333)

Funding Grid maintenance crews in March and July raised average unmet utility demand from 0.17 to 0.98 units across 32 seeds. The program raises demand from the previous month's level, which carries into later turns. The extra grid capacity helps when the network limits dispatch. Generation can still fall short when wind, water, or fuel is scarce. [Balance run](https://github.com/hassanraza-ai/country_sim/actions/runs/48934289960)


| Indicator | Target |
|---|---|
| Energy consumption per capita | 20–300 GJ/year |
| CO2 per capita | 1–20 t/year |
| Renewable share | 5–60% (2025), 20–90% (2050) |
| Resource depletion | 1–5%/year (varies) |
| Water stress | 10–80% |
| Disaster frequency | 0.1–2/year (varies) |
| Climate damage | 0.5–5% GDP by 2050 (varies) |
| Food import dependence | 0–60% |

## 13. Example: A Drought Becomes a Crisis

**Situation:** A middle-income country with 15% agricultural GDP and low water storage.

```
Month 1:
  Rainfall 40% below normal.
  Reservoirs low. Hydro power reduced.
  Crop yields expected -20%.

Month 3:
  Food prices +15%. Rural incomes fall.
  Government imports food; currency depreciates.
  Urban poor protest.

Month 6:
  If no response: famine risk, migration, unrest.
  If response: fiscal cost, but stability.
  Long-term: invest in irrigation, storage, drought-resistant crops.

Month 12:
  Political consequences: rural approval, urban prices, budget deficit.
  International aid or loans.
```

The player's earlier investment in water infrastructure determines the severity.

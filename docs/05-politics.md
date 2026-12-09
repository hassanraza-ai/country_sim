# 05 — Politics

> **Design goal:** Politics is not a popularity bar. It is a machine with constituencies, institutions, incentives, and failure modes. The player should be able to win an election they deserve to win — and lose one they deserve to lose — and understand both.

## 1. Core Concepts

| Concept | Definition | Player impact |
|---|---|---|
| Regime type | Democracy, autocracy, hybrid, theocracy, junta, one-party | Determines how power is won and lost |
| Legitimacy | Belief that the government has the right to rule | Affects compliance, protest, coup risk |
| Approval | Group-level satisfaction with the government | Elections, protests, PC |
| Political capital | Ability to push agenda | Actions per month |
| State capacity | Ability to implement decisions | Policy success, tax collection, war |
| Corruption | Diversion of public resources | Efficiency, legitimacy, investment |
| Institutions | Rules and organizations | Constraints, veto players |
| Interest groups | Organized constituencies | Lobbying, support/opposition |
| Media | Information intermediaries | Opinion, scandals, polarization |

## 2. Regime Types

### 2.1 Democracy
- Competitive elections, multiple parties, civil liberties, rule of law.
- Subtypes: parliamentary, presidential, semi-presidential.
- Player can be voted out; must build coalitions.
- Higher legitimacy, slower decisions, more transparency.

### 2.2 Autocracy
- Power concentrated in a leader, party, military, or monarch.
- Elections may be non-competitive or rigged.
- Player faces coup, succession, and elite faction risks.
- Faster decisions, lower accountability, information problems.

### 2.3 Hybrid
- Elections exist but are unfair; institutions are weak; media is constrained.
- Combines democratic legitimacy with authoritarian tools.
- High instability; can democratize or harden.

### 2.4 Theocracy
- Religious authority legitimizes rule; clergy has formal power.
- Policy constrained by doctrine; religious minorities affected.
- Succession via clerical councils.

### 2.5 Junta
- Military rule; civilian institutions suspended.
- High coup risk from within; legitimacy deficit.
- Can transition to civilian rule.

### 2.6 One-party state
- Single party monopolizes power; internal factions matter.
- Stability depends on elite cohesion and economic performance.
- Reform can trigger collapse.

### 2.7 Monarchy
- Hereditary rule; constitutional or absolute.
- Legitimacy from tradition; modernization pressures.

### 2.8 Transitional
- Post-revolution, post-coup, post-war.
- Constitutional convention, interim government, high uncertainty.

## 3. Institutions

### 3.1 Executive
- **President:** elected separately or by parliament; term limits; decree powers.
- **Prime minister:** responsible to parliament; coalition-dependent.
- **Cabinet:** ministers with portfolios, competence, loyalty, ideology.
- **Civil service:** permanence, capacity, corruption.

### 3.2 Legislature
- Seats, electoral system, chamber structure (unicameral/bicameral).
- Committees, filibuster, quorum, supermajority requirements.
- Party discipline, floor-crossing, whipping.
- Legislative agenda controlled by government or parliament.

### 3.3 Judiciary
- Independence, constitutional review, corruption.
- Courts can strike down policies, protect rights, arbitrate elections.
- Packing courts is possible but costly.

### 3.4 Federalism
- Regions with governors, budgets, police, tax powers.
- Center-region bargaining; secession risk.
- Asymmetric federalism (special autonomy).

### 3.5 Electoral commission
- Independence determines election credibility.
- Rigging, fraud, voter suppression.

### 3.6 Central bank
- Independence affects monetary credibility (see Economy).
- Government pressure can lead to inflation.

### 3.7 Military
- Loyalty, professionalism, budget, doctrine.
- Coup risk; praetorianism.
- War powers.

### 3.8 Media & civil society
- Press freedom, NGOs, unions, religious bodies.
- Repression vs co-optation.

## 4. Ideology

### 4.1 Axes
Parties, voters, and policies are positioned on multiple axes:

| Axis | Range | Meaning |
|---|---|---|
| Economic | -1 (socialist) to +1 (market) | State vs market |
| Social | -1 (progressive) to +1 (traditional) | Culture, rights |
| Nationalism | 0 (cosmopolitan) to 1 (nationalist) | Sovereignty, immigration |
| Environment | 0 (growth-first) to 1 (green) | Climate, regulation |
| Religion | 0 (secular) to 1 (religious) | Role of religion |
| Foreign policy | -1 (dovish) to +1 (hawkish) | Military, alliances |
| Populism | 0 (institutionalist) to 1 (anti-establishment) | Elites, norms |
| Civil liberties | 0 (authoritarian) to 1 (liberal) | Speech, assembly, privacy |

### 4.2 Ideology distance
```
distance(a, b) = sqrt( Σ w_k * (a_k - b_k)^2 )
```
- Weights vary by salience: a voter who cares about religion weights that axis more.

### 4.3 Policy congruence
```
congruence(voter, party) = exp(-distance^2 / (2σ^2))
```

## 5. Parties

### 5.1 Party state
```
Party {
  id, name, abbreviation, color, symbol
  ideology: AxisVector
  salience: AxisWeights
  membership
  funding
  organization (mass, cadre, cartel)
  leadership: Character
  factions: Faction[]
  baseGroups: GroupWeight[]
  platform: PolicyStance[]
  seats
  polling
  reputation (competence, integrity)
  history
}
```

### 5.2 Party types
- **Mass party:** large membership, grassroots, unions/religious base.
- **Cadre party:** elite network, flexible ideology.
- **Cartel party:** state-funded, professional, centrist.
- **Movement party:** protest-driven, anti-establishment.
- **Ethnic/regional party:** represents a specific group.
- **Single-issue party:** environment, pensioners, etc.

### 5.3 Factions
- Each party has 2–4 factions with different ideology and leaders.
- Leadership contests; defections; splits.
- Player can influence if in government or party.

### 5.4 Party system
- Number of effective parties (Laakso–Taagepera):
  ```
  ENP = 1 / Σ s_i^2
  ```
- Two-party, multi-party, dominant-party, fragmented.
- Polarization index.

## 6. Voters & Groups

### 6.1 Group definition
Voters are aggregated into groups by:
- Region (urban/rural, province)
- Age cohort
- Income class
- Education
- Ethnicity / language
- Religion / religiosity
- Occupation (farmer, worker, professional, business, public sector)
- Gender (where relevant)

v1.0 uses 24 groups; Tier A can have 60+.

### 6.2 Group state
```
Group {
  population
  income
  wealth
  unemployment
  education
  health
  grievance
  ideology: AxisVector
  salience: AxisWeights
  turnout
  partyAffinity: Map<Party, float>
  trustInGovernment
  trustInMedia
  protestPropensity
}
```

### 6.3 Group interests
Each group has material interests:
- Farmers: subsidies, food prices, land rights, tariffs.
- Workers: wages, unions, job security, safety net.
- Business: taxes, regulation, infrastructure, trade.
- Professionals: education, services, stability.
- Public sector: pay, pensions, autonomy.
- Pensioners: pensions, healthcare.
- Youth: jobs, education, housing.
- Minorities: rights, representation, security.
- Religious: morality policy, education, family.
- Military: budget, prestige, autonomy.

### 6.4 Grievance
```
grievance_g = w1*(incomeGrowth_g - expectation)
            + w2*(unemployment_g)
            + w3*(inflation_g)
            + w4*(services_g)
            + w5*(discrimination_g)
            + w6*(corruption)
            + w7*(repression)
            + w8*(relativeDeprivation)
```
- Relative deprivation: comparing to other groups and to the past.
- Grievance drives protest, crime, emigration, extremism.

## 7. Approval

### 7.1 Group approval
```
approval_g = σ( β0
  + β1 * ΔrealIncome_g
  + β2 * employment_g
  + β3 * (inflationTarget - inflation_g)
  + β4 * serviceQuality_g
  + β5 * security_g
  - β6 * corruption
  + β7 * ideologyCongruence_g
  + β8 * valence_g
  - β9 * repression_g
  + β10 * rallyEffect
  + ε )
```
- `σ` = logistic, output 0–100.
- `valence` = perceived competence/integrity of government.
- `rallyEffect` = war/disaster boost, decays.

### 7.2 National approval
```
approval = Σ_g weight_g * approval_g
```
- Weight = population × political engagement.
- Disaggregated by region for map display.

### 7.3 Approval dynamics
- Asymmetric: rises slowly, falls fast.
- Scandal: sharp drop among affected groups.
- Economic crisis: broad drop, but blame attribution matters (global vs domestic).
- Polarization: strong supporters and opponents, fewer swing voters.

### 7.4 Approval → PC
See Core Loop: approval affects PC gain, election prospects, and party confidence.

## 8. Elections

### 8.1 Electoral systems
| System | Description | Effects |
|---|---|---|
| FPTP | Single-member districts, plurality | Two-party tendency, strong local ties |
| PR (closed list) | Party lists, proportional | Multi-party, party discipline |
| PR (open list) | Voter preference within lists | Candidate-centered |
| MMP | Mixed member proportional | Hybrid |
| Ranked choice | Instant runoff | Moderate candidates |
| Two-round | Runoff if no majority | Broad coalitions |
| Single transferable vote | Multi-member ranked | Proportional, complex |
| Authoritarian | Managed results | Fraud, turnout manipulation |

### 8.2 Election timing
- Fixed terms or snap elections.
- Coalitions can collapse early.
- Wartime elections, postponements.

### 8.3 Campaign
- Duration: 1–3 months.
- Player actions: rallies, ads, debates, promises, opposition attacks.
- Spending: money, media, volunteers.
- Issues: salience shifts by events.
- Scandals: opposition research, leaks.

### 8.4 Vote choice
For each voter group and party:
```
U_gp = β_econ * economicEvaluation_gp
     + β_ideology * congruence(g, p)
     + β_valence * valence_p
     + β_group * groupAffinity_gp
     + β_campaign * campaign_gp
     + β_incumbency * incumbent_p
     + β_tactical * viability_p
     + ε
```
- Vote share via logit or probit.
- Tactical voting: voters may choose the lesser evil in FPTP.
- Turnout: `turnout_g = base_g + β*competitiveness + β*grievance - β*alienation`.

### 8.5 Seats
- **PR:** D'Hondt or Sainte-Laguë; threshold (e.g., 5%).
- **FPTP:** simulate districts with regional swing and local factors.
- **MMP:** constituency + list seats.
- **Presidential:** two-round or plurality.

### 8.6 Fraud & manipulation
- Autocracies: turnout inflation, vote stealing, gerrymandering, media bias, harassment.
- Detection: observers, exit polls, protests.
- Consequences: legitimacy crisis, sanctions, unrest.

### 8.7 Election night UI
- Results by region, seat chart, coalition calculator.
- Reactions from leaders, media, markets.
- Player can claim victory, concede, or contest.

### 8.8 Harbor Recovery election

Campaigning opens in October with five credits shared across the final three turns. Each turn allows a jobs rally, a budget debate, a public services pledge, or no action. The Vote tab previews how each action shifts support among Lydora’s six voter groups. On election night the governing record, campaign choices, and opposition campaigning determine the three parties’ vote shares. The legislature’s 100 seats are allocated by largest remainder.

Parties with a majority can take office after the player confirms the result. In a hung parliament, the player may accept a viable coalition and its partner’s policy commitment or stand aside. When the opposition can form a majority it takes office. Otherwise the existing government remains in a caretaker role. The January handover closes Harbor Recovery and records who governs and any agreed commitment.

New campaigns use the [versioned election balance](../data/balance/harbor-election-v1.json) under save rules 10. Saves retain campaign decisions, certified results, and the confirmed handover. Older campaigns finish under their original election rules.

## 9. Government Formation

### 9.1 Coalition bargaining
After an election:
- Parties have seats, ideology, and demands.
- Possible coalitions: minimum winning, surplus, grand coalition, minority government.
- Coalition utility:
  ```
  U_p = officePayoff * seatsShare + policyInfluence - ideologyCost * distance
  ```
- Bargaining rounds: policy concessions, cabinet posts, leadership.
- Time limit; if no government, new election or caretaker.

### 9.2 Government stability
```
stability = f(majoritySize, ideologicalDispersion, economicPerformance, scandals, externalShocks)
```
- Low stability → policy delays, snap election, no-confidence.
- Coalition partners can withdraw.

### 9.3 Cabinet formation
- Portfolios allocated by party strength and bargaining.
- Ministers have competence and loyalty; appointment affects policy outcomes.
- Patronage vs merit.

### 9.4 Opposition
- Shadow cabinet, criticism, investigations, alternative budget.
- Can win by-elections, build coalitions, or wait for government failure.

## 10. Legislation & Policy Process

### 10.1 Policy lifecycle
```
Proposal → Cabinet approval → Parliamentary committee → Floor vote
→ Presidential assent / veto → Implementation → Review → Amendment/Repeal
```

### 10.2 Vote model
Each legislator/party votes based on:
```
vote = f(ideologyCongruence, districtInterest, partyDiscipline, lobbying, publicOpinion, sidePayments, threats)
```
- Party discipline: MPs usually follow the party line.
- Rebels: marginal seats, strong local opposition.
- Bribery/patronage: possible in corrupt systems.

### 10.3 Veto players
- President, upper chamber, constitutional court, coalition partners, regions, military.
- More veto players → more gridlock, more stability.

### 10.4 Implementation
```
implementationQuality = stateCapacity * (1 - corruption) * administrativeCapacity / policyComplexity
```
- Poor implementation → policy fails, money wasted, approval drops.
- Delays and partial implementation.

### 10.5 Decrees
- Fast, but legitimacy cost and legal challenge risk.
- Courts may strike down.
- Next government may reverse.

## 11. Corruption

### 11.1 Forms
- Bribery, embezzlement, nepotism, cronyism, procurement fraud, kickbacks, state capture.

### 11.2 Drivers
- Low wages, weak institutions, monopoly power, discretion, lack of transparency, culture, inequality.

### 11.3 Effects
- Lower investment, higher costs, worse services, brain drain, lower tax revenue, legitimacy loss.
- Can grease the wheels at low levels but is corrosive at scale.

### 11.4 Anti-corruption policy
- Transparency, audits, independent courts, whistleblower protection, asset declarations, procurement reform.
- Costs: bureaucratic resistance, elite backlash.
- Results are slow.

### 11.5 Scandals
- Random events tied to corruption level and minister traits.
- Investigation, media coverage, parliamentary inquiry, resignation, prosecution.
- Player choices: cover up (risk), sacrifice minister (approval hit), reform (long-term gain).

## 12. Interest Groups & Lobbying

### 12.1 Groups
- Business associations, unions, farmers, military, clergy, ethnic organizations, NGOs, media owners, oligarchs, professional associations.

### 12.2 Influence
```
influence = resources * access * salience * cohesion
```
- Lobbying: campaign contributions, expert testimony, media, protests, strikes.
- Revolving doors, corruption.

### 12.3 Player interaction
- Meet, negotiate, grant favors, appoint, suppress.
- Each group has a relationship score and demands.

## 13. Media & Information

### 13.1 Outlets
```
Outlet {
  name, type (TV, newspaper, radio, online, social)
  reach, trust, bias (ideology), ownership
  independence, sensationalism
}
```

### 13.2 Media effects
- Agenda-setting: what people think about.
- Framing: how they think about it.
- Bias: favorable coverage of aligned parties.
- Scandals: amplification.
- Propaganda: state media, censorship, troll farms.

### 13.3 Information environment
- Press freedom index.
- Internet penetration, social media usage.
- Misinformation, polarization, echo chambers.
- Media literacy.

### 13.4 Player tools
- Press conferences, interviews, leaks, ads, censorship, state media, internet shutdowns.
- Each has costs and backlash.

## 14. Protests, Repression & Revolution

### 14.1 Protest model
```
protestProbability = f(grievance, mobilizationCapacity, politicalOpportunity, repression, contagion)
```
- Mobilization: unions, students, religious networks, social media.
- Trigger events: price hikes, elections, scandals, crackdowns.
- Size and duration; demands.

### 14.2 Government response
| Option | Effect |
|---|---|
| Concede | Reduces grievance, costs budget/authority |
| Negotiate | Moderate, buys time |
| Ignore | Escalates if grievance persists |
| Police crackdown | Short-term suppression, long-term radicalization |
| Military crackdown | Effective but legitimacy/foreign cost |
| Reform | Addresses root cause, slow |

### 14.3 Revolution
- Threshold: mass mobilization + elite defection + security force reliability.
- If security forces defect, regime falls.
- Outcomes: democratization, new autocracy, civil war, foreign intervention.

## 15. Coups & Civil-Military Relations

### 15.1 Coup risk
```
coupRisk = f(militaryLoyalty, militaryGrievance, regimeLegitimacy, economicCrisis, foreignInfluence, praetorianism)
```
- Military loyalty affected by budget, pay, prestige, purges, ideology, war outcomes.
- Trigger: humiliation, coup attempt, succession crisis.

### 15.2 Coup process
- Conspirators, loyalists, uncertainty.
- Player can preempt (purge, reform, co-opt) or react.
- Outcomes: success, failure, civil war, foreign intervention.

### 15.3 Civil-military balance
- Professionalism vs politicization.
- Military-owned businesses, conscription, veterans.

## 16. Federalism & Secession

### 16.1 Regions
- Governors, regional assemblies, budgets, police, cultural policy.
- Fiscal transfers; unequal development.
- Ethnic/linguistic autonomy.

### 16.2 Secession risk
```
secessionRisk_r = f(identityDistance, economicGrievance, repression, centralWeakness, foreignSupport, history)
```
- Trigger: referendum, crisis, war.
- Outcomes: independence, autonomy, civil war, suppression.

### 16.3 Center-region bargaining
- Tax sharing, infrastructure, language rights, policing.
- Asymmetric deals.

## 17. State Capacity

### 17.1 Dimensions
- Fiscal: tax collection.
- Administrative: policy implementation.
- Coercive: monopoly on violence.
- Legal: contract enforcement.
- Informational: statistics, surveillance.
- Infrastructural: service delivery.

### 17.2 Drivers
- Education, bureaucracy, corruption, legitimacy, war, history, geography.

### 17.3 Effects
- Low capacity: policies fail, taxes leak, wars lose, regions drift.
- Building capacity is slow and expensive.

## 18. Political Events (Examples)

| Event | Trigger | Choices |
|---|---|---|
| Budget crisis | Deficit high, coalition divided | Austerity, tax hike, borrow, IMF |
| Minister scandal | Corruption, media | Fire, defend, cover up |
| Protest wave | Grievance, trigger | Concede, negotiate, crack down |
| Coalition ultimatum | Partner demands | Accept, refuse, replace |
| Court strikes down law | Judicial independence | Comply, pack court, amend |
| General threatens | Military grievance | Purge, promote, negotiate |
| Separatist referendum | Regional grievance | Allow, block, negotiate |
| Election fraud allegation | Close result, observers | Recount, ignore, crackdown |
| Foreign interference | Rival meddling | Expose, retaliate, ignore |
| Succession crisis | Leader incapacitated | Party deal, coup, election |

## 19. UI Surfaces

- **Politics dashboard:** approval by group, government stability, PC, upcoming elections.
- **Parliament view:** seat chart, coalition builder, vote tracker.
- **Party dossier:** ideology, leadership, factions, funding, scandals.
- **Group dossier:** population, income, grievance, approval, demands.
- **Election night:** results map, seat chart, coalition calculator.
- **Legislation:** bill list, committee, vote forecast, lobbying.
- **Media:** outlet list, coverage tone, scandals.
- **Regions:** autonomy, grievances, secession risk.
- **Cabinet:** ministers, competence, loyalty, portfolios.

## 20. Balance Targets

| Metric | Target |
|---|---|
| Incumbent reelection rate (normal economy) | 55–65% |
| Incumbent reelection rate (recession) | 30–40% |
| Coalition formation time | 1–3 months |
| Government duration (parliamentary) | 2–4 years |
| Coup frequency (stable democracy) | < 1% per year |
| Coup frequency (fragile autocracy) | 5–15% per year |
| Protest frequency | 1–3 per year in normal times |
| Policy passage rate (majority government) | 70–85% |
| Policy passage rate (coalition) | 50–70% |
| Voter turnout | 50–85% (democracy) |

## 21. Example: Losing an Election You Should Have Won

**Situation:** You are a center-left government. Economy is growing 3%, unemployment falling. But you raised fuel taxes to fund climate policy.

```
Groups:
  Urban professionals: approval 62 (like climate policy)
  Industrial workers: approval 38 (fuel costs, job fears)
  Farmers: approval 31 (fuel costs, diesel)
  Pensioners: approval 48 (inflation worries)
  Youth: approval 58 (climate)

Campaign:
  Opposition campaigns on "cost of living" in industrial and rural districts.
  You campaign on "green jobs" in cities.
  Turnout: rural high (anger), urban moderate (complacency).

Result:
  You lose 40 rural/industrial seats.
  Coalition partner loses 8 seats.
  Opposition forms government with farmers' party.

Why? panel:
  - Fuel tax: -6 approval among workers, -9 among farmers
  - Strong economy: +4 among professionals, +2 among pensioners
  - Complacency: -3 turnout among youth
  - Opposition targeting: -2 in contested districts
```

The player saw the warning signs in group approval for months. The loss is explicable and fair.

# 06 — Society & Culture

> **Design goal:** Society is not a set of modifiers. It is the substrate that makes the economy, politics, and war behave differently in different countries. Culture is a slow variable that changes what is possible.

## 1. Why Society Is a System

Most country games treat population as a number and culture as flavor. SOVEREIGN treats them as **stateful systems with feedback**:

- Demographics determine labor supply, fiscal pressure, and military manpower.
- Education determines productivity, innovation, and political engagement.
- Health determines output, military fitness, and happiness.
- Ethnic and religious composition determine social cohesion, conflict risk, and foreign policy.
- Culture determines trust, compliance, entrepreneurship, fertility, protest thresholds, and military morale.
- Migration changes all of the above.

The player can invest in society, but change is slow and path-dependent.

## 2. Demography

### 2.1 Population structure
Track cohorts by:
- Age: 0–14, 15–24, 25–54, 55–64, 65–74, 75+
- Sex
- Region (province)
- Urban/rural
- Education
- Income class
- Ethnicity / language
- Religion

Tier A: full cross-product (sampled). Tier B/C: aggregate cohorts.

### 2.2 Fertility
```
TFR = f(development, femaleEducation, urbanization, childMortality, culture, religion, policy, housing, uncertainty)
```
- Demographic transition: fertility falls with income, education, and child survival.
- Pronatalist policy: cash benefits, childcare, housing, tax incentives. Small, delayed effects.
- Culture and religion shift the curve.
- Unintended: economic crisis can reduce fertility short-term.

### 2.3 Mortality
```
mortalityRate(age, sex) = base(age, sex) * (1 + riskFactors - healthcareQuality)
```
- Risk factors: smoking, obesity, alcohol, pollution, violence, accidents.
- Healthcare quality: spending, doctors, hospitals, access, technology.
- Life expectancy = integrated survival.
- Crises: war, famine, pandemic, natural disaster.

### 2.4 Migration
- Internal: rural → urban, lagging → leading regions.
- International:
  ```
  flow_ij = f(wageGap, employmentGap, safety, freedom, diaspora, visaPolicy, distance, language)
  ```
- Refugees: conflict, persecution, disaster; sudden inflows.
- Brain drain: skilled emigration; remittances; diaspora networks.
- Return migration: after crises or development.

### 2.5 Urbanization
- Share urban; city growth; slums; infrastructure strain.
- Urbanization raises productivity and fertility decline, but can create unrest.

### 2.6 Households
- Size, formation, housing, debt, care burden.
- Aging → dependency ratio → fiscal pressure.

### 2.7 Demographic dividend
- Youth bulge → labor supply, growth, but also unrest if jobs are scarce.
- Aging → savings, lower growth, pension/health costs.

## 3. Social Classes & Inequality

### 3.1 Classes
| Class | Income share | Characteristics |
|---|---|---|
| Poor | Bottom 20% | Informal work, subsistence, vulnerable |
| Lower-middle | 20–40% | Manual labor, small farmers, low services |
| Middle | 40–60% | Formal workers, small business, professionals |
| Upper-middle | 60–80% | Managers, professionals, medium business |
| Rich | Top 10–20% | Capital owners, executives, oligarchs |

### 3.2 Class interests
- Poor: transfers, food prices, health, housing.
- Lower-middle: jobs, wages, safety.
- Middle: taxes, services, education, property.
- Upper-middle: stability, low taxes, opportunity.
- Rich: property rights, low taxes, influence, capital mobility.

### 3.3 Social mobility
- Education, health, geography, networks, discrimination.
- Low mobility → class resentment, populism, instability.

### 3.4 Inequality effects
- High inequality → lower trust, higher crime, worse health, political polarization, lower growth (at extremes).
- Moderate inequality can motivate investment.

## 4. Ethnicity, Language & Religion

### 4.1 Groups
Each country has:
- Ethnic groups with population share, regional concentration, language, religion, historical grievances.
- Linguistic groups with official status, education rights, media.
- Religious groups with adherence, religiosity, institutions, sects.

### 4.2 Salience
- Ethnic/religious identity becomes politically salient when:
  - Groups are concentrated geographically.
  - There is economic or political discrimination.
  - Elites mobilize identity.
  - External kin states intervene.
- Salience is a state variable, not a constant.

### 4.3 Integration models
| Model | Description | Effects |
|---|---|---|
| Assimilation | Minority adopts majority culture | Cohesion but resentment |
| Multiculturalism | Groups retain distinct identity | Tolerance but fragmentation |
| Civic nationalism | Shared citizenship, thin identity | Inclusive but weak |
| Segregation | Groups separate | Conflict risk |
| Consociationalism | Power-sharing among groups | Stability but rigidity |

### 4.4 Discrimination
- Labor market, housing, policing, education, politics.
- Reduces human capital, increases grievance, drives conflict.

### 4.5 Religion
- Adherence, religiosity, institutions (churches, mosques, temples), clergy influence.
- Policy domains: education, family, bioethics, gender, blasphemy, religious courts.
- Sectarian tension; extremism; foreign religious influence.

### 4.6 Language
- Official languages, minority languages, education, media.
- Language policy can integrate or divide.
- English as a global lingua franca affects trade, education, soft power.

## 5. Education

### 5.1 Pipeline
```
primary enrollment → secondary enrollment → tertiary enrollment
→ graduates → skills → productivity, innovation, politics
```

### 5.2 Quality
```
educationQuality = f(spendingPerStudent, teacherQuality, curriculum, infrastructure, autonomy, accountability)
```
- Years of schooling ≠ learning. Track both.
- PISA-like scores affect TFP and innovation.

### 5.3 Effects
- Higher productivity and TFP growth.
- Lower fertility, better health.
- More political participation, but also more demands.
- Brain drain risk.

### 5.4 Policy
- Free education, compulsory schooling, teacher pay, curriculum reform, vocational training, scholarships, student loans.
- Costs are long-term; benefits are delayed.

## 6. Health

### 6.1 Health system
- Spending, coverage, doctors, nurses, beds, medicines, infrastructure.
- Public vs private; insurance; out-of-pocket costs.
- Quality and access.

### 6.2 Health outcomes
- Life expectancy, infant mortality, maternal mortality.
- Chronic disease, mental health, disability.
- Risk factors: smoking, obesity, alcohol, pollution, violence.

### 6.3 Epidemics
SIR-style model:
```
S' = -β * S * I / N
I' = β * S * I / N - γ * I
R' = γ * I
```
- `β` = transmission rate (behavior, density, policy).
- `γ` = recovery rate.
- Healthcare capacity affects mortality.
- Policy: lockdowns, masks, vaccines, travel restrictions; economic and political costs.

### 6.4 Health shocks
- Pandemic, famine, pollution crisis, war casualties.
- Fiscal cost, labor loss, public anger.

## 7. Culture

### 7.1 Cultural dimensions
Use original, game-defined axes inspired by cross-cultural research (not copied proprietary indices):

| Axis | Low | High | Effects |
|---|---|---|---|
| Individualism | Collective | Individual | Entrepreneurship, welfare preferences |
| Power distance | Egalitarian | Hierarchical | Corruption tolerance, obedience |
| Uncertainty avoidance | Tolerant | Rule-bound | Regulation, innovation |
| Long-term orientation | Present-focused | Future-focused | Savings, investment, climate policy |
| Masculinity | Cooperative | Competitive | Gender roles, work culture |
| Indulgence | Restrained | Indulgent | Consumption, fertility, leisure |
| Trust | Distrustful | Trusting | Cooperation, corruption, institutions |
| Religiosity | Secular | Devout | Family, education, bioethics |
| Traditionalism | Progressive | Traditional | Social policy, change resistance |
| Environmental values | Growth-first | Green | Climate policy support |
| National pride | Cosmopolitan | Patriotic | Military morale, immigration |
| Gender egalitarianism | Traditional | Egalitarian | Female labor force, fertility |

### 7.2 Culture is slow
- Changes over decades, not months.
- Generational replacement: young cohorts carry new values.
- Shocks (war, revolution, crisis) can accelerate change.
- Policy can nudge (education, media, law), but backlash is possible.

### 7.3 Cultural effects
- **Trust** → lower transaction costs, higher investment, less corruption.
- **Individualism** → entrepreneurship, weaker family safety nets.
- **Power distance** → acceptance of hierarchy, corruption, authoritarian stability.
- **Long-term orientation** → savings, infrastructure, climate policy.
- **Religiosity** → fertility, education gender gaps, policy constraints.
- **National pride** → military morale, willingness to sacrifice, immigration attitudes.
- **Gender egalitarianism** → female labor participation, fertility, growth.

### 7.4 Cultural production
- Arts funding, creative industries, film, music, literature, cuisine, fashion, design, games.
- Cultural exports generate soft power and tourism.
- Language promotion (institutes, scholarships, media).
- Heritage preservation.

### 7.5 National identity
- Shared symbols, holidays, history, myths, language, religion.
- Inclusive vs exclusive identity.
- Immigration and multiculturalism debates.
- Sports and international competitions as identity rituals.

### 7.6 Soft power
```
softPower = f(culturalExports, valuesAttractiveness, aid, diaspora, education, media, success)
```
- Attracts allies, tourists, students, investment.
- Contrasts with hard power.
- Can be damaged by repression, war, scandals.

## 8. Media & Information Society

### 8.1 Media landscape
- TV, radio, print, online, social media.
- Reach, trust, bias, ownership, independence.
- State vs private vs community.

### 8.2 Information effects
- Agenda-setting, framing, persuasion.
- Polarization, echo chambers, misinformation.
- Media literacy.

### 8.3 Internet & digital society
- Penetration, speed, cost, censorship.
- Social media mobilization.
- Digital economy, e-government, surveillance.
- Cyber culture.

## 9. Crime & Justice

### 9.1 Crime
```
crimeRate = f(inequality, youthBulge, unemployment, policing, deterrence, drugs, guns, socialTrust, opportunity)
```
- Property crime, violent crime, organized crime, white-collar crime.
- Victims, fear, economic cost.

### 9.2 Policing
- Size, training, legitimacy, corruption, brutality.
- Community policing vs militarized policing.
- Trust in police affects reporting and cooperation.

### 9.3 Prisons
- Incarceration rate, conditions, recidivism.
- Overcrowding, human rights, cost.

### 9.4 Organized crime
- Drug trade, trafficking, extortion, money laundering.
- Corruption links; violence; state capture.
- Policy: legalization, enforcement, development.

### 9.5 Justice system
- Courts, access, speed, fairness, corruption.
- Rule of law affects investment and rights.

## 10. Welfare & Social Protection

### 10.1 Programs
- Pensions, unemployment insurance, health insurance, family benefits, housing, food assistance, disability.
- Universal vs targeted.
- Generosity, coverage, conditionality.

### 10.2 Effects
- Reduces poverty and inequality.
- Stabilizes demand (automatic stabilizers).
- Fiscal cost; work incentives; dependency debates.

### 10.3 Poverty traps
- Low education, poor health, geography, conflict, discrimination.
- Policy can break traps with coordinated investment.

## 11. Gender & Family

- Female labor participation, education, political representation.
- Gender wage gap; unpaid care; legal rights.
- Fertility, marriage, divorce, household structure.
- Policy: childcare, parental leave, quotas, anti-discrimination, abortion laws.
- Cultural change is slow; policy can lead or lag.

## 12. Civil Society & Social Capital

- Unions, NGOs, religious congregations, professional associations, sports clubs, community groups.
- Social capital: trust, networks, norms.
- Civil society can mobilize for reform or protest; can be co-opted or repressed.
- Authoritarian states: controlled civil society, GONGOs.

## 13. Social Movements & Protest

### 13.1 Mobilization
```
mobilization = f(grievance, resources, networks, framing, politicalOpportunity, repression, contagion)
```
- Trigger events: price hikes, elections, scandals, crackdowns, disasters.
- Leaders, demands, tactics (strikes, marches, occupations, boycotts).

### 13.2 Government response
- Concede, negotiate, ignore, divide, repress, reform.
- Each has costs and feedback.

### 13.3 Radicalization
- Repression + grievance + identity → radicalization.
- Feeds terrorism, insurgency, extremism.

## 14. Diaspora & Remittances

- Diaspora size, skills, wealth, connections.
- Remittances: stable foreign exchange, household income, but dependency.
- Diaspora lobbying, investment, knowledge transfer.
- Brain drain vs brain gain.

## 15. Social Cohesion

### 15.1 Cohesion index
```
cohesion = f(trust, inequality, ethnicFractionalization, polarization, sharedIdentity, institutions)
```
- Low cohesion → instability, weak public goods, conflict.
- High cohesion → resilience, compliance, growth.

### 15.2 Polarization
- Ideological, ethnic, religious, regional.
- Affects elections, protests, media, policy compromise.

## 16. Society → Other Systems

| Society variable | Economy | Politics | War | Diplomacy |
|---|---|---|---|---|
| Education | TFP, innovation | Participation, ideology | Military tech | Soft power |
| Health | Labor supply, productivity | Approval | Manpower fitness | Aid, reputation |
| Demographics | Labor, savings, pensions | Turnout, coalitions | Manpower | Migration pressure |
| Ethnicity | Discrimination, conflict | Coalition, secession | Civil war, insurgency | Kin-state ties |
| Religion | Consumption, fertility | Voting, policy | Morale, extremism | Religious diplomacy |
| Culture | Trust, entrepreneurship | Policy support | Morale, discipline | Soft power, affinity |
| Inequality | Demand, growth | Polarization, unrest | Recruitment | Reputation |
| Media | Consumer confidence | Opinion, scandals | Propaganda | Information warfare |
| Crime | Investment, tourism | Approval, security | Insurgency | Transnational crime |

## 17. UI Surfaces

- **Society dashboard:** population pyramid, HDI, Gini, poverty, literacy, life expectancy.
- **Groups:** list of groups with size, income, grievance, approval, demands.
- **Culture:** values radar, cultural exports, soft power, language, religion.
- **Education:** enrollment, quality, skills, brain drain.
- **Health:** outcomes, spending, capacity, epidemics.
- **Media:** outlets, trust, polarization, censorship.
- **Crime:** rates, prisons, organized crime.
- **Migration:** flows, refugees, diaspora, remittances.
- **Regions:** demographics, identity, grievances.

## 18. Balance Targets

| Indicator | Target range |
|---|---|
| Fertility | 1.2–6.0 (development-dependent) |
| Life expectancy | 50–85 |
| Literacy | 40–100% |
| Urbanization | 20–90% |
| Gini | 25–60 |
| Poverty ($6.85) | 1–80% |
| Female labor participation | 20–70% |
| Social trust | 10–80% |
| Ethnic fractionalization | 0–0.9 |
| Protest frequency | 0–5/year (normal) |
| Crime victimization | 1–20%/year |
| Media trust | 10–70% |

## 19. Example: A Youth Bulge Turns Political

**Situation:** A lower-middle-income country has 35% of population aged 15–24, high unemployment, and an authoritarian government.

```
Year 1:
  Youth unemployment 28%
  Education quality low
  Social media penetration rising
  Grievance among youth high

Year 3:
  A police killing goes viral
  Protests spread from capital to secondary cities
  Government cracks down
  International condemnation
  Tourism drops, FDI pauses

Year 4:
  Either:
    (a) Government concessions + jobs program → gradual de-escalation
    (b) Continued repression → radicalization, emigration, insurgency risk
```

The player's choices in year 1 (education, jobs, policing) shape the crisis in year 3.

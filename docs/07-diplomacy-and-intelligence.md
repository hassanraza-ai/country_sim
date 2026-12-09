# 07 — Diplomacy & Intelligence

> **Design goal:** The world is not a menu of "improve relations" buttons. It is a web of interests, memories, and leverage. Diplomacy is the art of getting what you want without paying the full price — and intelligence is knowing what the price really is.

## 1. Core Concepts

| Concept | Definition | Range |
|---|---|---|
| Relation | Overall bilateral warmth | -100 to +100 |
| Trust | Belief that promises will be kept | 0 to 100 |
| Fear | Perceived threat from the other | 0 to 100 |
| Respect | Perceived competence and resolve | 0 to 100 |
| Interdependence | Economic/security entanglement | 0 to 100 |
| Ideological affinity | Similarity of values | 0 to 100 |
| Grievance | Unresolved historical wrongs | 0 to 100 |
| Leverage | Ability to impose costs | 0 to 100 |

### 1.1 Relation dynamics
```
Δrelation = f(sharedInterests, ideologicalAffinity, trade, aid, securityCooperation,
              historicalMemory, domesticPolitics, incidents, sanctions, war)
```
- Relations drift toward a baseline determined by structure (allies vs rivals).
- Actions move relations; memory decays slowly.
- A single incident can undo years of goodwill.

### 1.2 Relation states
| Score | State | Behavior |
|---|---|---|
| +75 to +100 | Ally | Defense cooperation, intelligence sharing |
| +40 to +75 | Friend | Trade, cultural ties, coordination |
| +10 to +40 | Partner | Normal relations, selective cooperation |
| -10 to +10 | Neutral | Transactional |
| -40 to -10 | Rival | Competition, espionage, sanctions |
| -75 to -40 | Adversary | Hostility, proxy conflict |
| -100 to -75 | Enemy | War likely |

## 2. Diplomatic Actions

### 2.1 Bilateral
| Action | Cost | Effect |
|---|---|---|
| State visit | PC, time | +relation, +trust, public signal |
| Summit | PC, prestige | +relation, possible breakthrough |
| Condemnation | Reputation | -relation, domestic approval |
| Apology | Prestige | +relation, domestic backlash |
| Ultimatum | Reputation | -relation, coercion |
| Sanctions | Trade | -relation, economic pressure |
| Aid | Budget | +relation, +influence, corruption risk |
| Arms sale | Reputation | +relation, +leverage, escalation risk |
| Military exercise | Budget | +deterrence, -relation with rivals |
| Intelligence sharing | Secrets | +trust, risk of leak |
| Cultural exchange | Budget | +soft power, +relation |
| Visa liberalization | Migration | +relation, domestic politics |
| Extradition treaty | Legal | +cooperation, sovereignty cost |

### 2.2 Multilateral
- Votes in international organizations.
- Peacekeeping contributions.
- Climate commitments.
- Trade negotiations.
- Sanctions coalitions.
- Mediation of disputes.

### 2.3 Public vs private diplomacy
- Public: signals, domestic audience, prestige.
- Private: concessions, face-saving, back channels.
- Leaks can undermine both.

## 3. Treaties & Agreements

### 3.1 Types
| Treaty | Obligations | Benefits | Costs |
|---|---|---|---|
| Non-aggression | No war | Security | Restricts options |
| Defense pact | Defend ally | Deterrence | Entrapment risk |
| Alliance | Coordinate defense/foreign policy | Collective security | Autonomy cost |
| Trade agreement | Tariff cuts, rules | Market access | Domestic producer losses |
| Customs union | Common external tariff | Integration | Sovereignty |
| Investment treaty | Protect investors | FDI | Policy constraints |
| Double taxation | Tax coordination | Investment | Revenue |
| Extradition | Legal cooperation | Justice | Sovereignty |
| Arms control | Limits on weapons | Stability | Deterrence |
| Climate accord | Emissions targets | Reputation, planet | Economic cost |
| Cultural agreement | Exchange | Soft power | Small |
| Visa-free travel | Mobility | Tourism, diaspora | Security, migration |
| Status of forces | Military basing | Security | Sovereignty, backlash |
| Peace treaty | End war, terms | Peace | Reparations, territory |

### 3.2 Treaty lifecycle
```
Negotiation → Signature → Ratification (legislature) → Implementation → Review → Withdrawal/Expiry
```
- Ratification can fail (domestic politics).
- Withdrawal costs reputation and trust.
- Treaties can be renegotiated.

### 3.3 Compliance
```
compliance = f(interest, enforcement, reputation, domestic politics, monitoring)
```
- Cheating yields short-term gains, long-term reputation loss.
- Enforcement by institutions or powerful states.

## 4. International Organizations

### 4.1 Types
- **Global:** UN-like (security council, general assembly), WTO-like, IMF-like, World Bank-like, WHO-like, IAEA-like.
- **Regional:** EU-like, AU-like, ASEAN-like, Mercosur-like, GCC-like.
- **Security:** NATO-like, CSTO-like, bilateral alliances.
- **Functional:** OPEC-like, climate, fisheries, aviation.

### 4.2 Membership
- Benefits: market access, financing, security guarantees, technical assistance, legitimacy.
- Costs: dues, policy constraints, sovereignty, obligations.
- Voting power: weighted by GDP/contributions or one-state-one-vote.
- Leadership positions: agenda-setting.

### 4.3 Security council
- Permanent members with veto.
- Resolutions: sanctions, peacekeeping, authorization of force.
- Vetoes create gridlock; reform proposals.

### 4.4 Voting model
```
vote = f(interest, alliance pressure, aid, ideology, domestic politics, bribes/threats)
```
- Player can lobby, trade favors, threaten.

### 4.5 Harbor Recovery diplomacy

The Foreign tab queues one monthly order for Northshore or Eastmark. State visits build trust, summits open talks and propose agreements, sanctions restrict both directions of trade for two turns, aid trades budget resources for goodwill, and cultural exchanges support domestic demand.

Summits preview each partner’s relation and trust requirements. A signed agreement takes effect the following turn. Bilateral agreements last four turns, and binding commitments prevent sanctions against a signatory for their duration.

| Agreement | Participants | Effect |
|---|---|---|
| Trade agreement | Either partner | Raises the partner’s export orders and reduces tariffs on its imports. |
| Cultural agreement | Either partner | Funds exchanges that support demand and build trust each month. |
| Non-aggression pact | Eastmark | Provides a monitored settlement for West Ridge while the pact is in force. |
| Harbor Ports Forum | Northshore and Eastmark | Membership reduces freight markups with both partners in exchange for monthly dues. |

The [versioned diplomacy rules](../data/balance/harbor-diplomacy-v1.json) define opening relationships, action costs, and agreement effects. Save rules 11 preserve pending orders, signed agreements, sanctions, and the last dispatch. Diplomacy feeds into trade, the West Ridge settlement, the budget, and the Why? panel. Older saves keep their original rules.

## 5. Alliances & Security Architecture

### 5.1 Alliance formation
```
allianceValue = f(sharedThreat, ideologicalAffinity, trade, history, reliability)
```
- Balancing vs bandwagoning.
- Alliance credibility: will the patron defend the client?
- Free-riding; burden-sharing.

### 5.2 Alliance management
- Exercises, basing, intelligence sharing, standardization.
- Disputes over burden-sharing, strategy, and values.
- Defection risk when interests diverge.

### 5.3 Neutrality & non-alignment
- Avoid entanglement; hedge between blocs.
- Can be profitable (trade with both) or dangerous (no protector).

### 5.4 Security dilemmas
- One state's defensive buildup looks offensive to neighbors.
- Arms races, mistrust, inadvertent escalation.

## 6. Economic Statecraft

### 6.1 Sanctions (see Trade doc)
- Smart vs comprehensive.
- Multilateral vs unilateral.
- Secondary sanctions.
- Effectiveness and costs.

### 6.2 Aid
```
aidEffectiveness = f(governance, absorption capacity, conditionality, alignment, corruption)
```
- Bilateral vs multilateral.
- Tied aid, technical assistance, budget support.
- Can buy influence, but resentment and dependency.

### 6.3 Debt diplomacy
- Lending to vulnerable states; restructuring; asset seizure.
- Influence over policy.

### 6.4 Investment screening
- Block foreign acquisitions of strategic assets.
- Reciprocity, national security.

### 6.5 Export controls & tech denial
- Semiconductors, weapons, dual-use.
- Alliance coordination.

## 7. Soft Power & Public Diplomacy

### 7.1 Sources
- Culture (film, music, food, fashion, sport)
- Values (democracy, human rights, freedom)
- Policies (aid, climate, immigration)
- Success (economy, technology, education)
- Diaspora and language
- Media reach

### 7.2 Soft power index
```
softPower = w1*culturalExports + w2*valuesAttractiveness + w3*aid
          + w4*educationExports + w5*mediaReach + w6*diaspora
          + w7*reputation - w8*repression - w9*warCrimes
```

### 7.3 Effects
- Attracts allies, tourists, students, investment.
- Increases influence in international organizations.
- Makes sanctions easier to build.
- Can be eroded by hypocrisy and scandals.

### 7.4 Public diplomacy tools
- Cultural centers, scholarships, language programs.
- International broadcasting.
- Exchange programs.
- Social media campaigns.
- Diaspora engagement.

## 8. Intelligence

### 8.1 Agencies
- Foreign intelligence (CIA/MI6-like).
- Domestic security (FBI/MI5-like).
- Military intelligence.
- Signals intelligence.
- Counterintelligence.

### 8.2 Intelligence capabilities
```
capability = f(budget, personnel, technology, allies, experience, legality)
```
- Human intelligence (HUMINT): agents, networks.
- Signals (SIGINT): communications, cyber.
- Imagery (IMINT): satellites, drones.
- Open source (OSINT): media, data.
- Analysis quality.

### 8.3 Intelligence operations
| Operation | Effect | Risk |
|---|---|---|
| Espionage | Steal secrets, tech, plans | Exposure, diplomatic crisis |
| Sabotage | Damage infrastructure, economy | Exposure, retaliation |
| Cyber attack | Disrupt, steal, influence | Attribution, escalation |
| Assassination | Remove leader | Massive backlash, taboo |
| Coups | Change regime | Exposure, civil war, blowback |
| Influence operations | Shape opinion, elections | Exposure, legitimacy damage |
| Support rebels | Proxy war | Escalation, blowback |
| Arms smuggling | Support allies | Exposure |
| Disinformation | Confuse, divide | Backfire, trust loss |
| Economic espionage | Steal technology | Trade tensions |

### 8.4 Counterintelligence
- Detect and neutralize foreign operations.
- Double agents, surveillance, vetting.
- Too much security → paranoia, inefficiency.

### 8.5 Fog of war
- The player does not see other countries' true stats.
- Intelligence estimates have uncertainty ranges.
- Better intelligence → narrower ranges, more warning.
- Misinformation can poison estimates.

### 8.6 Exposure & consequences
- Operations can be exposed by media, defectors, or foreign counterintelligence.
- Exposure → diplomatic crisis, sanctions, domestic scandal, loss of trust.
- Plausible deniability depends on tradecraft and regime type.

## 9. Covert Action & Proxy Warfare

- Support insurgents, rebels, coups, or political parties.
- Arms, money, training, intelligence.
- Proxy wars: local actors fight, patrons supply.
- Blowback: proxies can turn against patrons; radicalization; refugees.
- Legal/ethical costs: international law, domestic oversight.

## 10. Crisis Diplomacy & Escalation

### 10.1 Escalation ladder
```
1. Diplomatic protest
2. Summon ambassador
3. Public condemnation
4. Economic measures (tariffs, sanctions)
5. Military mobilization
6. Border incident / skirmish
7. Limited strikes
8. Full war
9. Nuclear threat
10. Nuclear exchange
```

### 10.2 Crisis dynamics
- Each side chooses escalate, hold, or de-escalate.
- Misperception, pressure, domestic politics.
- Back channels and face-saving exits.
- Third-party mediation.

### 10.3 Deterrence
```
deterrence = capability * credibility * communication
```
- Capability: military strength.
- Credibility: willingness to act (reputation, interests).
- Communication: signals, red lines.

### 10.4 Compellence vs deterrence
- Deterrence: prevent an action.
- Compellence: force an action.
- Compellence is harder and riskier.

## 11. Recognition, Secession & Territory

- Recognition of states and governments.
- Separatist movements; support or oppose.
- Annexation; referendums; territorial disputes.
- International law and norms; sanctions for violations.
- Peaceful vs forceful unification.

## 12. Foreign Policy AI

### 12.1 AI goals
- Security, prosperity, ideology, prestige, revenge, survival.

### 12.2 AI decision model
```
utility(action) = Σ goalWeight * expectedContribution
                - risk * riskAversion
                + personalityBias
                + relationshipBias
                + alliancePressure
                + domesticPolitics
```
- Actions: improve relations, sanction, aid, ally, spy, mobilize, attack.
- Noise and imperfect information create surprises.

### 12.3 AI memory
- Remembers broken treaties, aid, insults, wars.
- Grudges decay slowly; trust rebuilds slowly.
- Reputation affects future interactions.

### 12.4 AI coordination
- Allies coordinate sanctions, votes, and defense.
- Rivals compete for influence.
- Great powers manage spheres of influence.

## 13. Diplomatic UI

### 13.1 World map
- Relations color mode (ally green, rival red).
- Alliance blocs.
- Trade routes.
- Military deployments.
- Flashpoints.

### 13.2 Country dossier
- Government, leader, ideology.
- Relations, trust, fear, respect.
- Treaties, alliances, disputes.
- Trade, aid, sanctions.
- Military strength estimate.
- Intelligence assessment (with uncertainty).

### 13.3 Diplomatic channel
- Messages from foreign leaders, with tone and demands.
- Options: accept, negotiate, reject, escalate.
- Advisors warn of consequences.

### 13.4 Treaty negotiation
- Terms, concessions, ratification forecast.
- Domestic opposition, foreign demands.

### 13.5 Crisis screen
- Timeline, escalation ladder, options, risks.
- Back channels, mediation, military readiness.

## 14. Example: A Border Incident Escalates

**Situation:** A disputed border. A patrol is ambushed; both sides blame each other.

```
Day 1:
  Incident. Casualties. Public outrage.
  Options: investigate, condemn, mobilize, retaliate.

Day 3:
  Rival mobilizes. Allies urge restraint.
  Domestic hawks demand action.

Day 7:
  If you mobilize: rival mobilizes more; escalation.
  If you propose talks: domestic approval -3, but de-escalation possible.
  If you strike: war begins; international reaction.

Day 30:
  Outcomes depend on military balance, alliances, economy, and whether
  either side offers a face-saving exit.
```

The player's intelligence estimate (uncertain) affects whether they think the rival is bluffing.

## 15. Balance Targets

| Metric | Target |
|---|---|
| Alliance formation rate | 1–3 per year globally |
| War frequency | 1–3 active wars globally at any time |
| Sanctions episodes | 2–5 per year globally |
| Coup attempts | 1–3 per year globally |
| Diplomatic incidents | 2–5 per month for player |
| Intelligence operation exposure | 5–15% per operation |
| Treaty ratification failure | 10–25% |
| Soft power volatility | Slow, ±1–3 per year |

## 16. Design Rules

1. **No free lunches.** Every diplomatic gain costs something: money, prestige, sovereignty, domestic support, or future leverage.
2. **Reputation matters.** Breaking treaties, attacking allies, and lying have long-term costs.
3. **Information is power.** Intelligence reduces uncertainty but can be wrong.
4. **The world reacts.** AI countries have interests and memories; they do not wait to be acted upon.
5. **War is the continuation of politics.** Diplomacy and war share the same goals; the player should always see the diplomatic off-ramp.

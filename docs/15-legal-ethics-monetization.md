# 15 — Legal, Ethics & Monetization

> **Design goal:** Ship a game that is honest, respectful, legally clean, and profitable without exploiting players or real people.

## 1. Data Licensing

### 1.1 Principles
- Every dataset has a license; we comply with it.
- Attribute sources in-game and in `SOURCES.md`.
- Prefer open licenses (CC BY, CC0, public domain).
- Avoid proprietary indices unless licensed.
- When in doubt, derive or approximate.

### 1.2 Source checklist
| Source | License | Attribution | Commercial use | Notes |
|---|---|---|---|---|
| World Bank Open Data | CC BY 4.0 | Yes | Yes | Attribute |
| UN Comtrade | Custom | Yes | Check terms | Bulk data may require attribution |
| IMF WEO/GFS | Custom | Yes | Check terms | Attribute |
| SIPRI | Custom | Yes | Check | Military data |
| V-Dem | CC BY-SA? | Yes | Check | Share-alike implications |
| Freedom House | Custom | Yes | Check | Index use |
| Natural Earth | Public domain | No | Yes | Safe |
| USGS | Public domain | No | Yes | Safe |
| WHO | CC BY-NC-SA? | Yes | Check | Some non-commercial |
| Hofstede | Copyright | Permission | No | Do not copy; derive axes |
| Correlates of War | Custom | Yes | Check | Academic use |
| UCDP | CC BY? | Yes | Check | Conflict data |

**Action:** Legal review of every source before shipping. Maintain a license matrix. If a source is non-commercial, do not use it in a paid game.

### 1.3 Derived data
- If we compute our own index from multiple sources, document the methodology.
- Avoid presenting derived indices as official.
- Allow mods to replace data.

### 1.4 User-generated content
- Mods are user's responsibility; include a mod disclaimer.
- No marketplace at launch.
- DMCA process if needed.

## 2. Real-World Sensitivity

### 2.1 Fictional leaders
- No real living politicians as characters.
- Real country names, borders, and statistics are used for authenticity.
- Fictional leaders avoid defamation, harassment, and election interference.
- Historical figures (deceased) may be referenced carefully; avoid glorification of atrocities.

### 2.2 Contested territories
- Use a neutral, de facto map for gameplay.
- Include a disclaimer: "Borders are for gameplay, not a political statement."
- Allow players/mods to adjust.
- Avoid scenarios that simulate ongoing atrocities.

### 2.3 Content warnings
- War, terrorism, genocide, torture, sexual violence (abstracted), drugs, corruption.
- Toggle for sensitive content.
- Skip option for disturbing events.
- Age rating (PEGI 12/16, ESRB T).

### 2.4 Representation
- Avoid stereotypes in generated countries, leaders, and events.
- Diverse names, genders, ethnicities.
- Sensitivity readers for conflict-related content.
- Nuanced portrayals of ideologies; no strawmen.

### 2.5 No real-world harm
- Do not provide operational military/terrorism instructions.
- Do not name real extremist groups in a recruiting way.
- Do not simulate real ongoing conflicts in a gratuitous manner.
- Do not allow player to target real individuals.

## 3. Privacy

### 3.1 Offline-first
- No account required.
- No network permission by default.
- No ads, no tracking.
- Saves local.

### 3.2 Optional telemetry
- Opt-in, anonymous, aggregated.
- No personal data.
- Disclosed in privacy policy and Play Data Safety.
- Can be disabled anytime.

### 3.3 Children
- Not directed at children under 13.
- No data collection from children.
- COPPA/GDPR-K compliance if applicable.

### 3.4 GDPR/CCPA
- If no personal data collected, minimal obligations.
- Provide privacy policy.
- Data deletion on request (if any data).
- No sale of data.

## 4. Google Play Compliance

- **Data Safety form:** declare no data collection (or opt-in telemetry).
- **Content rating:** IARC questionnaire; likely PEGI 12/16, ESRB T.
- **Ads:** none.
- **In-app purchases:** if DLC, disclose.
- **Target API level:** current requirement (35+).
- **64-bit:** arm64-v8a.
- **Permissions:** minimal; no location, contacts, etc.
- **Families policy:** not targeting children.
- **Sensitive events:** avoid real-world tragedy exploitation.
- **Impersonation:** no real leaders.
- **Gambling:** none.
- **User-generated content:** mod disclaimer; no marketplace.

## 5. Monetization

### 5.1 Model
- **Premium:** one-time purchase ($7.99–$12.99).
- **Free demo:** first 5 years or one scenario, then unlock.
- **Expansions:** $4.99 each, substantial content.
- **No ads. No microtransactions. No loot boxes. No energy. No pay-to-win.**

### 5.2 Why premium
- Aligns incentives: we sell a complete game, not a grind.
- Respects the audience: strategy players prefer one-time purchase.
- Offline: no server costs.
- Sustainable: DLC funds ongoing development.

### 5.3 Pricing
| Edition | Price | Content |
|---|---|---|
| Demo | Free | Tutorial + 1 scenario + 5 years |
| Standard | $9.99 | Full game, 200 countries, 10 scenarios |
| Deluxe | $14.99 | Standard + art book + soundtrack |
| Expansions | $4.99 | New scenarios, regions, mechanics |

Regional pricing via Play Console.

### 5.4 Refunds
- Follow platform policy.
- No questions asked within policy window.
- Demo reduces refunds.

### 5.5 Piracy
- Single-player offline games are inevitably pirated.
- Focus on value: updates, community, convenience.
- No draconian DRM.
- Optional license check? No; offline is a feature.

## 6. Intellectual Property

### 6.1 Game IP
- Original name, art, code, text.
- Trademark the name if budget allows.
- Copyright notices.

### 6.2 Third-party assets
- Fonts: open licenses (SIL OFL).
- Icons: open licenses (CC0, MIT).
- Music: licensed or original.
- Flags: public domain (verify).
- Maps: Natural Earth (public domain).
- Libraries: comply with licenses (MIT, Apache, etc.).

### 6.3 Open source
- If using GPL libraries, comply (avoid if possible for proprietary game).
- Godot is MIT; C# libraries vary.
- Publish attribution file.

## 7. Ratings & Content

### 7.1 Target ratings
- **PEGI 12** (violence, language) or **PEGI 16** (if more intense).
- **ESRB T** (Teen).
- **USK 12/16** (Germany).
- **CERO B/C** (Japan).

### 7.2 Content descriptors
- Violence (abstract).
- Language (mild).
- Mature themes (corruption, war).
- No sexual content, no gambling, no drugs depiction (references only).

### 7.3 Regional sensitivities
- Germany: avoid Nazi glorification; handle WWII scenarios carefully.
- China: avoid maps/claims that violate regulations; consider separate build or avoid contested content.
- Middle East: avoid religious insults.
- Russia: avoid current conflict glorification.
- **Solution:** fictional leaders, abstract war, content toggles, regional builds if necessary.

## 8. Ethics of Simulation

### 8.1 What we simulate
- Real-world systems: economies, politics, war, culture.
- Fictional leaders and parties.
- Abstracted violence.

### 8.2 What we do not simulate
- Graphic atrocities.
- Real individuals as targets.
- Operational instructions for harm.
- Sexual violence graphically.
- Child soldiers as gameplay units.

### 8.3 Responsibility
- War has consequences: casualties, refugees, trauma, debt, radicalization.
- Repression has consequences: legitimacy, sanctions, rebellion.
- Corruption has consequences: inefficiency, unrest.
- The game should make harmful choices feel costly, not fun in a shallow way.

### 8.4 Historical memory
- Avoid trivializing real tragedies.
- Consult historians/sensitivity readers.
- Provide context and disclaimers.

## 9. Accessibility & Inclusion

- WCAG AA contrast.
- Colorblind palettes.
- Text scaling.
- Screen reader labels.
- Reduced motion.
- Simple language mode.
- Diverse representation.
- Localization.
- Affordable pricing.
- No region locking.

## 10. Legal Checklist Before Launch

- [ ] All data sources licensed and attributed.
- [ ] No real living politicians depicted.
- [ ] Content rating obtained.
- [ ] Privacy policy published.
- [ ] Data Safety form completed.
- [ ] Terms of service (if needed).
- [ ] EULA (if needed).
- [ ] Third-party licenses file.
- [ ] Trademark search for game name.
- [ ] Music/art licenses.
- [ ] Mod policy.
- [ ] Refund policy.
- [ ] Export control compliance (cryptography? none).
- [ ] Sanctions compliance (no sanctioned-country payments).
- [ ] Age gate (if required).
- [ ] Accessibility statement.
- [ ] Sensitivity review.
- [ ] Legal review of scenarios.

## 11. Ethical Monetization Checklist

- [ ] No ads.
- [ ] No pay-to-win.
- [ ] No loot boxes.
- [ ] No energy/timers.
- [ ] No dark patterns.
- [ ] Clear pricing.
- [ ] Demo available.
- [ ] Expansions are substantial.
- [ ] Free bug fixes and QoL.
- [ ] No data selling.
- [ ] Offline play preserved.

## 12. The Social Contract

> We are asking players to spend money and dozens of hours on a simulation of real countries and real human systems. In return, we owe them honesty, depth, respect, and a game that does not exploit their attention or their data.

**Our promises:**
1. The game you buy is complete.
2. No ads, ever.
3. No pay-to-win.
4. Offline forever.
5. Your saves are yours.
6. We will fix bugs and improve the game.
7. We will treat real countries and people with respect.
8. We will be transparent about mechanics.
9. We will listen to the community.
10. We will not sell your data.

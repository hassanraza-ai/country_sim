# Data Sources, Licenses & Attribution

> This file is a template and must be completed before shipping. Every dataset used in the game must be listed here with its license, attribution, and usage.

## 1. Rules

1. **No data without a license.** If the license is unclear, do not ship it.
2. **Attribution is mandatory** where required. Include it in the in-game credits and here.
3. **Commercial use must be permitted.** Do not use non-commercial datasets in a paid game.
4. **Share-alike is contagious.** CC BY-SA data may require releasing derived data under the same license; prefer CC BY or public domain.
5. **Proprietary indices need permission.** Do not copy Hofstede, Freedom House, V-Dem, or similar scores without checking terms.
6. **Keep a provenance log.** For every field, record source, year, and transformation.
7. **Respect API terms.** Rate limits, keys, and caching rules.

## 2. License Matrix (Template)

| Dataset | Source | License | Commercial | Attribution | Used for | Status |
|---|---|---|---|---|---|---|
| World Development Indicators | World Bank | CC BY 4.0 | Yes | "World Bank Open Data, CC BY 4.0" | GDP, population, trade, education, health | ✅ |
| World Economic Outlook | IMF | IMF terms | Check | "IMF WEO" | Fiscal, growth, inflation | ⚠️ |
| UN Comtrade | UN | UN terms | Check | "UN Comtrade" | Bilateral trade | ⚠️ |
| BACI | CEPII | CEPII terms | Check | "CEPII BACI" | Reconciled trade flows | ⚠️ |
| OECD I-O Tables | OECD | OECD terms | Check | "OECD" | Input–output matrix | ⚠️ |
| SIPRI Military Expenditure | SIPRI | SIPRI terms | Check | "SIPRI" | Defense budgets | ⚠️ |
| SIPRI Arms Transfers | SIPRI | SIPRI terms | Check | "SIPRI" | Arms trade | ⚠️ |
| Correlates of War | COW | COW terms | Check | "Correlates of War" | Conflict history | ⚠️ |
| UCDP | Uppsala | CC BY 4.0? | Check | "UCDP" | Conflict events | ⚠️ |
| V-Dem | V-Dem Institute | CC BY-SA? | Check | "V-Dem" | Democracy indices | ⚠️ |
| Freedom House | Freedom House | Proprietary | No (likely) | — | Do not copy | ❌ |
| Polity5 | Systemic Peace | Check | Check | "Polity5" | Regime type | ⚠️ |
| World Values Survey | WVS | Check | Check | "WVS" | Cultural values | ⚠️ |
| Hofstede Insights | Hofstede | Proprietary | No | — | Do not copy; derive | ❌ |
| Natural Earth | Natural Earth | Public domain | Yes | None required | Borders, provinces | ✅ |
| USGS Mineral Resources | USGS | Public domain | Yes | None required | Resources | ✅ |
| EIA | EIA | Public domain | Yes | "EIA" | Energy | ✅ |
| IEA | IEA | Proprietary | No (likely) | — | Do not copy | ❌ |
| WHO | WHO | CC BY-NC-SA? | Check | "WHO" | Health | ⚠️ |
| IHME | IHME | CC BY 4.0? | Check | "IHME" | Health | ⚠️ |
| UNESCO UIS | UNESCO | CC BY-SA? | Check | "UNESCO" | Education | ⚠️ |
| UN Population Division | UN | UN terms | Check | "UN DESA" | Demography | ⚠️ |
| FAO | FAO | CC BY-NC-SA? | Check | "FAO" | Food, agriculture | ⚠️ |
| IPCC | IPCC | Check | Check | "IPCC" | Climate | ⚠️ |
| Our World in Data | OWID | CC BY 4.0 | Yes | "Our World in Data" | Various | ✅ |
| FRED | St. Louis Fed | Public domain? | Check | "FRED" | Macro | ⚠️ |
| BIS | BIS | Check | Check | "BIS" | Finance | ⚠️ |
| WTO Tariff Data | WTO | WTO terms | Check | "WTO" | Tariffs | ⚠️ |
| ACLED | ACLED | Proprietary | Check | "ACLED" | Conflict events | ⚠️ |
| IISS Military Balance | IISS | Proprietary | No | — | Do not copy | ❌ |

**Legend:** ✅ cleared · ⚠️ needs review · ❌ do not use

## 3. Attribution Text (In-Game Credits)

Draft:

```
SOVEREIGN uses open data from:
- World Bank Open Data (CC BY 4.0)
- Natural Earth (public domain)
- U.S. Geological Survey (public domain)
- U.S. Energy Information Administration (public domain)
- Our World in Data (CC BY 4.0)
- [Other sources as cleared]

Maps are based on Natural Earth data. Borders are for gameplay and do not
represent a political statement.

All leaders, parties, and characters are fictional. Any resemblance to real
persons is coincidental.
```

## 4. Provenance Log (Template)

For each field in the country dossier:

```
field: gdp
source: World Bank WDI, NY.GDP.MKTP.CD
year: 2024
transformation: converted to 2025 USD, PPP-adjusted
license: CC BY 4.0
imputed: false
notes: —
```

Store as CSV: `data/provenance.csv`.

## 5. Data Review Checklist

- [ ] Every dataset has a license entry.
- [ ] Commercial use confirmed.
- [ ] Attribution text written.
- [ ] Share-alike implications assessed.
- [ ] No proprietary index copied.
- [ ] Provenance log complete.
- [ ] Imputed values flagged.
- [ ] API terms respected.
- [ ] Data year documented.
- [ ] Legal review completed.

## 6. Takedown & Corrections

- If a source requests removal, comply promptly.
- Provide a correction process for inaccurate data.
- Keep a public changelog of data updates.
- Do not argue with rights holders; replace the data.

## 7. Notes on Specific Sources

### Natural Earth
Public domain. Safe for commercial use. Attribute optionally. Use for admin-0 and admin-1 boundaries. Simplify for mobile.

### World Bank
CC BY 4.0. Commercial use allowed with attribution. Excellent for macro, social, and environmental indicators.

### UN Comtrade
Free tier with limits; bulk data may require subscription. Check terms for commercial redistribution. Attribute.

### SIPRI
Military expenditure and arms transfers. Check license for commercial use; may require permission. Attribute.

### V-Dem
Highly detailed democracy data. Check license (likely CC BY-SA). Share-alike may require open-sourcing derived datasets. Consider using only aggregate indicators or deriving your own.

### Hofstede
Proprietary. Do not copy dimension scores. Derive original cultural axes from open sources (WVS, ESS) or use qualitative design.

### Freedom House
Proprietary index. Do not copy scores. Use as inspiration or derive from open data.

### IEA
Proprietary. Do not copy energy data. Use EIA, World Bank, or Our World in Data instead.

### IISS Military Balance
Proprietary. Do not copy. Use SIPRI, open sources, and estimates.

---

*This document is not legal advice. Consult a lawyer before shipping.*

## 8. Harbor Recovery dossier audit

Lydora and its leaders, administrative divisions, opening economy, and in-game population are fictional. The dossier also displays two 2024 observations for Albania as a separate real-world sense of scale. The simulation does not use the source observations as inputs. The project data stores the API values, and the UI rounds GDP to two decimal places in billions of U.S. dollars.

| Field | Country and year | API observation | Attribution |
| --- | --- | ---: | --- |
| Population, total | Albania, 2024 | 2,377,128 people | The World Bank: World Development Indicators: UN Population Division, national statistical offices and other listed providers. [Indicator and CC BY 4.0 notice](https://data.worldbank.org/indicator/SP.POP.TOTL?locations=AL) · [API observation](https://api.worldbank.org/v2/country/ALB/indicator/SP.POP.TOTL?date=2024&format=json) |
| GDP, current U.S. dollars | Albania, 2024 | 27,037,474,263.2977 | The World Bank: World Development Indicators: national statistical organizations and central banks, OECD national accounts and World Bank staff estimates. [Indicator and CC BY 4.0 notice](https://data.worldbank.org/indicator/NY.GDP.MKTP.CD?locations=AL) · [API observation](https://api.worldbank.org/v2/country/ALB/indicator/NY.GDP.MKTP.CD?date=2024&format=json) |

The December 9, 2026 audit checked both indicator IDs, the `ALB` country code, the observation year, units, and the CC BY 4.0 notices. Both observations are published WDI values. The 12 fictional province populations reconcile to Lydora’s opening population of 2,100,000. [World Bank dataset terms](https://www.worldbank.org/ext/en/legal/terms-conditions/datasets) · [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/) · [Scenario data](data/scenarios/harbor-recovery.json)

## 9. Harbor Recovery portrait assets

The ten portraits depict original fictional characters. They were made for the game using the built-in image generation tool. The cast, saved locations, and prompts are recorded in the [portrait notes](docs/harbor-portraits.md).

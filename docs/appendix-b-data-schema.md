# Appendix B — Data Schema

> These schemas are illustrative starting points. Implement as JSON Schema (draft 2020-12) and validate at build/load time.

## 1. Country

```json
{
  "$id": "country.schema.json",
  "type": "object",
  "required": ["id", "code", "name", "region", "government", "economy", "society"],
  "properties": {
    "id": { "type": "integer" },
    "code": { "type": "string", "pattern": "^[A-Z]{3}$" },
    "name": { "type": "string" },
    "officialName": { "type": "string" },
    "region": { "type": "string" },
    "subregion": { "type": "string" },
    "capital": { "type": "string" },
    "flag": { "type": "string" },
    "government": {
      "type": "object",
      "properties": {
        "type": { "enum": ["democracy", "autocracy", "hybrid", "theocracy", "junta", "one_party", "monarchy", "transitional"] },
        "executive": { "enum": ["presidential", "parliamentary", "semi_presidential", "absolute"] },
        "legislature": { "type": "string" },
        "electoralSystem": { "enum": ["fptp", "pr_closed", "pr_open", "mmp", "ranked", "two_round", "stv", "none"] },
        "federalism": { "type": "string" },
        "independence": { "type": "integer" }
      }
    },
    "economy": {
      "type": "object",
      "properties": {
        "gdp": { "type": "number" },
        "gdpPerCapita": { "type": "number" },
        "currency": { "type": "string" },
        "exchangeRateRegime": { "enum": ["float", "managed", "peg", "crawling", "board", "dollarized"] },
        "debtToGdp": { "type": "number" },
        "reservesMonths": { "type": "number" },
        "sectors": {
          "type": "object",
          "additionalProperties": { "type": "number" }
        },
        "tradeOpenness": { "type": "number" }
      }
    },
    "society": {
      "type": "object",
      "properties": {
        "population": { "type": "integer" },
        "medianAge": { "type": "number" },
        "urbanization": { "type": "number" },
        "lifeExpectancy": { "type": "number" },
        "literacy": { "type": "number" },
        "gini": { "type": "number" },
        "hdi": { "type": "number" },
        "ethnicGroups": { "type": "array", "items": { "$ref": "#/$defs/groupShare" } },
        "religions": { "type": "array", "items": { "$ref": "#/$defs/groupShare" } },
        "languages": { "type": "array", "items": { "$ref": "#/$defs/groupShare" } }
      }
    },
    "military": {
      "type": "object",
      "properties": {
        "personnel": { "type": "integer" },
        "reserves": { "type": "integer" },
        "budget": { "type": "number" },
        "nuclear": { "type": "boolean" },
        "doctrine": { "type": "string" },
        "equipment": { "type": "object", "additionalProperties": { "type": "number" } }
      }
    },
    "culture": {
      "type": "object",
      "properties": {
        "values": {
          "type": "object",
          "additionalProperties": { "type": "number", "minimum": 0, "maximum": 1 }
        },
        "softPower": { "type": "number" },
        "culturalExports": { "type": "number" }
      }
    },
    "environment": {
      "type": "object",
      "properties": {
        "co2PerCapita": { "type": "number" },
        "energyMix": { "type": "object", "additionalProperties": { "type": "number" } },
        "waterStress": { "type": "number" },
        "climateRisk": { "type": "number" }
      }
    },
    "diplomacy": {
      "type": "object",
      "properties": {
        "alliances": { "type": "array", "items": { "type": "string" } },
        "organizations": { "type": "array", "items": { "type": "string" } },
        "disputes": { "type": "array", "items": { "type": "string" } }
      }
    },
    "provinces": { "type": "array", "items": { "type": "integer" } },
    "dataSources": { "type": "array", "items": { "type": "string" } },
    "imputed": { "type": "array", "items": { "type": "string" } }
  },
  "$defs": {
    "groupShare": {
      "type": "object",
      "required": ["name", "share"],
      "properties": {
        "name": { "type": "string" },
        "share": { "type": "number", "minimum": 0, "maximum": 1 },
        "region": { "type": "string" }
      }
    }
  }
}
```

## 2. Province

```json
{
  "$id": "province.schema.json",
  "type": "object",
  "required": ["id", "country", "name", "population"],
  "properties": {
    "id": { "type": "integer" },
    "country": { "type": "string" },
    "name": { "type": "string" },
    "adminLevel": { "type": "integer", "default": 1 },
    "population": { "type": "integer" },
    "gdpShare": { "type": "number" },
    "area": { "type": "number" },
    "terrain": { "enum": ["plains", "hills", "mountains", "forest", "desert", "swamp", "urban", "coastal", "island"] },
    "climate": { "type": "string" },
    "resources": { "type": "array", "items": { "type": "string" } },
    "infrastructure": { "type": "number", "minimum": 0, "maximum": 100 },
    "urbanization": { "type": "number" },
    "ethnicComposition": { "type": "array", "items": { "$ref": "country.schema.json#/$defs/groupShare" } },
    "religionComposition": { "type": "array", "items": { "$ref": "country.schema.json#/$defs/groupShare" } },
    "unrest": { "type": "number", "minimum": 0, "maximum": 100 },
    "control": { "type": "number", "minimum": 0, "maximum": 100 },
    "neighbors": { "type": "array", "items": { "type": "integer" } },
    "geometry": { "type": "string", "description": "Reference to binary mesh asset" }
  }
}
```

## 3. Party

```json
{
  "$id": "party.schema.json",
  "type": "object",
  "required": ["id", "country", "name", "ideology"],
  "properties": {
    "id": { "type": "integer" },
    "country": { "type": "string" },
    "name": { "type": "string" },
    "abbreviation": { "type": "string" },
    "color": { "type": "string", "pattern": "^#[0-9A-Fa-f]{6}$" },
    "ideology": {
      "type": "object",
      "properties": {
        "economic": { "type": "number", "minimum": -1, "maximum": 1 },
        "social": { "type": "number", "minimum": -1, "maximum": 1 },
        "nationalism": { "type": "number", "minimum": 0, "maximum": 1 },
        "environment": { "type": "number", "minimum": 0, "maximum": 1 },
        "religion": { "type": "number", "minimum": 0, "maximum": 1 },
        "foreignPolicy": { "type": "number", "minimum": -1, "maximum": 1 },
        "populism": { "type": "number", "minimum": 0, "maximum": 1 },
        "civilLiberties": { "type": "number", "minimum": 0, "maximum": 1 }
      }
    },
    "salience": { "type": "object", "additionalProperties": { "type": "number" } },
    "leader": { "type": "integer" },
    "factions": { "type": "array", "items": { "type": "object" } },
    "baseGroups": { "type": "array", "items": { "type": "string" } },
    "seats": { "type": "integer" },
    "polling": { "type": "number" },
    "membership": { "type": "integer" },
    "funding": { "type": "number" },
    "reputation": {
      "type": "object",
      "properties": {
        "competence": { "type": "number" },
        "integrity": { "type": "number" }
      }
    }
  }
}
```

## 4. Character

```json
{
  "$id": "character.schema.json",
  "type": "object",
  "required": ["id", "name", "role", "country"],
  "properties": {
    "id": { "type": "integer" },
    "name": { "type": "string" },
    "country": { "type": "string" },
    "role": { "enum": ["president", "prime_minister", "minister", "general", "party_leader", "opposition_leader", "oligarch", "journalist", "foreign_leader", "governor", "cleric", "activist"] },
    "age": { "type": "integer" },
    "gender": { "enum": ["male", "female", "nonbinary"] },
    "ideology": { "$ref": "party.schema.json#/properties/ideology" },
    "traits": { "type": "array", "items": { "type": "string" } },
    "competence": { "type": "number", "minimum": 0, "maximum": 100 },
    "loyalty": { "type": "number", "minimum": 0, "maximum": 100 },
    "ambition": { "type": "number", "minimum": 0, "maximum": 100 },
    "corruption": { "type": "number", "minimum": 0, "maximum": 100 },
    "popularity": { "type": "number", "minimum": 0, "maximum": 100 },
    "health": { "type": "number", "minimum": 0, "maximum": 100 },
    "relationships": { "type": "object", "additionalProperties": { "type": "number" } },
    "secrets": { "type": "array", "items": { "type": "string" } },
    "biography": { "type": "string" },
    "portrait": { "type": "string" }
  }
}
```

## 5. Policy

```json
{
  "$id": "policy.schema.json",
  "type": "object",
  "required": ["id", "name", "category", "cost"],
  "properties": {
    "id": { "type": "string" },
    "name": { "type": "string" },
    "category": { "enum": ["fiscal", "monetary", "trade", "labor", "health", "education", "energy", "justice", "defense", "immigration", "culture", "technology", "environment", "social", "constitutional"] },
    "description": { "type": "string" },
    "ideologyTags": { "type": "array", "items": { "type": "string" } },
    "cost": {
      "type": "object",
      "properties": {
        "budget": { "type": "number" },
        "politicalCapital": { "type": "number" },
        "administrativeCapacity": { "type": "number" }
      }
    },
    "implementationMonths": { "type": "integer" },
    "prerequisites": { "type": "array", "items": { "type": "string" } },
    "effects": {
      "type": "array",
      "items": {
        "type": "object",
        "properties": {
          "target": { "type": "string" },
          "operation": { "enum": ["add", "multiply", "set"] },
          "value": { "type": "number" },
          "delayMonths": { "type": "integer" },
          "durationMonths": { "type": "integer" }
        }
      }
    },
    "support": { "type": "object", "additionalProperties": { "type": "number" } },
    "opposition": { "type": "object", "additionalProperties": { "type": "number" } },
    "risks": { "type": "array", "items": { "type": "string" } }
  }
}
```

## 6. Event

```json
{
  "$id": "event.schema.json",
  "type": "object",
  "required": ["id", "title", "category", "trigger", "options"],
  "properties": {
    "id": { "type": "string" },
    "title": { "type": "string" },
    "category": { "enum": ["economy", "politics", "society", "diplomacy", "war", "environment", "culture", "personal"] },
    "weight": { "type": "number", "default": 1 },
    "cooldown": { "type": "integer", "default": 12 },
    "trigger": { "$ref": "#/$defs/condition" },
    "body": { "type": "string" },
    "options": {
      "type": "array",
      "minItems": 2,
      "items": {
        "type": "object",
        "required": ["text", "effects"],
        "properties": {
          "text": { "type": "string" },
          "requirements": { "$ref": "#/$defs/condition" },
          "effects": { "type": "array", "items": { "$ref": "#/$defs/effect" } },
          "risks": { "type": "array", "items": { "type": "string" } },
          "followUp": { "type": "string" },
          "tone": { "type": "string" }
        }
      }
    },
    "art": { "type": "string" },
    "tags": { "type": "array", "items": { "type": "string" } }
  },
  "$defs": {
    "condition": {
      "oneOf": [
        { "type": "object", "properties": { "all": { "type": "array", "items": { "$ref": "#/$defs/condition" } } } },
        { "type": "object", "properties": { "any": { "type": "array", "items": { "$ref": "#/$defs/condition" } } } },
        { "type": "object", "properties": { "not": { "$ref": "#/$defs/condition" } } },
        { "type": "object", "properties": { "random": { "type": "object", "properties": { "chance": { "type": "number" } } } } },
        { "type": "object", "additionalProperties": { "type": "object" } }
      ]
    },
    "effect": {
      "type": "object",
      "properties": {
        "target": { "type": "string" },
        "operation": { "enum": ["add", "multiply", "set"] },
        "value": { "type": "number" },
        "delayMonths": { "type": "integer" },
        "probability": { "type": "number" }
      }
    }
  }
}
```

## 7. Trade Flow

```json
{
  "$id": "trade_flow.schema.json",
  "type": "object",
  "required": ["from", "to", "sector", "value"],
  "properties": {
    "from": { "type": "string" },
    "to": { "type": "string" },
    "sector": { "type": "string" },
    "value": { "type": "number" },
    "quantity": { "type": "number" },
    "price": { "type": "number" },
    "tariff": { "type": "number" },
    "transportCost": { "type": "number" },
    "year": { "type": "integer" }
  }
}
```

## 8. Save Header

```json
{
  "$id": "save_header.schema.json",
  "type": "object",
  "required": ["magic", "version", "seed", "turn", "scenario", "checksum"],
  "properties": {
    "magic": { "const": "SOVR" },
    "version": { "type": "string" },
    "schemaVersion": { "type": "integer" },
    "seed": { "type": "integer" },
    "turn": { "type": "integer" },
    "date": { "type": "string" },
    "scenario": { "type": "string" },
    "playerCountry": { "type": "string" },
    "difficulty": { "type": "string" },
    "checksum": { "type": "string" },
    "created": { "type": "string" },
    "modified": { "type": "string" },
    "mods": { "type": "array", "items": { "type": "string" } }
  }
}
```

## 9. Balance Parameters

```json
{
  "$id": "balance.schema.json",
  "type": "object",
  "properties": {
    "economy": {
      "type": "object",
      "properties": {
        "capitalShare": { "type": "number", "default": 0.33 },
        "depreciation": { "type": "number", "default": 0.05 },
        "priceAdjustment": { "type": "number", "default": 0.3 },
        "phillipsSlope": { "type": "number", "default": 0.25 },
        "nairu": { "type": "number", "default": 0.05 },
        "fiscalMultiplier": { "type": "number", "default": 1.0 }
      }
    },
    "trade": {
      "type": "object",
      "properties": {
        "armingtonElasticity": { "type": "number", "default": 5.0 },
        "distanceElasticity": { "type": "number", "default": 1.2 },
        "transportBase": { "type": "number", "default": 0.1 }
      }
    },
    "politics": {
      "type": "object",
      "properties": {
        "approvalSensitivity": { "type": "number", "default": 1.0 },
        "incumbencyAdvantage": { "type": "number", "default": 0.05 },
        "turnoutBase": { "type": "number", "default": 0.6 }
      }
    },
    "war": {
      "type": "object",
      "properties": {
        "attritionCoefficient": { "type": "number", "default": 0.05 },
        "supplyThreshold": { "type": "number", "default": 0.5 },
        "moraleDecay": { "type": "number", "default": 0.02 }
      }
    },
    "environment": {
      "type": "object",
      "properties": {
        "climateSensitivity": { "type": "number", "default": 3.0 },
        "damageCoefficient": { "type": "number", "default": 0.02 }
      }
    }
  }
}
```

## 10. SQLite Static Schema (abridged)

```sql
PRAGMA foreign_keys = ON;

CREATE TABLE countries (
  id INTEGER PRIMARY KEY,
  code TEXT UNIQUE NOT NULL,
  name TEXT NOT NULL,
  region TEXT,
  government_type TEXT,
  gdp REAL,
  population INTEGER,
  gdp_per_capita REAL,
  debt_to_gdp REAL,
  military_budget REAL,
  nuclear INTEGER DEFAULT 0,
  data_year INTEGER
);

CREATE TABLE provinces (
  id INTEGER PRIMARY KEY,
  country_id INTEGER REFERENCES countries(id),
  name TEXT,
  population INTEGER,
  gdp_share REAL,
  terrain TEXT,
  infrastructure REAL,
  geometry_asset TEXT
);

CREATE TABLE provinces_adjacency (
  province_a INTEGER REFERENCES provinces(id),
  province_b INTEGER REFERENCES provinces(id),
  PRIMARY KEY (province_a, province_b)
);

CREATE TABLE trade_flows (
  year INTEGER,
  from_code TEXT,
  to_code TEXT,
  sector TEXT,
  value REAL,
  quantity REAL,
  PRIMARY KEY (year, from_code, to_code, sector)
);

CREATE TABLE resources (
  country_id INTEGER REFERENCES countries(id),
  resource TEXT,
  reserves REAL,
  production REAL,
  unit TEXT
);

CREATE TABLE parties (
  id INTEGER PRIMARY KEY,
  country_id INTEGER REFERENCES countries(id),
  name TEXT,
  ideology_json TEXT
);

CREATE TABLE characters (
  id INTEGER PRIMARY KEY,
  country_id INTEGER REFERENCES countries(id),
  name TEXT,
  role TEXT,
  traits_json TEXT
);

CREATE TABLE data_sources (
  id INTEGER PRIMARY KEY,
  name TEXT,
  url TEXT,
  license TEXT,
  accessed TEXT
);

CREATE INDEX idx_trade_from ON trade_flows(from_code, sector);
CREATE INDEX idx_trade_to ON trade_flows(to_code, sector);
CREATE INDEX idx_provinces_country ON provinces(country_id);
```

## 11. Validation Rules

- Country codes unique, ISO-3166 alpha-3.
- Province IDs unique; country reference valid.
- Party seats ≥ 0; sum per country ≤ legislature size.
- Character role valid; age 18–100.
- Policy effects target valid paths.
- Event options ≥ 2; all effect targets valid.
- Trade flows: from ≠ to; value ≥ 0.
- Save checksum matches content.
- No NaN/Inf in numeric fields.
- All referenced assets exist.
- All localized strings have keys.

## 12. Versioning

- Schema version in every file.
- Migration scripts for breaking changes.
- Backward-compatible additions preferred.
- Deprecation warnings for removed fields.
- Mods declare supported schema version.

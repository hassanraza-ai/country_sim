# 12 — Technology

> **Design goal:** Ship a stable, fast, offline APK that runs on a mid-range 2020 phone, is testable without the engine, and can grow for years.

## 1. Engine Decision

### 1.1 Options

| Criterion | Godot 4.x | Unity 6 | Flutter + Flame | Native Kotlin/Compose |
|---|---|---|---|---|
| License/cost | MIT, free | Runtime fee risk, subscription | BSD, free | Free |
| Android export | Excellent | Excellent | Excellent | Native |
| 2D/UI | Good (Control nodes) | Good (UGUI) | Excellent (widgets) | Excellent (Compose) |
| Map/vector rendering | Good (Polygon2D, shaders) | Good | Good (CustomPainter) | Good (Canvas) |
| Simulation performance | GDScript slow; C#/C++/Rust via GDExtension | C# + Burst/DOTS | Dart (good) | Kotlin (good) |
| APK size | Small–medium | Medium–large | Small | Small |
| Hot reload | Good | Good | Excellent | Good (Compose preview) |
| Modding | Data + scripts | Data + scripts | Data + Dart (harder) | Data + Kotlin (harder) |
| Future PC/console | Excellent | Excellent | Desktop yes, console limited | Android only |
| Team familiarity | Growing | Large | Large (app devs) | Android devs |
| Open source | Yes | No | Yes | Yes |

### 1.2 Recommendation: Godot 4.x + C#
- Free, open source, no runtime fees.
- Strong 2D and UI capabilities.
- C# for the simulation core: fast enough, testable outside the engine, familiar to many devs.
- GDScript for UI glue and scene logic (fast iteration).
- GDExtension escape hatch to Rust/C++ if profiling demands.
- Good Android export pipeline; AAB and APK.
- Future PC/console ports are straightforward.

**Fallback:** If the team is Android-native, use **Kotlin + Jetpack Compose** for UI and a pure Kotlin simulation core, with a custom Canvas map. Smaller APK, best battery, but harder to port and less game-tooling.

**Do not** use Flutter for the final game unless the team is Flutter-first and the map/chart requirements are simple. It is excellent for UI but adds friction for game loops and modding.

### 1.3 Simulation language
- **C# 12 / .NET 8** for the core library.
- Pure, engine-agnostic, unit-testable.
- `double` for economics; `int` for counts; `decimal` avoided (slow).
- Deterministic RNG (PCG64 implementation).
- No LINQ in hot loops; use arrays and structs.
- Optional: Rust core via `godot-rust` if C# performance is insufficient (unlikely for monthly ticks).

## 2. Architecture

```
┌─────────────────────────────────────────────┐
│                 Godot Game                   │
│  ┌─────────────┐  ┌─────────────┐           │
│  │   UI        │  │   Map       │           │
│  │  (GDScript) │  │ (GDScript)  │           │
│  └──────┬──────┘  └──────┬──────┘           │
│         │                │                   │
│  ┌──────▼────────────────▼──────┐           │
│  │      Simulation Bridge        │           │
│  │      (C# ↔ GDScript)          │           │
│  └──────────────┬───────────────┘           │
└─────────────────┼───────────────────────────┘
                  │
┌─────────────────▼───────────────────────────┐
│           Core Simulation (C#)               │
│  World · Economy · Trade · Politics · War   │
│  Society · Environment · AI · Events         │
└─────────────────┬───────────────────────────┘
                  │
┌─────────────────▼───────────────────────────┐
│              Data Layer                      │
│  SQLite (static) · JSON (definitions)        │
│  MessagePack + zstd (saves)                  │
└─────────────────────────────────────────────┘
```

### 2.1 Bridge
- Expose a narrow API: `StartGame`, `GetStateSnapshot`, `ApplyAction`, `EndTurn`, `Save`, `Load`.
- Use structs/DTOs, not live object graphs, across the boundary.
- Batch UI queries; avoid per-frame marshaling.
- Run simulation on a background thread; UI shows progress.

### 2.2 State snapshots
- UI reads from immutable snapshots (or a read-only view).
- Snapshot includes only what the current screen needs (delta updates).
- History series stored compactly (ring buffers).

## 3. Data Formats

| Data | Format | Why |
|---|---|---|
| Static country/province data | SQLite | Fast queries, indexing, small |
| Policies/events/characters | JSON | Human-editable, moddable |
| Localization | JSON/CSV | Translator-friendly |
| Balance parameters | CSV/JSON | Easy tuning |
| Saves | MessagePack + zstd | Compact, fast |
| Maps | GeoJSON → binary mesh | Fast rendering |
| Art | PNG/WebP, atlases | Size |
| Audio | Ogg Vorbis | Size/quality |

### 3.1 SQLite schema (static)
```sql
CREATE TABLE countries (
  id INTEGER PRIMARY KEY,
  code TEXT UNIQUE,
  name TEXT,
  region TEXT,
  government_type TEXT,
  gdp REAL,
  population INTEGER,
  ...
);
CREATE TABLE provinces (...);
CREATE TABLE trade_flows (...);
CREATE TABLE resources (...);
CREATE TABLE parties (...);
CREATE TABLE characters (...);
```

### 3.2 Save schema
```
Save {
  header: { version, seed, turn, scenario, checksum }
  world: { global, climate, orgs, wars, treaties }
  countries: [ ... ]
  provinces: [ ... ]
  events: { queue, active, cooldowns }
  rng: { streams }
  player: { actions, uiState }
  history: { metrics ring buffers }
}
```

## 4. Map Rendering

### 4.1 Data
- Natural Earth admin-0 and admin-1 boundaries.
- Simplify to 3 LODs (world, country, province).
- Store as binary vertex/index buffers, not GeoJSON at runtime.
- Precompute bounding boxes, centroids, adjacency.

### 4.2 Rendering
- Godot `Polygon2D` or custom `MeshInstance2D` per region.
- Vertex colors or a texture atlas for map modes.
- Borders as line strips.
- Labels as `Label` nodes with LOD.
- Culling by viewport; only draw visible regions.
- Target: 3,500 provinces at 60 fps on mid-range.

### 4.3 Interaction
- Point-in-polygon test on tap (spatial index).
- Hover not available on touch; use tap + highlight.
- Long-press for context menu.

## 5. Charts

- Custom lightweight chart library (no heavy dependency).
- Sparklines, line, bar, stacked, pie/donut, radar.
- Render with `CanvasItem` draw calls or textures.
- Data from ring buffers; downsample for long ranges.
- Animate transitions with easing.
- Accessibility: text summaries for screen readers.

## 6. Audio

- Ambient music (3–4 tracks, adaptive by mood).
- UI sounds: tap, confirm, warning, election, war.
- No voice acting at launch (cost); use text + subtle SFX.
- Respect device mute; separate music/SFX sliders.
- Keep APK small: Ogg Vorbis, ~64–96 kbps.

## 7. Performance Budgets

| Metric | Target |
|---|---|
| Cold start | < 3 s |
| Warm start | < 1 s |
| Turn resolution | < 2 s (mid-range), < 800 ms (flagship) |
| UI frame time | < 16 ms |
| Map pan/zoom | 60 fps |
| Memory | < 1.2 GB peak |
| APK size | < 150 MB |
| Save size | < 8 MB |
| Battery | < 8%/hour active |
| Install size | < 250 MB |

### 7.1 Profiling
- Godot profiler + custom per-system timers.
- Android Studio profiler for CPU/memory/battery.
- Device matrix: low-end (Snapdragon 665, 4 GB), mid (778G, 6 GB), high (8 Gen 2, 12 GB), tablet.
- Automated performance tests on CI (headless where possible).

## 8. Build & Release Pipeline

### 8.1 Tooling
- Godot 4.x with .NET 8 export templates.
- Android SDK, NDK, Gradle.
- GitHub Actions (or GitLab CI):
  - Lint + unit tests
  - Headless simulation tests
  - Build AAB + APK
  - Sign (keystore in secrets)
  - Upload artifact
  - Deploy to Play internal track (manual approval)

### 8.2 Versioning
- Semantic versioning: `MAJOR.MINOR.PATCH`.
- Save schema version separate from game version.
- Build number in `versionCode`.
- Changelog per release.

### 8.3 Distribution
- Google Play (AAB, 64-bit, arm64-v8a + armeabi-v7a if needed).
- Direct APK for sideload (universal, signed).
- F-Droid later if open source and no proprietary deps.
- No obb files if possible; keep under 150 MB.

### 8.4 Signing & security
- Keystore backed up securely.
- Play App Signing.
- No sensitive data in APK.
- Obfuscate? Not necessary for a single-player game; focus on stability.

## 9. Testing Infrastructure

### 9.1 Unit tests
- xUnit/NUnit for C# core.
- Run on CI without engine.
- Coverage target: 70%+ for core systems.

### 9.2 Headless simulation
- Run 10,000 games in parallel on CI.
- Validate invariants, distributions, crashes.
- Golden runs with checksums.

### 9.3 UI tests
- Godot integration tests for critical flows.
- Manual device testing.
- Accessibility checks.

### 9.4 Save/load tests
- Round-trip every schema version.
- Fuzz malformed saves.
- Migration tests.

### 9.5 Mod tests
- Validate sample mods.
- Conflict resolution.
- Malformed data.

## 10. Security & Privacy

- No network permission required (except optional crash reporting).
- No analytics by default.
- No account, no cloud.
- Saves are local; export/import via file.
- If crash reporting is added: opt-in, anonymized, no personal data.
- Validate mod files; sandbox scripts.
- No executable code in mods (v1.0 JSON only).

## 11. Device Support

| Tier | Example | Target |
|---|---|---|
| Low | Snapdragon 665, 4 GB | 30 fps UI, < 3 s turn |
| Mid | Snapdragon 778G, 6 GB | 60 fps, < 2 s turn |
| High | Snapdragon 8 Gen 2, 12 GB | 60 fps, < 800 ms turn |
| Tablet | 10"+ | Enhanced layout, split view |

- Android 9+ (API 28).
- arm64-v8a required; armeabi-v7a optional.
- Test on 1080p, 1440p, and tablets.
- Handle notches, cutouts, gesture navigation.

## 12. Localization Infrastructure

- All strings in JSON/CSV with keys.
- ICU MessageFormat for plurals/gender.
- Pseudo-localization for testing.
- Font fallback for CJK, Cyrillic.
- RTL support (Arabic, Hebrew) post-launch.
- Translation management: Crowdin or similar.

## 13. Analytics & Telemetry (Optional)

- Default: none.
- Opt-in beta: anonymous session data, turn timings, crash logs, event choices.
- Purpose: balance, performance, bugs.
- No personal data, no ads, no tracking.
- Disclose in privacy policy and Data Safety form.

## 14. Technical Risks

| Risk | Likelihood | Impact | Mitigation |
|---|---|---|---|
| Turn time too slow on low-end | Medium | High | LOD, profiling, C# core, reduce sectors |
| Save corruption | Medium | High | Checksums, autosave rotation, migrations |
| Godot C# mobile quirks | Medium | Medium | Early tech spike, fallback to GDScript/Rust |
| Map rendering performance | Medium | Medium | LOD meshes, culling, texture atlas |
| Determinism drift | Low | High | Fixed seeds, golden tests, avoid float ops |
| Mod crashes | Medium | Medium | Validation, sandbox, error isolation |
| APK size | Medium | Medium | Compress assets, split packs |
| OS fragmentation | High | Medium | Device matrix, min SDK 28 |
| Localization bugs | Medium | Low | ICU, pseudo-localization, review |

## 15. Tech Spike Plan (Pre-Production)

1. Godot 4 + C# Android build on a mid-range device.
2. Render 3,500 provinces at 60 fps.
3. Run a 200-country monthly tick in < 2 s.
4. Save/load 8 MB in < 500 ms.
5. Mod load + validation.
6. Chart rendering with 120-point series.
7. Background simulation + UI responsiveness.
8. Battery drain test (1 hour).

If any spike fails, adjust scope or engine before production.

## 16. Repository & Tooling

- Monorepo (as in Architecture doc).
- EditorConfig, analyzers, formatting.
- Pre-commit hooks: format, lint, tests.
- Issue templates, PR templates.
- ADRs for major decisions.
- Documentation in `/docs`.

## 17. Build Configuration

```
Godot export presets:
  Android (AAB): arm64-v8a, min SDK 28, target 35
  Android (APK): universal, signed
  Windows/Linux (dev): x86_64
```

- Stripping: managed stripping level low (C# reflection).
- Compression: ETC2/ASTC for textures, Ogg for audio.
- Shaders: mobile renderer, no heavy post-processing.
- Physics: disabled (not needed).
- Threads: background loading, save compression.

## 18. The One-Page Tech Summary

- **Engine:** Godot 4.x
- **Core:** C# .NET 8, pure library
- **UI:** GDScript + Godot Control nodes
- **Data:** SQLite + JSON + MessagePack/zstd
- **Map:** vector polygons, 3 LODs
- **Target:** Android 9+, 4 GB RAM, < 150 MB APK
- **Turn:** < 2 s mid-range
- **Offline:** yes, no network permission
- **Modding:** JSON data + events; Lua later
- **Testing:** headless C# + golden runs + device matrix
- **Distribution:** Google Play AAB + signed APK

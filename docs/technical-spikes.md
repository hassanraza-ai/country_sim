# Technical spikes

The [Playtest checks workflow](../.github/workflows/playtest.yml) runs these measurements with warm-ups and records the results in its job log. GitHub's Linux runner provides a repeatable environment for finding large regressions. Physical Android measurements remain a separate gate.

| Workload | Measurement | Scope |
| --- | --- | --- |
| Monthly campaign | Median and maximum over twelve turns of 200 independent campaigns, executed sequentially | The economy, trade, and politics run without the game engine. A full-world benchmark still needs shared trade clearing across all countries and the remaining world systems. |
| Monthly phase timing | Median and p95 across 2,400 turns | Each campaign contains the 21-country Harbor Recovery world. Timing covers decisions, domestic settlement, politics, foreign economies, and publication. The profiled and unprofiled campaigns produce byte-identical saves. |
| Intermediate supply and production | Median 4.01 ms and maximum 6.14 ms across twelve 200-country batches | The prototype exercises 20 sectors and 21 synthetic supplier relationships per country. It checks stock conservation and reports 2,840 constrained sector outputs. [Benchmark log](https://github.com/hassanraza-ai/country_sim/actions/runs/48722011590) |
| Integrated world fixture | 3.07 ms median and 3.20 ms p95 on Linux | 200 synthetic countries share tradeable sector stocks. Fidelity schedules 20 full, 40 regional, and 140 aggregate countries. The fixture verified 5,372 conserved shipments and matched the digest from an untimed replay. [Benchmark log](https://github.com/hassanraza-ai/country_sim/actions/runs/48936334867) |
| Large save | Median and maximum over seven headless Linux samples. Maximum over three samples in the dashboard smoke fixture. | Both workloads run the same seeded 8 MiB MessagePack probe. It includes zstd, SHA-256, an app-local file, a synchronous flush, and verification of every row after reading. |
| Playable campaign save | Median and maximum save and restore over seven Linux samples. Android records the completed campaign's manual save and load. | The Linux case has 21 countries, ten settled turns, a diplomatic booking, and pending actions. Android times the dashboard operations and verifies closing save and recovery through its existing fixture. |
| Map and chart | Median and 95th-percentile frame interval across 240 measured frames | The renderer pans and zooms one mesh of 3,500 synthetic provinces while updating a 120-point chart. It uses Linux software graphics in CI. |

Playtest checks also runs 10,002 twelve-month Harbor Recovery campaigns across 3,334 paired seeds. Every seed runs the same relief, baseline, and tax increase strategies with fixed outreach and a May ceasefire proposal. The report gives means and 5th/95th percentiles for output, debt, approval, and Legacy Score, government outcome counts, and a digest of the recorded results. CI repeats the sweep and compares both reports byte for byte.

In the first sweep, mean closing public debt was 158.93 for Tax relief, 135.52 for Baseline, and 116.46 for Tax increase. Keeping the same outreach in every run produced an incumbent majority in the first two cohorts and a coalition in every Tax increase run. The campaign seeds varied demand shocks while the decision paths stayed fixed. [Balance sweep results](https://github.com/hassanraza-ai/country_sim/actions/runs/48716961534)

The scenario balance matrix uses 128 paired seeds across both scenarios, all three difficulties, both campaign lengths, and three tax strategies. In all 12 settings, tax relief ended with higher output and greater debt than a tax increase. On Normal difficulty over 12 months, a tax increase produced the highest mean Legacy Score in Harbor Recovery (61.78), and the baseline rate scored highest in The Debt Trap (60.27). Relief produced 128 incumbent majorities in each of the 12 settings. These results describe the tested tax and outreach paths. [Scenario balance matrix](https://github.com/hassanraza-ai/country_sim/actions/runs/48721450203)

To reproduce the headless benchmarks from the repository root, run:

```sh
dotnet build tools/benchmarks/Sovereign.Benchmarks.csproj -c Release -m:1 --disable-build-servers
dotnet tools/benchmarks/bin/Release/net8.0/Sovereign.Benchmarks.dll
```

Open `tools/rendering/project.godot` in Godot and run the project to inspect the map and chart. To measure the frame intervals on a workstation, use the matching Godot .NET editor executable with a graphical display:

```sh
"$godot_mono" --path tools/rendering --audio-driver Dummy -- --measure-rendering
```

## Monthly phase measurements

| Phase | Median | p95 |
| --- | ---: | ---: |
| Decision checks, event choices, diplomacy and conflict | 3.30 µs | 9.00 µs |
| Domestic economy, trade and accounts | 8.80 µs | 13.70 µs |
| Politics and election | 0.70 µs | 7.10 µs |
| Foreign economies | 2.20 µs | 3.70 µs |
| Events, metrics and snapshot publication | 20.30 µs | 30.80 µs |

These measurements use the headless Linux runner and exclude UI updates and save I/O. [Benchmark log](https://github.com/hassanraza-ai/country_sim/actions/runs/48719639798)

## Integrated world fixture

The fixture runs the engine's fidelity scheduler, simplified foreign AI economy, and intermediate production allocator. The three tiers model 20, eight, and four sectors per country. Aggregate countries update their AI and production every third month. The fixture keeps their previous monthly output available for trade in the intervening months. A common market matches shortages and available surpluses in stable country order for each tradeable sector. The previous month's unserved demand feeds the next scheduled AI update. The benchmark checks every country's import and export bounds, reconciles the pool by sector, and compares a digest of the AI and market state for all twelve months.

| Linux tick phase | Median | p95 |
| --- | ---: | ---: |
| Fidelity schedule | 0.07 ms | 0.07 ms |
| AI economy and policy | 0.03 ms | 0.04 ms |
| Intermediate production | 1.96 ms | 2.07 ms |
| Shared goods market | 1.01 ms | 1.12 ms |

The fixture uses quantity-only clearing, fixed demand, and one foreign AI policy model at every tier. The production campaign uses the 21-country world and bilateral trade. The full-world game tick and the mid-range Android timing still need separate verification.

## Linux baseline

The workflow for commit `8b60eed` recorded these measurements on the GitHub-hosted Linux runner. [Benchmark log](https://github.com/hassanraza-ai/country_sim/actions/runs/48117937518)

| Workload | Median | Tail |
| --- | ---: | ---: |
| Monthly economy, 200 campaigns | 0.49 ms | 0.60 ms max |
| Encode, compress, and sync 8 MiB | 31.16 ms | 36.74 ms max |
| Read, decompress, and verify 8 MiB | 17.16 ms | 20.45 ms max |
| Map and chart frame interval, llvmpipe | 12.51 ms | 14.59 ms p95 |

The synthetic map and chart stayed under a 16.7 ms frame budget at the 95th percentile on this run. Complete the physical-device pass with real province geometry before using these figures for the Android performance gate.

## Android save measurements

The API 35 emulator wrote and verified three passes of the seeded 8 MiB payload. The slowest save took 103.27 ms and the slowest load took 66.68 ms, both within the 500 ms spike target. The populated 21-country campaign produced a 6,443-byte save, wrote in 3.19 ms, and loaded in 5.89 ms. The fixture recovered from a truncated checkpoint and restored the handover after a process restart. [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48948321319)

The same probe ran seven times on Linux. Encoding, compression, and synchronous writes took 54.77 ms median and 70.26 ms maximum. Reads, decompression, and verification took 15.24 ms median and 18.68 ms maximum. Physical-device storage measurements and the production-world save remain open. [Linux benchmark](https://github.com/hassanraza-ai/country_sim/actions/runs/48948324616)

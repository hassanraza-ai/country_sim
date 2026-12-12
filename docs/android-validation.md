# Android validation

The [Android workflow](../.github/workflows/android.yml) exports a signed debug APK with Godot 4.6.3 .NET and publishes it as `sovereign-android-debug` on the workflow run. The debug APK includes ARM64 for phones and x86-64 for the emulator. CI checks the APK signature and both engine binaries, and checks that the manifest omits the Internet permission.

The standard API 35 emulator launches the playable APK. Dispatch with `android_9=true` to run the same smoke fixture on API 28. The APK check verifies that the manifest permits installation on API 28. A separate test APK opens the same dashboard and exercises tax selection, writing and loading a campaign, recovery after damage to the current save, deterministic continuation, and a full twelve-month run. The test fixture stays out of the playable APK.

The standard fixture also presses Android Home after queuing decisions, waits for the pause notification, and reopens the same process. It checks that the open tab, month, report, and pending tax, tariff, program, and diplomatic choices survive the transition. Build `c40d3c8` completed 21 measured turns on both emulators and produced the same replay digest as Linux. The slowest measured turn was 220.94 ms on API 35 and 146.12 ms on API 28. [API 35 verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48936342506) · [Android 9 verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48936605271)

The optional `offline_session=true` run paces a 45-minute campaign under airplane mode and uploads elapsed time, turn timings, the West Ridge result, and the election outcome. The [S18 playtest packet](s18-playtest.md) covers the physical-device session and participant evidence.

Standard and matrix runs play the same seeded dashboard fixture on Linux first. Each Android run compares the SHA-256 digest of its completed save with the Linux reference, covering the world, decisions, and confirmed government handover.

The standard run also force-stops the fixture process and launches it again to recover the handover. It reports save and load times for the playable campaign and three round trips of a separate 8 MiB payload in app storage. The large probe measures encoding, compression, flushing, reading, and verification. Its temporary file is removed afterward. [Save-format measurements](technical-spikes.md#android-save-measurements)

## Screen profiles

Dispatch the Android workflow with `device_matrix=true` to test three phone layouts and one tablet layout. The same API 35 x86-64 emulator runs them sequentially in airplane mode.

| Profile | Resolution | Density |
|---|---:|---:|
| Small phone | 720 × 1280 | 320 dpi |
| Standard phone | 1080 × 1920 | 420 dpi |
| Tall phone | 1080 × 2400 | 440 dpi |
| Tablet | 1600 × 2560 | 320 dpi |

The `sovereign-device-matrix` artifact contains an opening screenshot per profile and a results file with startup timings, APK sizes, completed save size, and the slowest measured turn. The capture waits for the first rendered dashboard frame and checks the screenshot dimensions and color variation. The turn measurement covers month resolution, dashboard updates, and checkpoint writes. The fixture checks that the opening controls fit, uses screen-coordinate clicks on the Guide and map, exercises recovery, and loads the completed handover from a fresh Android process. The matrix collects all four profiles before reporting whether each met the 500 ms turn target.

The matrix and `arm64_playtest=true` workflows compress the native libraries and publish `sovereign-arm64-debug` for physical ARM64 phones and tablets. CI verifies the APK signature, confirms it contains only ARM64 native code, and checks that the manifest omits the Internet permission. The x86-64 emulator exercises the universal and fixture APKs while a parallel job signs the compact ARM64 build. The signing job’s summary records the compact APK size.

The matrix fixture records 60 rendered frame intervals each for the playable province map and metric chart after 12 warm-up frames. It changes the map zoom and selects dated chart readings throughout the samples. The artifact reports p95, maximum interval, and Godot's static memory counter alongside touch and save results.

Build `90da8f9` passed all four emulator profiles on API 35. Android touchscreen input opened and closed the Guide, selected Cedar Basin, and restored the completed campaign after a process restart. Each profile produced a 6,323-byte save. The four screenshots show the centered recovery dialog with its actions visible. [Android matrix](https://github.com/hassanraza-ai/country_sim/actions/runs/48603323074) · [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48603313043)

| Profile | Cold launch | Slowest turn |
|---|---:|---:|
| Small phone | 4,535 ms | 88.94 ms |
| Standard phone | 3,539 ms | 78.26 ms |
| Tall phone | 2,801 ms | 88.85 ms |
| Tablet | 3,331 ms | 73.62 ms |

The universal APK measured 92,024,582 bytes. The ARM64 APK measured 45,696,865 bytes. The 60 MB target is tracked as a reference, and larger APKs are acceptable for playtesting. [Signed ARM64 playtest APK](https://github.com/hassanraza-ai/country_sim/actions/runs/48603323074/artifacts/16431248964)

### Turn timing

The worker starts when the player ends the month. The dashboard publishes the settled campaign and releases input on the scene thread after the automatic checkpoints finish. In the standard API 35 run, the longest of 16 measured turns took 119.06 ms from End Month to restored input. The highest worker and simulation times were 106.81 ms and 28.23 ms respectively. Linux and Android produced identical completed saves. [Standard Android run](https://github.com/hassanraza-ai/country_sim/actions/runs/48756384041)

Build `67f2734` matched the Linux replay digest on the standard API 35 emulator. The slowest of 21 measured turns took 163.02 ms, and the completed save was 6,443 bytes. The compact ARM64 signing job also passed. [Android verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48933620178)

The four-profile run at `1dade42` passed touch, replay, and process restart on every layout. The software-rendered emulator exceeded the 500 ms target on all four. Dashboard publication took less than 3 ms during each slowest turn. Scene scheduling and other overhead accounted for most of the elapsed time on three layouts. The tall phone spent most of its slowest turn in checkpoints and other worker overhead. Maven Central rate-limited the separate signing job in this run. [Matrix results](https://github.com/hassanraza-ai/country_sim/actions/runs/48933521545/artifacts/16599162865)

| Profile | Slowest turn (ms) | Simulation (ms) | Checkpoints and other worker time (ms) | Dashboard publication (ms) | Scene scheduling and other time (ms) |
|---|---:|---:|---:|---:|---:|
| Small phone | 956.91 | 0.15 | 59.87 | 2.57 | 894.31 |
| Standard phone | 1,292.65 | 0.17 | 140.87 | 1.73 | 1,149.88 |
| Tall phone | 1,072.97 | 0.16 | 792.53 | 1.78 | 278.50 |
| Tablet | 1,919.24 | 0.25 | 89.94 | 1.62 | 1,827.43 |

Build `3124ba0` completed all four layouts, matched the Linux save digest, and restored the confirmed government after each restart. All four layouts missed the 500 ms turn target. The slowest turns ranged from 1,067.76 ms to 2,299.10 ms. The highest reported simulation time across the four profiles was 105.07 ms. [Matrix results](https://github.com/hassanraza-ai/country_sim/actions/runs/48757181593/artifacts/16510025945)

Build `6fa03b7` also matched the Linux save and recovered the handover on every layout. Its four slowest turns ranged from 1,199.90 ms to 1,569.15 ms, with simulation at or below 57.89 ms across the profiles. Every layout exceeded the 500 ms turn target. [Matrix results](https://github.com/hassanraza-ai/country_sim/actions/runs/48772016142/artifacts/16517726134)

The fixture reports simulation, other worker time, and elapsed time outside the worker for the same slowest turn. It also reports the highest worker and simulation times across the run. [Desktop fixture](https://github.com/hassanraza-ai/country_sim/actions/runs/48772999330) · [Android fixture](https://github.com/hassanraza-ai/country_sim/actions/runs/48772999047)

Build `730f2d3` matched Linux replay and recovered the handover on all four ANGLE emulator layouts. Every layout exceeded 500 ms. For the slowest turn in each layout, most of the elapsed time was outside the worker on three layouts. The tall phone spent most of that turn in checkpoint work and other worker overhead. [Matrix breakdown](https://github.com/hassanraza-ai/country_sim/actions/runs/48777296821/artifacts/16518588844)

| Profile | End Month to input (ms) | Simulation (ms) | Checkpoints and other worker time (ms) | Outside worker (ms) |
|---|---:|---:|---:|---:|
| Small phone | 839.03 | 0.16 | 34.37 | 804.50 |
| Standard phone | 932.01 | 0.74 | 189.81 | 741.46 |
| Tall phone | 1,108.99 | 0.12 | 619.95 | 488.91 |
| Tablet | 951.52 | 0.48 | 62.98 | 888.06 |

An isolated change that hid the dashboard during resolution passed replay and restart on all four layouts. The worst turn improved on the small and tall phones, while the standard phone and tablet took longer. All layouts still exceeded 500 ms, so this change stays on its experimental branch. [Resolution-only rendering comparison](https://github.com/hassanraza-ai/country_sim/actions/runs/48779101324)

An experimental run with the emulator’s direct SwiftShader mode failed on startup. The emulator reported invalid color buffers, and Godot reported shader-linking failures before the dashboard signaled readiness. The main workflow continues to use ANGLE for its matrix. [SwiftShader comparison](https://github.com/hassanraza-ai/country_sim/actions/runs/48774461957)

The indirect SwiftShader mode also reported shader-linking failures at the small-phone resolution. Godot logged a drawn frame, but the screenshot check could not capture a rendered dashboard. [Indirect SwiftShader comparison](https://github.com/hassanraza-ai/country_sim/actions/runs/48776369763)

### Playable map and chart measurements

The API 35 matrix for build `652b6af` completed all four layouts in airplane mode. Each accepted touchscreen taps, produced the same 6,417-byte ending save as Linux, and recovered the government handover after restarting the Android process. Its software renderer exceeded the 500 ms turn target in every profile. The memory figures come from Godot's static allocator during the chart sample. [Matrix evidence](https://github.com/hassanraza-ai/country_sim/actions/runs/48720469941/artifacts/16490119336)

| Profile | Slowest turn | Map p95 | Chart p95 | Static engine memory |
|---|---:|---:|---:|---:|
| Small phone | 1,245.52 ms | 267.55 ms | 261.42 ms | 44.4 MB |
| Standard phone | 1,194.20 ms | 369.71 ms | 359.17 ms | 47.7 MB |
| Tall phone | 1,727.59 ms | 416.49 ms | 389.50 ms | 47.7 MB |
| Tablet | 1,744.24 ms | 577.20 ms | 535.83 ms | 56.6 MB |

The later capture run archived the selected-province map and recovery panel at each of the four screen sizes. All four layouts again recovered the handover and matched the Linux replay digest. The slowest observed turn ranged from 754.97 ms to 1,220.25 ms under software rendering. [Screenshots and results](https://github.com/hassanraza-ai/country_sim/actions/runs/48723483496/artifacts/16490924379)

The signed ARM64 playtest APK measured 45,859,913 bytes. Physical-device performance and memory checks remain open. [ARM64 APK](https://github.com/hassanraza-ai/country_sim/actions/runs/48720469941/artifacts/16489767736)

## Build locally

Install the Godot 4.6.3 .NET editor and matching .NET export templates, the .NET 9 SDK for Android export, OpenJDK 17, Android SDK platform-tools, API 35, and build-tools 35.0.1. Configure the Java SDK and Android SDK paths in Godot's Editor Settings. [Godot Android export documentation](https://docs.godotengine.org/en/4.6/tutorials/export/exporting_for_android.html)

From the repository root, run the editor with the `Android Debug` preset. Set `godot_mono` to the path to the .NET editor executable.

```bash
"$godot_mono" --headless --path game --editor --import
"$godot_mono" --headless --path game --export-debug "Android Debug" /tmp/sovereign-debug.apk
adb install -r /tmp/sovereign-debug.apk
```

## Parallel playtest workflow result

All four API 35 emulator profiles passed touch, replay, save, and restart recovery at commit `216facf`. The slowest turn per profile ranged from 1.38 to 3.50 seconds, above the 500 ms target under software rendering. The compact ARM64 export and the standard emulator smoke test passed. [Playtest workflow](https://github.com/hassanraza-ai/country_sim/actions/runs/48931532330) · [Matrix results](https://github.com/hassanraza-ai/country_sim/actions/runs/48931532330/artifacts/16599110013) · [Standard Android smoke](https://github.com/hassanraza-ai/country_sim/actions/runs/48931520819)

## Physical device check

The signed ARM64 build for commit `fe4e9eb` includes the Brazilian Portuguese tutorial, immediate updates to the government agenda after diplomatic bookings, and environmental Sustainability scoring for The Green Transition. [Download the ARM64 playtest APK](https://github.com/hassanraza-ai/country_sim/actions/runs/48948321319/artifacts/16605323340)

Run S19 on three physical phones and one tablet. Record the model, Android version, RAM, display resolution, display and font settings, and APK commit for each device.

| Physical device | Model and Android version | Readability and input | Save and restart | Slowest turn | Issues |
|---|---|---|---|---|---|
| Phone 1 | Pending | Pending | Pending | Pending | |
| Phone 2 | Pending | Pending | Pending | Pending | |
| Phone 3 | Pending | Pending | Pending | Pending | |
| Tablet | Pending | Pending | Pending | Pending | |

1. Install the matching signed build, enable airplane mode, and confirm Wi-Fi is off. Record cold launch time and check the opening, tutorial, budget, and election screens for unreadable or clipped text. Repeat key screens with the system font enlarged.
2. Tap the Guide, select a province on the map, change a dropdown, scroll the turn report, and dismiss an overlay. Record any missed or overlapping targets.
3. End the first month, select **Tax increase**, and save. Force-stop the app, reopen it offline, and load the save. Confirm February, January's report, and the pending policy return. Complete the year and confirm that the election handover survives another process restart.
4. Capture turn times, save byte count, APK byte count, crash or stall evidence, and thermal or battery observations. Verify turns below 500 ms for the slice. Track the master targets of turns below 300 ms, saves below 2 MB, and an APK below 60 MB.
5. Record each finding with the device, build, reproduction, and severity. Retest resolved P0 and P1 issues on the affected devices before closing S19.

### The Green Transition on ARM64

1. Start The Green Transition and verify the three-month drought outlook on the Policies screen. Advance to late spring and open **Resource map**. Select North Farms and confirm that the cropland detail and national warning fit at the enlarged font setting.
2. Fund **Water meter replacement**. Compare the reservoir and food supply after the turn, then save and force-stop. Reopen offline and check that the installed water savings, month, and reservoir match the saved turn.
3. During a thermal fuel shortage, compare the trade forecasts with and without **Winter fuel landing slots** selected. Record the fuel imports and whether the changed industrial import allocation is readable before advancing the turn.

4. Compare the utility board’s standby and conservation options. Confirm the preview shows extra thermal capacity for the rental and lower utility demand for conservation. Check the rates and the dry-to-wet hydro range at the enlarged font setting.

5. Fund **Solar installation grants** and verify that the current month’s dispatch uses its existing panels. Save, restart offline, and check that the next forecast includes the new capacity. Open **Why?** and confirm that the renewable electricity chart lists wind, solar, and hydro separately.

6. Select **Thermal emissions standard**. Compare the trade forecast with the baseline and check that it shows emissions, domestic generation, and imports. Confirm the standard is visible in the settled power report after ending the turn.

7. Fund **Charge grid batteries** and save after the turn. Restart offline and confirm the stored charge and losses. During a grid shortage, check that the power report shows any energy returned to the grid.
8. Fund **Cooperative grain reserves** during a surplus. Check that grain purchases appear in the food report and that a subsequent domestic shortfall draws from the reserve before imports. Inspect both reserve histories in **Why?**.
9. Compare **Grid maintenance crews** and **Drip irrigation grants** in the Policies preview. Fund each in a different month. The following forecast should include the extra grid capacity or lower water use per unit of farm output. Save and reopen offline to check that both gains carry over.
10. Open **Why?** and check the charts for unmet electricity demand, power plant fuel imports by supplier, emissions per million residents, and emissions per 100 units of output. Check chart labels and source rows at the enlarged font setting.

Set `serial` to the device identifier shown by `adb devices` and `apk` to the local signed APK path. On the testing computer, collect the device settings and APK fingerprint. Run the same command again after changing the display or font size.

```bash
bash tools/android-device-info.sh "$serial" "$apk"
```

The signed debug build records elapsed turn time and bytes written to each manual slot. Start this capture before playing and keep the filtered output with the corresponding device notes.

```bash
adb -s "$serial" logcat -T 1 -s godot Godot |
  grep --line-buffered -E 'SOVEREIGN (turn resolved|manual save)'
```

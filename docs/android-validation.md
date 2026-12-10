# Android validation

The [Android workflow](../.github/workflows/android.yml) exports a signed debug APK with Godot 4.6.3 .NET and publishes it as `sovereign-android-debug` on the workflow run. The debug APK includes ARM64 for phones and x86-64 for the emulator. CI checks the APK signature and both engine binaries, and checks that the manifest omits the Internet permission.

The API 35 emulator launches the playable APK. A separate test APK opens the same dashboard and exercises tax selection, writing and loading a campaign, recovery after damage to the current save, deterministic continuation, and a full twelve-month run. The test fixture stays out of the playable APK.

The optional `offline_session=true` run paces a 45-minute campaign under airplane mode and uploads elapsed time, turn timings, the West Ridge result, and the election outcome. The [S18 playtest packet](s18-playtest.md) covers the physical-device session and participant evidence.

## Screen profiles

Dispatch the Android workflow with `device_matrix=true` to test three phone layouts and one tablet layout. The same API 35 x86-64 emulator runs them sequentially in airplane mode.

| Profile | Resolution | Density |
|---|---:|---:|
| Small phone | 720 × 1280 | 320 dpi |
| Standard phone | 1080 × 1920 | 420 dpi |
| Tall phone | 1080 × 2400 | 440 dpi |
| Tablet | 1600 × 2560 | 320 dpi |

The `sovereign-device-matrix` artifact contains an opening screenshot per profile and a results file with startup timings, APK sizes, completed save size, and the slowest measured turn. The capture waits for the first rendered dashboard frame and checks the screenshot dimensions and color variation. The turn measurement covers synchronous month resolution, dashboard updates, and checkpoint writes. The fixture checks that the opening controls fit, uses screen-coordinate clicks on the Guide and map, exercises recovery, and loads the completed handover from a fresh Android process. The emulator enforces a maximum turn time below 500 ms.

The same workflow publishes `sovereign-arm64-debug` for physical ARM64 phones and tablets. CI verifies the signature, ARM64 packaging, and offline manifest, and records its size alongside the universal debug APK.

The ANGLE matrix passed all four profiles on API 35. Every profile restored the completed campaign after a process restart and produced a 6,294-byte save. The rendered screenshots exposed a clipped save dialog on launch. The follow-up fixes the overlay anchors and adds bounds checks for the save dialog, tutorial, and Guide. [Rendered matrix](https://github.com/hassanraza-ai/country_sim/actions/runs/48552482253) · [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48552277489)

| Profile | Cold launch | Slowest turn |
|---|---:|---:|
| Small phone | 4,529 ms | 90.58 ms |
| Standard phone | 6,727 ms | 77.94 ms |
| Tall phone | 4,051 ms | 76.45 ms |
| Tablet | 3,620 ms | 75.79 ms |

The rendered-matrix build APKs measured 207,109,517 bytes for both architectures and 104,667,067 bytes for ARM64. The 60 MB target is tracked as a reference. APK size can exceed that target for playtesting. [Signed ARM64 APK](https://github.com/hassanraza-ai/country_sim/actions/runs/48552482253/artifacts/16409695403)

## Build locally

Install the Godot 4.6.3 .NET editor and matching .NET export templates, the .NET 9 SDK for Android export, OpenJDK 17, Android SDK platform-tools, API 35, and build-tools 35.0.1. Configure the Java SDK and Android SDK paths in Godot's Editor Settings. [Godot Android export documentation](https://docs.godotengine.org/en/4.6/tutorials/export/exporting_for_android.html)

From the repository root, run the editor with the `Android Debug` preset. Set `godot_mono` to the path to the .NET editor executable.

```bash
"$godot_mono" --headless --path game --editor --import
"$godot_mono" --headless --path game --export-debug "Android Debug" /tmp/sovereign-debug.apk
adb install -r /tmp/sovereign-debug.apk
```

## Physical device check

Run S19 on three physical phones and one tablet. Record the model, Android version, RAM, display resolution, display and font settings, and APK commit for each device.

1. Install the matching signed build, enable airplane mode, and confirm Wi-Fi is off. Record cold launch time and check the opening, tutorial, budget, and election screens for unreadable or clipped text. Repeat key screens with the system font enlarged.
2. Tap the Guide, select a province on the map, change a dropdown, scroll the turn report, and dismiss an overlay. Record any missed or overlapping targets.
3. End the first month, select **Tax increase**, and save. Force-stop the app, reopen it offline, and load the save. Confirm February, January's report, and the pending policy return. Complete the year and confirm that the election handover survives another process restart.
4. Capture turn times, save byte count, APK byte count, crash or stall evidence, and thermal or battery observations. Verify turns below 500 ms for the slice. Track the master targets of turns below 300 ms, saves below 2 MB, and an APK below 60 MB.
5. Record each finding with the device, build, reproduction, and severity. Retest resolved P0 and P1 issues on the affected devices before closing S19.

The signed debug build records elapsed turn time and bytes written to each manual slot. Start this capture before playing and keep the filtered output with the corresponding device notes. Set `serial` to the device identifier shown by `adb devices`.

```bash
adb -s "$serial" logcat -T 1 -s godot Godot |
  grep --line-buffered -E 'SOVEREIGN (turn resolved|manual save)'
```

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

The `sovereign-device-matrix` artifact contains an opening screenshot per profile and a results file with startup timings, APK sizes, completed save size, and the slowest measured turn. The turn measurement covers synchronous month resolution, dashboard updates, and checkpoint writes. The fixture checks that the opening controls fit, uses screen-coordinate clicks on the Guide and map, exercises recovery, and loads the completed handover from a fresh Android process. The emulator enforces a maximum turn time below 500 ms.

The same workflow publishes `sovereign-arm64-debug` for physical ARM64 phones and tablets. CI verifies the signature, ARM64 packaging, and offline manifest, and records its size alongside the universal debug APK.

Desktop verification measured a slowest dashboard turn of 24.56 ms and a 6,294-byte completed save. The first small-phone emulator run measured 25.15 ms and restored the election handover after a process restart. It measured the universal debug APK at 207,113,613 bytes, above the 60 MB target. This run covered one screen profile. [Desktop verification](https://github.com/hassanraza-ai/country_sim/actions/runs/48547959252) · [Small-phone emulator run](https://github.com/hassanraza-ai/country_sim/actions/runs/48548021388)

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

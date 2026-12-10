# Android validation

The [Android workflow](../.github/workflows/android.yml) exports a signed debug APK with Godot 4.6.3 .NET and publishes it as `sovereign-android-debug` on the workflow run. The debug APK includes ARM64 for phones and x86-64 for the emulator. CI checks the APK signature and both engine binaries, and checks that the manifest omits the Internet permission.

The API 35 emulator launches the playable APK. A separate test APK opens the same dashboard and exercises tax selection, writing and loading a campaign, recovery after damage to the current save, deterministic continuation, and a full twelve-month run. The test fixture stays out of the playable APK.

The optional `offline_session=true` run paces a 45-minute campaign under airplane mode and uploads elapsed time, turn timings, the West Ridge result, and the election outcome. The [S18 playtest packet](s18-playtest.md) covers the physical-device session and participant evidence.

## Build locally

Install the Godot 4.6.3 .NET editor and matching .NET export templates, the .NET 9 SDK for Android export, OpenJDK 17, Android SDK platform-tools, API 35, and build-tools 35.0.1. Configure the Java SDK and Android SDK paths in Godot's Editor Settings. [Godot Android export documentation](https://docs.godotengine.org/en/4.6/tutorials/export/exporting_for_android.html)

From the repository root, run the editor with the `Android Debug` preset. Set `godot_mono` to the path to the .NET editor executable.

```bash
"$godot_mono" --headless --path game --editor --import
"$godot_mono" --headless --path game --export-debug "Android Debug" /tmp/sovereign-debug.apk
adb install -r /tmp/sovereign-debug.apk
```

## Physical device check

On an ADB-authorized ARM64 phone, launch the APK offline. End the first month, select **Tax increase**, and save. Close and relaunch the app, then load the save. Confirm that February, January's report, and the pending policy return. Complete the year and check that **End Month** is disabled. Measure launch time, turn time, and battery use separately on the planned device matrix.

#!/usr/bin/env bash
set -euo pipefail

debug_apk=${1:?Pass the debug APK path}
smoke_apk=${2:?Pass the dashboard test APK path}
package=com.hassanraza.sovereign
test_package=$package.smoke

launch() {
    adb -e shell am start -W -a android.intent.action.MAIN -c android.intent.category.LAUNCHER "$1"
}

adb -e install -r "$debug_apk"
launch "$package"

for attempt in {1..20}; do
    pid=$(adb -e shell pidof "$package" || true)
    if [[ -n "$pid" ]] && adb -e logcat -d --pid "$pid" | grep -F 'Godot Engine' > /dev/null; then
        break
    fi
    if (( attempt == 20 )); then
        adb -e logcat -d -t 300
        exit 1
    fi
    sleep 2
done
adb -e shell pidof "$package"
adb -e shell am force-stop "$package"

adb -e install -r "$smoke_apk"
adb -e logcat -c
launch "$test_package"

for attempt in {1..30}; do
    logs=$(adb -e logcat -d)
    if [[ "$logs" == *"Dashboard smoke test passed."* ]]; then
        printf '%s\n' "Android dashboard save/load and backup recovery passed."
        exit 0
    fi
    sleep 2
done

adb -e logcat -d -t 300
exit 1

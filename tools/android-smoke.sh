#!/usr/bin/env bash
set -euo pipefail

debug_apk=${1:?Pass the debug APK path}
smoke_apk=${2:?Pass the dashboard test APK path}
package=com.hassanraza.sovereign
test_package=$package.smoke

launch() {
    adb -e logcat -c
    adb -e shell am start -W -a android.intent.action.MAIN -c android.intent.category.LAUNCHER "$1"
}

show_app_logs() {
    adb -e logcat -d -s godot Godot AndroidRuntime libc DEBUG
    adb -e logcat -d -s ActivityManager ActivityTaskManager | rg -F "$package" || true
}

wait_for_message() {
    local message=$1
    for attempt in {1..30}; do
        local logs
        logs=$(adb -e logcat -d -s godot Godot AndroidRuntime)
        if [[ "$logs" == *"$message"* ]]; then
            return 0
        fi
        sleep 2
    done

    printf 'Timed out waiting for "%s".\n' "$message" >&2
    show_app_logs
    return 1
}

adb -e install --no-incremental -r "$debug_apk"
launch "$package"
wait_for_message "SOVEREIGN dashboard ready."
adb -e shell pidof "$package"
adb -e shell am force-stop "$package"

adb -e install --no-incremental -r "$smoke_apk"
launch "$test_package"
wait_for_message "Dashboard smoke test passed."
printf '%s\n' "Android dashboard, bilateral trade, save/load recovery, and election passed."

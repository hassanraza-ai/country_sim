#!/usr/bin/env bash
set -euo pipefail

debug_apk=${1:?Pass the debug APK path}
smoke_apk=${2:?Pass the dashboard test APK path}
package=com.hassanraza.sovereign
test_package=$package.smoke
offline_session=${OFFLINE_SESSION:-0}
device_matrix=${DEVICE_MATRIX:-0}

launch() {
    adb -e logcat -c
    adb -e shell am start -W -a android.intent.action.MAIN -c android.intent.category.LAUNCHER "$1"
}

show_app_logs() {
    adb -e logcat -d -s godot Godot AndroidRuntime libc DEBUG
    adb -e logcat -d -s ActivityManager ActivityTaskManager | grep -F "$package" || true
}

wait_for_message() {
    local message=$1
    local limit=${2:-60}
    local interval=${3:-2}
    local evidence=${4:-}
    local deadline=$((SECONDS + limit))
    local previous_progress=''
    while (( SECONDS < deadline )); do
        local logs
        logs=$(adb -e logcat -d -s godot Godot AndroidRuntime)
        if [[ -n "$evidence" ]]; then
            local progress
            progress=$(grep -E 'Offline turn [0-9]+ resolved' <<< "$logs" | tail -1 || true)
            if [[ -n "$progress" && "$progress" != "$previous_progress" ]]; then
                printf '%s\n' "$progress" | tee -a "$evidence"
                previous_progress=$progress
            fi
            if [[ "$logs" == *"Offline campaign failed."* ]]; then
                show_app_logs
                return 1
            fi
        fi
        if [[ "$logs" == *"$message"* ]]; then
            if [[ -n "$evidence" ]]; then
                grep -F "$message" <<< "$logs" | tee -a "$evidence"
                if [[ "$(grep -Fc 'Offline turn ' "$evidence")" != 12 ]]; then
                    printf 'Offline session evidence is missing turn timings.\n' >&2
                    return 1
                fi
            fi
            return 0
        fi
        sleep "$interval"
    done

    printf 'Timed out waiting for "%s".\n' "$message" >&2
    show_app_logs
    return 1
}

enable_offline() {
    adb -e shell cmd connectivity airplane-mode enable
    adb -e shell svc wifi disable
    adb -e shell svc data disable
    [[ "$(adb -e shell settings get global airplane_mode_on | tr -d '\r')" == 1 ]]
    [[ "$(adb -e shell settings get global wifi_on | tr -d '\r')" == 0 ]]
}

capture_dashboard() {
    local path=$1 size=$2
    local attempt
    for attempt in {1..5}; do
        adb -e exec-out screencap -p > "$path"
        if /usr/bin/python3 - "$path" "$size" <<'PY'
import sys
from PIL import Image

path, resolution = sys.argv[1:]
expected_size = tuple(map(int, resolution.split("x")))
with Image.open(path) as screenshot:
    preview = screenshot.convert("RGB").resize((96, 96), Image.Resampling.NEAREST)
    sys.exit(screenshot.size != expected_size or preview.getcolors(maxcolors=16) is not None)
PY
        then
            return 0
        fi
        sleep 1
    done
    printf 'Could not capture a drawn dashboard at %s in %s.\n' "$size" "$path" >&2
    show_app_logs
    return 1
}

tap_matrix_control() {
    local target=$1 evidence=$2
    local coordinates acknowledgment="Android tap accepted $1"
    wait_for_message "Android tap $target " 60 1
    coordinates=$(adb -e logcat -d -s godot Godot | grep -oE "Android tap $target [0-9]+ [0-9]+$" | tail -1)
    local x y
    read -r _ _ _ x y <<< "$coordinates"
    local attempt deadline logs
    for attempt in 1 2 3; do
        logs=$(adb -e logcat -d -s godot Godot)
        if [[ "$logs" == *"$acknowledgment"* ]]; then
            return 0
        fi
        printf 'Android touchscreen tap: %s at %s,%s (attempt %s)\n' "$target" "$x" "$y" "$attempt" | tee -a "$evidence"
        adb -e shell input touchscreen tap "$x" "$y"
        deadline=$((SECONDS + 3))
        while (( SECONDS < deadline )); do
            logs=$(adb -e logcat -d -s godot Godot)
            if [[ "$logs" == *"$acknowledgment"* ]]; then
                return 0
            fi
            sleep 1
        done
    done
    wait_for_message "$acknowledgment" 8 1
}

verify_android_back() {
    wait_for_message "Android Back check ready."
    local attempt deadline logs
    for attempt in 1 2 3; do
        printf 'Android Back key (attempt %s)\n' "$attempt"
        adb -e shell input keyevent KEYCODE_BACK
        deadline=$((SECONDS + 4))
        while (( SECONDS < deadline )); do
            logs=$(adb -e logcat -d -s godot Godot)
            if [[ "$logs" == *"Dashboard Back navigation passed."* ]]; then
                return 0
            fi
            sleep 1
        done
    done
    adb -e shell dumpsys window | grep -E 'mCurrentFocus|mFocusedApp' || true
    wait_for_message "Dashboard Back navigation passed." 8 1
}

verify_replay_digest() {
    local logs digest
    logs=$(adb -e logcat -d -s godot Godot)
    digest=$(sed -n 's/.*Campaign replay SHA-256: \([a-f0-9]\{64\}\)$/\1/p' <<< "$logs")
    if [[ ! "$digest" =~ ^[a-f0-9]{64}$ || "$digest" != "${LINUX_REPLAY_DIGEST:?Missing Linux replay reference}" ]]; then
        printf 'Replay digest differs. Linux %s, Android %s.\n' "$LINUX_REPLAY_DIGEST" "$digest" >&2
        return 1
    fi
    printf 'Linux and Android campaign replay SHA-256 %s\n' "$digest"
}

verify_background_resume() {
    local before after
    wait_for_message "Android campaign ready to background." 90 1
    before=$(adb -e shell pidof "$test_package" | tr -d '\r')
    test -n "$before"
    adb -e shell input keyevent KEYCODE_HOME
    wait_for_message "Android campaign paused." 20 1
    adb -e shell am start -W -a android.intent.action.MAIN -c android.intent.category.LAUNCHER "$test_package"
    wait_for_message "Android campaign resumed with pending decisions." 20 1
    after=$(adb -e shell pidof "$test_package" | tr -d '\r')
    if [[ "$before" != "$after" ]]; then
        printf 'Android restarted the smoke process while resuming the campaign.\n' >&2
        return 1
    fi
    printf '%s\n' "Android Home and resume preserved the running campaign and its pending decisions."
}

run_device_matrix() {
    local directory="$RUNNER_TEMP/sovereign-device-matrix"
    local evidence="$directory/results.txt"
    local profile_details profile size density metrics
    local completed=0 slow_profiles=0
    local profiles=(
        'small-phone 720x1280 320'
        'standard-phone 1080x1920 420'
        'tall-phone 1080x2400 440'
        'tablet 1600x2560 320'
    )
    mkdir -p "$directory"
    enable_offline
    {
        printf 'Universal debug APK bytes %s\n' "$(wc -c < "$debug_apk")"
        if [[ -n "${MATRIX_PHONE_APK:-}" ]]; then
            printf 'ARM64 debug APK bytes %s\n' "$(wc -c < "$MATRIX_PHONE_APK")"
        fi
        printf 'Android API %s\n' "$(adb -e shell getprop ro.build.version.sdk | tr -d '\r')"
        printf 'ABI %s\n' "$(adb -e shell getprop ro.product.cpu.abi | tr -d '\r')"
        printf '%s\n' 'Airplane mode 1' 'Wi-Fi 0'
    } | tee "$evidence"

    for profile_details in "${profiles[@]}"; do
        read -r profile size density <<< "$profile_details"
        printf '\n%s, %s at %s dpi\n' "$profile" "$size" "$density" | tee -a "$evidence"
        adb -e shell wm size "$size"
        adb -e shell wm density "$density"

        launch "$package" | tee -a "$evidence"
        wait_for_message "SOVEREIGN dashboard frame drawn."
        capture_dashboard "$directory/$profile.png" "$size"
        adb -e shell am force-stop "$package"

        adb -e shell pm clear "$test_package"
        launch "$test_package"
        verify_android_back
        tap_matrix_control guide "$evidence"
        tap_matrix_control close-guide "$evidence"
        tap_matrix_control province "$evidence"
        # Software rendering can take several minutes to draw the 144 benchmark frames.
        wait_for_message "Dashboard smoke test passed." 300
        adb -e exec-out run-as "$test_package" cat files/profile-map.png > "$directory/$profile-map.png"
        test -s "$directory/$profile-map.png"
        metrics=$(adb -e logcat -d -s godot Godot | grep -F 'Dashboard performance:')
        printf '%s\n' "$metrics" | tee -a "$evidence"
        adb -e logcat -d -s godot Godot | grep -E 'Dashboard (turn worker|slowest turn):' | tee -a "$evidence"
        adb -e logcat -d -s godot Godot | grep -F 'Campaign snapshot performance:' | tee -a "$evidence"
        verify_replay_digest | tee -a "$evidence"
        adb -e logcat -d -s godot Godot | grep -F 'Playable view performance: province map;' | tee -a "$evidence"
        adb -e logcat -d -s godot Godot | grep -F 'Playable view performance: metric chart;' | tee -a "$evidence"
        if ! [[ "$metrics" =~ slowest\ ([0-9]+)\.[0-9]+\ ms\; ]]; then
            printf 'The %s run did not report a valid turn time.\n' "$profile" >&2
            return 1
        fi
        if (( BASH_REMATCH[1] >= 500 )); then
            printf 'The %s run exceeded the 500 ms turn target.\n' "$profile" | tee -a "$evidence"
            ((slow_profiles += 1))
        fi
        adb -e shell am force-stop "$test_package"
        launch "$test_package"
        tap_matrix_control recover-handover "$evidence"
        wait_for_message "Dashboard process restart restored the handover."
        adb -e exec-out run-as "$test_package" cat files/profile-recovery.png > "$directory/$profile-recovery.png"
        test -s "$directory/$profile-recovery.png"
        printf '%s\n' "Process restart restored the completed campaign." | tee -a "$evidence"
        adb -e shell am force-stop "$test_package"
        ((completed += 1))
    done
    printf '\nCompleted emulator profiles: %d/%d\n' "$completed" "${#profiles[@]}" | tee -a "$evidence"
    printf 'Profiles exceeding the 500 ms turn target: %d\n' "$slow_profiles" | tee -a "$evidence"
    (( slow_profiles == 0 ))
}

adb -e shell settings put secure immersive_mode_confirmations confirmed

adb -e install --no-incremental -r "$debug_apk"
launch "$package"
wait_for_message "SOVEREIGN dashboard ready."
adb -e shell pidof "$package"
adb -e shell am force-stop "$package"

adb -e install --no-incremental -r "$smoke_apk"
adb -e shell pm clear "$test_package"
if [[ "$offline_session" == 1 ]]; then
    evidence="$RUNNER_TEMP/sovereign-offline-session.txt"
    adb -e shell svc power stayon true
    enable_offline
    {
        printf '%s\n' 'Android emulator offline session'
        printf 'Airplane mode %s\n' "$(adb -e shell settings get global airplane_mode_on | tr -d '\r')"
        printf 'Wi-Fi %s\n' "$(adb -e shell settings get global wifi_on | tr -d '\r')"
        printf 'API %s\n' "$(adb -e shell getprop ro.build.version.sdk | tr -d '\r')"
        printf 'ABI %s\n' "$(adb -e shell getprop ro.product.cpu.abi | tr -d '\r')"
    } | tee "$evidence"
    launch "$test_package"
    wait_for_message "Offline campaign passed." 2850 10 "$evidence"
elif [[ "$device_matrix" == 1 ]]; then
    run_device_matrix
else
    launch "$test_package"
    verify_android_back
    verify_background_resume
    wait_for_message "Dashboard smoke test passed."
    adb -e logcat -d -s godot Godot | grep -E 'Dashboard (performance|turn worker):|Campaign snapshot performance:|Synthetic 8 MiB save:'
    verify_replay_digest
    adb -e shell am force-stop "$test_package"
    launch "$test_package"
    wait_for_message "Dashboard process restart restored the handover."
    printf '%s\n' "Android dashboard, bilateral trade, save recovery, election, and process restart passed."
fi

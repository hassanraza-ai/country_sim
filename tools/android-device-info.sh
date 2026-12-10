#!/usr/bin/env bash
set -euo pipefail

if (( $# != 2 )); then
    printf 'Usage: %s <adb-device-serial> <playtest-apk>\n' "$0" >&2
    exit 2
fi

serial=$1
apk=$2
if [[ ! -f "$apk" || ! -r "$apk" ]]; then
    printf 'Could not read the playtest APK at %s.\n' "$apk" >&2
    exit 2
fi

device=(adb -s "$serial")
if [[ "$("${device[@]}" get-state)" != device ]]; then
    printf 'The selected Android device must be connected and authorized for ADB.\n' >&2
    exit 1
fi

apk_bytes=$(wc -c < "$apk")
apk_checksum=$(sha256sum < "$apk")
printf 'APK bytes: %s\nAPK SHA-256: %s\n' "$apk_bytes" "${apk_checksum%% *}"

"${device[@]}" shell '
    printf "Model: %s\n" "$(getprop ro.product.model)"
    printf "Android: %s (API %s)\n" "$(getprop ro.build.version.release)" "$(getprop ro.build.version.sdk)"
    printf "ABI: %s\n" "$(getprop ro.product.cpu.abi)"
    grep -m 1 "^MemTotal:" /proc/meminfo
    wm size
    wm density
    printf "Font scale: %s\n" "$(settings get system font_scale)"
    printf "Airplane mode: %s\n" "$(settings get global airplane_mode_on)"
    printf "Wi-Fi: %s\n" "$(settings get global wifi_on)"
' | tr -d '\r'

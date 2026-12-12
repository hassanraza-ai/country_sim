#!/usr/bin/env bash
set -euo pipefail

release=${1:-4.6.3-stable}
archive="Godot_v${release}_mono_linux_x86_64"
curl --fail --silent --show-error --location --retry 2 \
  "https://github.com/godotengine/godot-builds/releases/download/$release/$archive.zip" \
  --output "$RUNNER_TEMP/godot.zip"
unzip -q "$RUNNER_TEMP/godot.zip" -d "$RUNNER_TEMP/godot"
editor=$(find "$RUNNER_TEMP/godot" -type f -name 'Godot_*_mono_linux*64' -executable -print -quit)
test -n "$editor"
printf 'GODOT_EDITOR=%s\n' "$editor" >> "$GITHUB_ENV"
rm "$RUNNER_TEMP/godot.zip"

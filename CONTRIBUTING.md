# Contributing to SOVEREIGN

Use the [development checklist](docs/development-checklist.md) to find the current acceptance criteria. Record the checklist ID in the branch or commit summary and keep each change small enough to verify independently. Work in a branch based on the current `main` and keep unrelated changes in separate commits.

Follow [.editorconfig](.editorconfig) and the existing style in the core, game, and data files. Simulation rules live in the engine-independent core. Godot presents the published campaign state, collects decisions, and manages input and local saves. When changing a rule that affects deterministic replay or save compatibility, keep previous saves readable and document the new rule version in the [save format decision](docs/adr/0003-save-format.md).

The shared build enables the .NET SDK analyzers for the core, game, tests, and tools. Verify runs on pushes and pull requests, and changes to the shared build settings also trigger the Android smoke check on main. Find current validation, active work, and the next gates on the [project board](docs/project-board.md).

Run the repository checks from the project root.

```sh
./tools/verify.sh
```

The Verify workflow runs the core checks, Godot dashboard smoke test, and a short offline replay on pushes and pull requests. The Playtest checks workflow runs benchmarks, balance sweeps, rendering measurements, and screenshots nightly. [Verify workflow](.github/workflows/verify.yml) · [Playtest checks workflow](.github/workflows/playtest.yml)

Dispatch Playtest checks on the branch or tag you want testers to receive. It runs the desktop checks and builds the signed ARM64 APK alongside the four-profile Android matrix. For a standard Android smoke test, use the Android workflow. It also runs automatically when Android-related changes reach `main`. Link evidence for each completed checklist item. [Android workflow](.github/workflows/android.yml)

Use the bug report or playtest feedback template to record findings. Share the build, scenario, device, and steps needed to see the issue. Use anonymous codes for participant notes. The [offline playtest protocol](docs/s18-playtest.md) defines the session evidence and device checks.

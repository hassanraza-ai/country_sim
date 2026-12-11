# Contributing to SOVEREIGN

Use the [development checklist](docs/development-checklist.md) to find the current acceptance criteria. Record the checklist ID in the branch or commit summary and keep each change small enough to verify independently. Work in a branch based on the current `main` and keep unrelated changes in separate commits.

Follow [.editorconfig](.editorconfig) and the existing style in the core, game, and data files. Simulation rules live in the engine-independent core. Godot presents the published campaign state, collects decisions, and manages input and local saves. When changing a rule that affects deterministic replay or save compatibility, keep previous saves readable and document the new rule version in the [save format decision](docs/adr/0003-save-format.md).

Run the repository checks from the project root.

```sh
./tools/verify.sh
```

The [Verify workflow](.github/workflows/verify.yml) also exercises the Godot dashboard, offline fixture, benchmarks, and reproducible balance sweep. For changes that affect Android play, use the [Android workflow](.github/workflows/android.yml) for APK export, launch, and checkpoint recovery. Link evidence for each completed checklist item.

Use the bug report or playtest feedback template to record findings. Share the build, scenario, device, and steps needed to see the issue. Use anonymous codes for participant notes. The [offline playtest protocol](docs/s18-playtest.md) defines the session evidence and device checks.

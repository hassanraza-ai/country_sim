# Technical spikes

The [Verify workflow](../.github/workflows/verify.yml) runs these measurements with warm-ups and records the results in its job log. GitHub's Linux runner provides a repeatable environment for finding large regressions. Physical Android measurements remain a separate gate.

| Workload | Measurement | Scope |
| --- | --- | --- |
| Monthly economy | Median and maximum over twelve turns of 200 independent eight-sector campaigns, executed sequentially | The economy kernel runs without the game engine. Inter-country trade, AI, and other world systems still need a full-world benchmark. |
| Large save | Median and maximum encode/write and read/verify over seven iterations | A synthetic 8 MiB MessagePack input uses seeded high-entropy data. The test includes zstd, SHA-256, file I/O, and a synchronous flush. |
| Map and chart | Median and 95th-percentile frame interval across 240 measured frames | The renderer pans and zooms one mesh of 3,500 synthetic provinces while updating a 120-point chart. It uses Linux software graphics in CI. |

To reproduce the headless benchmarks from the repository root, run:

```sh
dotnet build tools/benchmarks/Sovereign.Benchmarks.csproj -c Release -m:1 --disable-build-servers
dotnet tools/benchmarks/bin/Release/net8.0/Sovereign.Benchmarks.dll
```

Open `tools/rendering/project.godot` in Godot and run the project to inspect the map and chart. To measure the frame intervals on a workstation, use the matching Godot .NET editor executable with a graphical display:

```sh
"$godot_mono" --path tools/rendering --audio-driver Dummy -- --measure-rendering
```

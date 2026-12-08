# Keep the simulation in an engine-independent C# library

Use C# 12 and target .NET 8 for the core so it can share types with the Godot .NET client and run headless for tests and balancing. The client submits decisions and reads immutable snapshots. This keeps Godot types, scene state, and frame timing outside the simulation.

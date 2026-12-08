# Use versioned MessagePack saves with zstd compression

Harbor Recovery writes a four-byte `SVRN` signature, a one-byte version, a SHA-256 checksum of the compressed payload, and a zstd frame containing MessagePack. Version 1 stores the scenario ID, seed, pending tax policy, and list of resolved tax policies. Replaying at most twelve turns restores the calendar, budget, debt, and monthly report from validated choices.

Version 1 is bound to the current scenario data and simulation rules. Changes to those rules need a versioned replay path or a save migration before the new rules can resume a version 1 campaign. Before longer campaigns, benchmark storing world snapshots against replay and measure the full-world mobile save targets.

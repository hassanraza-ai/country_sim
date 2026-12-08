# Use versioned MessagePack saves with zstd compression

Harbor Recovery writes a four-byte `SVRN` signature, a one-byte version, a SHA-256 checksum of the compressed payload, and a zstd frame containing MessagePack. Version 1 stores the scenario ID, seed, pending tax policy, and list of resolved tax policies. Replaying at most twelve turns restores the calendar, budget, debt, and monthly report from validated choices.

Version 2 uses the same payload layout and identifies campaigns that use the sector economy. Version 3 adds group approval and the election using the same layout. Version 1 and 2 campaigns keep their original rules when resumed and re-saved. Each version is bound to its scenario data and simulation rules. Before longer campaigns, benchmark storing world snapshots against replay and measure the full-world mobile save targets.

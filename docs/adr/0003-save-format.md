---
status: proposed
---

# Use versioned MessagePack saves with zstd compression

The intended save format is a versioned MessagePack payload compressed with zstd and stored behind a header with identification and an integrity checksum. This gives the project control over schema evolution and supports the mobile size target. Benchmark encode, decode, file size, and the Android build before adopting the format. Keep JSON as the diagnostic export option.

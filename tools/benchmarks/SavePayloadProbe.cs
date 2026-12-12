using System.Buffers;
using System.Diagnostics;
using System.Security.Cryptography;
using MessagePack;
using ZstdSharp;

namespace Sovereign.Diagnostics;

internal static class SavePayloadProbe
{
    private const int RowCount = 16_384;
    private const int RowSize = 509;
    // Three framing bytes per row and a three-byte array header.
    private const int PayloadBytes = 8 * 1024 * 1024 + 3;

    public static (long FileBytes, double[] Saves, double[] Loads) Measure(string directory, int samples)
    {
        var rows = new byte[RowCount * RowSize];
        new Random(2025).NextBytes(rows);
        var saves = new double[samples];
        var loads = new double[samples];
        string path = Path.Combine(directory, $"sovereign-save-probe-{Guid.NewGuid():N}.tmp");
        try
        {
            for (int sample = -1; sample < samples; sample++)
            {
                long start = Stopwatch.GetTimestamp();
                Write(path, rows);
                double saveTime = Stopwatch.GetElapsedTime(start).TotalMilliseconds;

                start = Stopwatch.GetTimestamp();
                Read(path, rows);
                double loadTime = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                if (sample >= 0)
                {
                    saves[sample] = saveTime;
                    loads[sample] = loadTime;
                }
            }
            return (new FileInfo(path).Length, saves, loads);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static void Write(string path, byte[] rows)
    {
        var buffer = new ArrayBufferWriter<byte>(PayloadBytes);
        var writer = new MessagePackWriter(buffer);
        writer.WriteArrayHeader(RowCount);
        for (int index = 0; index < RowCount; index++)
            writer.Write(rows.AsSpan(index * RowSize, RowSize));
        writer.Flush();
        if (buffer.WrittenCount != PayloadBytes)
            throw new InvalidDataException("The save probe payload size changed.");

        using var compressor = new Compressor();
        var compressed = compressor.Wrap(buffer.WrittenSpan);
        using var stream = new FileStream(path, FileMode.Create);
        stream.Write(SHA256.HashData(compressed));
        stream.Write(compressed);
        stream.Flush(flushToDisk: true);
    }

    private static void Read(string path, byte[] rows)
    {
        byte[] file = File.ReadAllBytes(path);
        Span<byte> compressed = file.AsSpan(SHA256.HashSizeInBytes);
        if (!SHA256.HashData(compressed).AsSpan().SequenceEqual(file.AsSpan(0, SHA256.HashSizeInBytes)))
            throw new InvalidDataException("The save probe checksum did not match.");

        using var decompressor = new Decompressor();
        byte[] unpacked = decompressor.Unwrap(compressed, maxDecompressedSize: PayloadBytes).ToArray();
        var reader = new MessagePackReader(unpacked);
        if (reader.ReadArrayHeader() != RowCount)
            throw new InvalidDataException("The save probe row count did not match.");

        for (int index = 0; index < RowCount; index++)
        {
            if (reader.ReadBytes() is not { IsSingleSegment: true } row ||
                !row.FirstSpan.SequenceEqual(rows.AsSpan(index * RowSize, RowSize)))
                throw new InvalidDataException($"The save probe differed at row {index}.");
        }
        if (!reader.End)
            throw new InvalidDataException("The save probe contained trailing data.");
    }
}

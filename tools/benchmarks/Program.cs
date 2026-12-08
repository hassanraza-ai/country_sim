using System.Buffers;
using System.Diagnostics;
using System.Security.Cryptography;
using MessagePack;
using Sovereign.Core;
using ZstdSharp;

const int countryCount = 200;
const int months = 12;
const int rowCount = 16_384;
const int rowSize = 509;
const int fileIterations = 7;

Console.WriteLine($"{Environment.OSVersion} · .NET {Environment.Version} · {Environment.ProcessorCount} logical processors");
ResolveCampaigns();
var ticks = ResolveCampaigns();
Console.WriteLine($"Economy, trade, and politics · {countryCount} independent campaigns · {months} monthly samples");
Report("Monthly campaign", ticks);

// Binary rows have three bytes of MessagePack framing each. The array header brings this to 8 MiB + 3 bytes.
var rows = new byte[rowCount * rowSize];
new Random(2025).NextBytes(rows);
string path = Path.GetTempFileName();
try
{
    SavePayload();
    ReadPayload();
    var saves = new double[fileIterations];
    var loads = new double[fileIterations];
    for (int sample = 0; sample < fileIterations; sample++)
    {
        long start = Stopwatch.GetTimestamp();
        SavePayload();
        saves[sample] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;

        start = Stopwatch.GetTimestamp();
        ReadPayload();
        loads[sample] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }

    Console.WriteLine($"Synthetic 8 MiB MessagePack payload · {new FileInfo(path).Length:N0} bytes on disk");
    Report("Encode, compress, and sync", saves);
    Report("Read, decompress, and verify", loads);
}
finally
{
    File.Delete(path);
}

static double[] ResolveCampaigns()
{
    var campaigns = new Campaign[countryCount];
    for (int country = 0; country < countryCount; country++)
        campaigns[country] = new Campaign((ulong)country + 2025);

    var samples = new double[months];
    for (int month = 0; month < samples.Length; month++)
    {
        long start = Stopwatch.GetTimestamp();
        foreach (Campaign campaign in campaigns)
            campaign.EndMonth((TaxPolicy)(month % 3));
        samples[month] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }

    return samples;
}

void SavePayload()
{
    var buffer = new ArrayBufferWriter<byte>(rows.Length + 3 * rowCount + 3);
    var writer = new MessagePackWriter(buffer);
    writer.WriteArrayHeader(rowCount);
    for (int index = 0; index < rowCount; index++)
        writer.Write(rows.AsSpan(index * rowSize, rowSize));
    writer.Flush();

    using var compressor = new Compressor();
    var compressed = compressor.Wrap(buffer.WrittenSpan);
    using var stream = new FileStream(path, FileMode.Create);
    stream.Write(SHA256.HashData(compressed));
    stream.Write(compressed);
    stream.Flush(flushToDisk: true);
}

void ReadPayload()
{
    byte[] file = File.ReadAllBytes(path);
    Span<byte> compressed = file.AsSpan(SHA256.HashSizeInBytes);
    if (!SHA256.HashData(compressed).AsSpan().SequenceEqual(file.AsSpan(0, SHA256.HashSizeInBytes)))
        throw new InvalidDataException("The benchmark save checksum did not match.");

    using var decompressor = new Decompressor();
    byte[] unpacked = decompressor.Unwrap(compressed, maxDecompressedSize: 8 * 1024 * 1024 + 3).ToArray();
    var reader = new MessagePackReader(unpacked);
    if (reader.ReadArrayHeader() != rowCount)
        throw new InvalidDataException("The benchmark save row count did not match.");

    for (int index = 0; index < rowCount; index++)
    {
        if (reader.ReadBytes() is not { IsSingleSegment: true } row ||
            !row.FirstSpan.SequenceEqual(rows.AsSpan(index * rowSize, rowSize)))
            throw new InvalidDataException($"The benchmark save differed at row {index}.");
    }

    if (!reader.End)
        throw new InvalidDataException("The benchmark save contained unexpected data.");
}

static void Report(string label, double[] samples)
{
    Array.Sort(samples);
    Console.WriteLine($"{label} · median {(samples[(samples.Length - 1) / 2] + samples[samples.Length / 2]) / 2:F2} ms · max {samples[^1]:F2} ms");
}

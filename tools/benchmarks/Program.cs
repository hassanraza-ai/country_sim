using System.Buffers;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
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
BenchmarkMonthlyPhases();
BenchmarkIntermediateInputs();
BenchmarkWorldSnapshot();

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

static void BenchmarkMonthlyPhases()
{
    var phases = new (MonthlyPhase Phase, string Label)[]
    {
        (MonthlyPhase.Decisions, "Decision checks, event choices, diplomacy and conflict"),
        (MonthlyPhase.DomesticSettlement, "Domestic economy, trade and accounts"),
        (MonthlyPhase.Politics, "Politics and election"),
        (MonthlyPhase.ForeignEconomies, "Foreign economies"),
        (MonthlyPhase.Publication, "Events, metrics and snapshot publication"),
    };
    var samples = phases.Select(_ => new double[countryCount * months]).ToArray();
    var unprofiled = new Campaign(2025);
    CampaignDecision idle = new(TaxPolicy.Baseline);
    Span<long> elapsed = stackalloc long[(int)MonthlyPhase.Count];
    for (int run = 0; run < countryCount; run++)
    {
        var profiled = new Campaign((ulong)run + 2025);
        for (int month = 0; month < months; month++)
        {
            var decision = new CampaignDecision((TaxPolicy)(month % 3));
            profiled.AdvanceMonth(decision, elapsed);
            for (int phase = 0; phase < phases.Length; phase++)
                samples[phase][run * months + month] =
                    Stopwatch.GetElapsedTime(0, elapsed[(int)phases[phase].Phase]).TotalMicroseconds;

            if (run == 0)
                unprofiled.AdvanceMonth(decision);
        }

        if (run == 0 && !CampaignSave.Write(profiled, idle).AsSpan().SequenceEqual(CampaignSave.Write(unprofiled, idle)))
            throw new InvalidDataException("Phase timing changed the campaign save.");
    }

    Console.WriteLine($"Harbor Recovery phase timing · {countryCount * months:N0} turns · {unprofiled.World.Countries.Length} countries per campaign");
    for (int phase = 0; phase < phases.Length; phase++)
    {
        double[] values = samples[phase];
        Array.Sort(values);
        double median = (values[(values.Length - 1) / 2] + values[values.Length / 2]) / 2;
        double p95 = values[(int)Math.Ceiling(values.Length * 0.95) - 1];
        Console.WriteLine($"{phases[phase].Label} · median {median:F2} µs · p95 {p95:F2} µs");
    }
}

static void BenchmarkIntermediateInputs()
{
    using var catalog = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "launch-sectors-v1.json")));
    var sectors = catalog.RootElement.GetProperty("sectors").EnumerateArray().ToArray();
    string[] sectorIds = sectors.Select(sector => sector.GetProperty("id").GetString()!).ToArray();
    if (sectorIds.Length != 20 || sectorIds.Distinct(StringComparer.Ordinal).Count() != 20)
        throw new InvalidDataException("The benchmark needs 20 unique launch sector IDs.");

    InputRequirement[] inputs =
    [
        new("UTL", "AGR", 0.1m), new("AGR", "FOD", 0.7m), new("FOD", "HOR", 0.25m),
        new("OIL", "UTL", 0.4m), new("OIL", "TRA", 0.3m), new("UTL", "MIN", 0.2m),
        new("UTL", "CHM", 0.4m), new("MIN", "CHM", 0.1m), new("MIN", "MET", 0.5m),
        new("CHM", "ELE", 0.15m), new("MET", "AUT", 0.3m), new("MET", "CON", 0.2m),
        new("MET", "MAC", 0.4m), new("ELE", "AUT", 0.2m), new("ELE", "ICT", 0.1m),
        new("MAN", "TRD", 0.4m), new("TRA", "TRD", 0.1m), new("ICT", "FIN", 0.15m),
        new("ICT", "GOV", 0.1m), new("CON", "ART", 0.04m), new("TRA", "OTH", 0.1m),
    ];
    var random = new Random(2025);
    var models = Enumerable.Range(0, countryCount)
        .Select(_ => sectorIds.Select(id => new ProductionSector(
            id, random.Next(50, 150), random.Next(0, 45))).ToArray()).ToArray();
    int bottlenecks = 0;
    foreach (var model in models)
    {
        foreach (var row in IntermediateProduction.Settle(model, inputs))
        {
            var opening = model.Single(sector => sector.Id == row.Id);
            if (row.UnusedStock < 0 || row.Output > opening.PlannedOutput || row.UnusedStock + row.InputUsed != opening.InputStock)
                throw new InvalidDataException("Intermediate production failed conservation in the benchmark.");
            if (row.LimitingInput is not null)
                bottlenecks++;
        }
    }
    if (bottlenecks == 0)
        throw new InvalidDataException("The inventory workload did not exercise any input constraints.");

    var samples = new double[months];
    for (int month = 0; month < months; month++)
    {
        long start = Stopwatch.GetTimestamp();
        foreach (var model in models)
            IntermediateProduction.Settle(model, inputs);
        samples[month] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
    }
    Console.WriteLine($"Synthetic intermediate allocation · {countryCount} countries · {sectorIds.Length} sectors · " +
        $"{inputs.Length} input requirements · {bottlenecks} constrained outputs");
    Report("Intermediate supply and production", samples);

    var tradedSectors = sectors.Where(sector => sector.GetProperty("tradability").GetString() != "no")
        .Select(sector => sector.GetProperty("id").GetString()!).ToHashSet(StringComparer.Ordinal);
    IntegratedWorldBenchmark.Run(countryCount, months, sectorIds, tradedSectors, inputs);
}

static void BenchmarkWorldSnapshot()
{
    var campaign = new Campaign(2025);
    campaign.ScheduleConflictOrder(new DateOnly(2025, 4, 15), ConflictOrder.SeekCeasefire);
    campaign.ScheduleDiplomacy(new DateOnly(2025, 12, 1), new(new CountryId(2), DiplomaticAction.StateVisit));
    for (int month = 0; month < 10; month++)
        campaign.EndMonth(TaxPolicy.Baseline);
    var pending = new CampaignDecision(TaxPolicy.Increase, PolicyId: 1, Outreach: CampaignAction.BudgetDebate,
        Ministers: new(Finance: 1));
    var saves = new double[fileIterations];
    var loads = new double[fileIterations];
    string snapshotPath = Path.GetTempFileName();
    try
    {
        for (int sample = -1; sample < fileIterations; sample++)
        {
            long start = Stopwatch.GetTimestamp();
            byte[] file = CampaignSave.Write(campaign, pending);
            using (var stream = new FileStream(snapshotPath, FileMode.Create))
            {
                stream.Write(file);
                stream.Flush(flushToDisk: true);
            }
            double saveTime = Stopwatch.GetElapsedTime(start).TotalMilliseconds;

            start = Stopwatch.GetTimestamp();
            var restored = CampaignSave.Read(File.ReadAllBytes(snapshotPath));
            double loadTime = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            if (restored.Campaign.Snapshot != campaign.Snapshot || restored.PendingDecision != pending ||
                restored.Campaign.World.Countries.Length != campaign.World.Countries.Length ||
                !restored.Campaign.World.DiplomaticSchedule.SequenceEqual(campaign.World.DiplomaticSchedule))
                throw new InvalidDataException("The benchmark world snapshot did not round-trip.");
            if (sample >= 0)
            {
                saves[sample] = saveTime;
                loads[sample] = loadTime;
            }
        }

        Console.WriteLine($"Harbor Recovery snapshot · {campaign.World.Countries.Length} countries · " +
            $"{campaign.Snapshot.MonthsResolved} settled turns · {new FileInfo(snapshotPath).Length:N0} bytes on disk");
        Report("Campaign snapshot encode, compress, and sync", saves);
        Report("Campaign snapshot read, verify, and restore", loads);
    }
    finally
    {
        File.Delete(snapshotPath);
    }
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

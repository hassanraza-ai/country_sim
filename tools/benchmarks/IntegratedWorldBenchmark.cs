using System.Diagnostics;
using System.Security.Cryptography;
using Sovereign.Core;

internal static class IntegratedWorldBenchmark
{
    private static readonly CountryId Player = new(1);
    private static readonly AiBalance AiRules = BalanceRules.V1.Ai;

    private sealed record SectorSetup(int Index, ProductionSector Opening, decimal Demand);

    private sealed class Country(CountrySnapshot snapshot, SectorSetup[] sectors, InputRequirement[] requirements)
    {
        public CountrySnapshot Snapshot { get; set; } = snapshot;
        public SectorSetup[] Sectors { get; } = sectors;
        public InputRequirement[] Requirements { get; } = requirements;
        public decimal OpeningOutput { get; } = (decimal)snapshot.AiEconomy!.MonthlyOutput;
        public decimal UnmetShare { get; set; }
    }

    private readonly record struct MarketPosition(
        decimal Output, decimal Demand, decimal Imports = 0, decimal Exports = 0)
    {
        public decimal Unmet => Math.Max(0, Demand - Output) - Imports;
        public decimal Available => Math.Max(0, Output - Demand) - Exports;
    }

    private readonly record struct MonthResult(int Updates, int Shipments, decimal Traded, decimal Unmet);

    public static void Run(int countryCount, int months, string[] sectorIds, HashSet<string> tradedSectors,
        InputRequirement[] requirements)
    {
        var phases = new (string Name, double[] Samples)[]
        {
            ("World tick", new double[months]),
            ("Fidelity schedule", new double[months]),
            ("AI economy and policy", new double[months]),
            ("Intermediate production", new double[months]),
            ("Shared goods market", new double[months]),
        };

        var roster = Enumerable.Range(1, countryCount).Select(id => new FidelityInput(new(id),
            id is >= 2 and <= 10 ? FidelityReason.GreatPower :
            id is >= 11 and <= 20 ? FidelityReason.Scenario :
            id is >= 21 and <= 60 ? FidelityReason.MajorEconomy : FidelityReason.None)).ToArray();
        var openingPlan = WorldFidelity.Plan(Player, 0, roster);
        var regional = new[] { "AGR", "MIN", "OIL", "FOD", "UTL", "MAN", "TRD", "CON" };
        var aggregate = new[] { "AGR", "MIN", "OIL", "UTL" };
        var marketSectors = sectorIds.Select((id, index) => (id, index))
            .Where(sector => tradedSectors.Contains(sector.id)).Select(sector => sector.index).ToArray();

        var (reference, referenceDigest) = Simulate();
        var (measured, measuredDigest) = Simulate(measure: true);
        if (!reference.SequenceEqual(measured) || referenceDigest != measuredDigest)
            throw new InvalidDataException("The timed world simulation diverged from its untimed replay.");
        if (measured.Any(month => month.Shipments == 0 || month.Traded == 0 || month.Unmet == 0))
            throw new InvalidDataException("The market fixture needs both trade and unmet demand in each month.");

        Console.WriteLine($"Integrated world fixture · {countryCount} synthetic countries · {months} measured months · " +
            $"{openingPlan.Count(tick => tick.Tier == FidelityTier.Full)} full, " +
            $"{openingPlan.Count(tick => tick.Tier == FidelityTier.Regional)} regional, " +
            $"{openingPlan.Count(tick => tick.Tier == FidelityTier.Aggregate)} aggregate");
        Console.WriteLine($"  Monthly country updates {measured.Min(month => month.Updates)}–{measured.Max(month => month.Updates)} · " +
            $"{measured.Sum(month => month.Shipments):N0} shipments · {measured.Sum(month => month.Traded):F2} units traded · " +
            $"{measured.Sum(month => month.Unmet):F2} units of unmet demand · replay SHA-256 {measuredDigest}");
        foreach (var (name, samples) in phases)
        {
            Array.Sort(samples);
            double median = (samples[(samples.Length - 1) / 2] + samples[samples.Length / 2]) / 2;
            double p95 = samples[(int)Math.Ceiling(samples.Length * 0.95) - 1];
            Console.WriteLine($"  {name} · median {median:F2} ms · p95 {p95:F2} ms · max {samples[^1]:F2} ms");
        }

        (MonthResult[] Results, string Digest) Simulate(bool measure = false)
        {
            var random = new Random(2025);
            var countries = openingPlan.Select(tick =>
            {
                var ids = tick.Tier switch
                {
                    FidelityTier.Regional => regional,
                    FidelityTier.Aggregate => aggregate,
                    _ => sectorIds,
                };
                var sectors = ids.Select(id => new SectorSetup(Array.IndexOf(sectorIds, id),
                    new ProductionSector(id, random.Next(50, 150), random.Next(12, 90)), random.Next(30, 100)))
                    .OrderBy(sector => sector.Opening.Id, StringComparer.Ordinal).ToArray();
                int countryId = tick.Country.Value;
                var snapshot = new CountrySnapshot(tick.Country, $"S{countryId:000}", $"Synthetic country {countryId}",
                    1_000_000, null, new AiEconomySnapshot(random.Next(70, 170), random.Next(40, 350),
                        random.Next(0, 20) / 1000d, AiEconomicPolicy.MaintainBudget));
                return new Country(snapshot, sectors,
                    requirements.Where(input => ids.Contains(input.SupplierId) && ids.Contains(input.ConsumerId)).ToArray());
            }).ToArray();
            var production = new MarketPosition[countryCount, sectorIds.Length];
            var results = new MonthResult[months];
            using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

            for (int index = 0; index < countries.Length; index++)
                SettleProduction(countries[index], production, index);

            for (int month = 0; month < months; month++)
            {
                long start = measure ? Stopwatch.GetTimestamp() : 0;
                var plan = WorldFidelity.Plan(Player, month, roster);
                long scheduled = measure ? Stopwatch.GetTimestamp() : 0;
                int updates = 0;
                for (int index = 0; index < countries.Length; index++)
                {
                    if (!plan[index].IsDue)
                        continue;
                    var country = countries[index];
                    double shock = (random.NextDouble() * 2 - 1 - (double)country.UnmetShare) * AiRules.MonthlyShock;
                    country.Snapshot = AiEconomy.Advance(country.Snapshot, shock, AiRules, AiPolicyProfile.Balanced);
                    updates++;
                }
                long advanced = measure ? Stopwatch.GetTimestamp() : 0;

                for (int index = 0; index < countries.Length; index++)
                {
                    if (plan[index].IsDue)
                        SettleProduction(countries[index], production, index);
                }
                long produced = measure ? Stopwatch.GetTimestamp() : 0;
                var settled = (MarketPosition[,])production.Clone();
                int shipments = ClearMarket(settled, marketSectors);
                UpdateMarketFeedback(countries, settled, sectorIds.Length);
                if (measure)
                {
                    long end = Stopwatch.GetTimestamp();
                    phases[0].Samples[month] = Stopwatch.GetElapsedTime(start, end).TotalMilliseconds;
                    phases[1].Samples[month] = Stopwatch.GetElapsedTime(start, scheduled).TotalMilliseconds;
                    phases[2].Samples[month] = Stopwatch.GetElapsedTime(scheduled, advanced).TotalMilliseconds;
                    phases[3].Samples[month] = Stopwatch.GetElapsedTime(advanced, produced).TotalMilliseconds;
                    phases[4].Samples[month] = Stopwatch.GetElapsedTime(produced, end).TotalMilliseconds;
                }
                results[month] = VerifySettlement(countries, settled, marketSectors, updates, shipments, digest);
            }

            return (results, Convert.ToHexString(digest.GetHashAndReset()).ToLowerInvariant());
        }
    }

    private static void SettleProduction(Country country, MarketPosition[,] production, int countryIndex)
    {
        decimal scale = (decimal)country.Snapshot.AiEconomy!.MonthlyOutput / country.OpeningOutput;
        var planned = country.Sectors.Select(sector => sector.Opening with
        {
            PlannedOutput = sector.Opening.PlannedOutput * scale,
        }).ToArray();
        var settled = IntermediateProduction.Settle(planned, country.Requirements);
        for (int index = 0; index < settled.Length; index++)
        {
            var sector = country.Sectors[index];
            production[countryIndex, sector.Index] = new(settled[index].Output, sector.Demand);
        }
    }

    private static int ClearMarket(MarketPosition[,] positions, int[] sectors)
    {
        int countries = positions.GetLength(0);
        int shipments = 0;
        foreach (int sector in sectors)
        {
            // Stable country order makes this a reproducible stock-matching fixture.
            int supplier = 0;
            for (int buyer = 0; buyer < countries && supplier < countries; buyer++)
            {
                var order = positions[buyer, sector];
                while (order.Unmet > 0 && supplier < countries)
                {
                    var offer = positions[supplier, sector];
                    if (offer.Available == 0)
                    {
                        supplier++;
                        continue;
                    }

                    decimal shipment = Math.Min(offer.Available, order.Unmet);
                    order = order with { Imports = order.Imports + shipment };
                    positions[supplier, sector] = offer with { Exports = offer.Exports + shipment };
                    shipments++;
                }
                positions[buyer, sector] = order;
            }
        }
        return shipments;
    }

    private static void UpdateMarketFeedback(Country[] countries, MarketPosition[,] positions, int sectors)
    {
        for (int index = 0; index < countries.Length; index++)
        {
            decimal demand = 0, unmet = 0;
            for (int sector = 0; sector < sectors; sector++)
            {
                demand += positions[index, sector].Demand;
                unmet += positions[index, sector].Unmet;
            }
            countries[index].UnmetShare = unmet / demand;
        }
    }

    private static MonthResult VerifySettlement(Country[] countries, MarketPosition[,] positions, int[] marketSectors,
        int updates, int shipments, IncrementalHash digest)
    {
        using var state = new MemoryStream();
        using var witness = new BinaryWriter(state);
        foreach (var country in countries)
        {
            var economy = country.Snapshot.AiEconomy!;
            if (economy.MonthlyOutput <= 0 || !double.IsFinite(economy.MonthlyOutput) ||
                economy.PublicDebt < 0 || !double.IsFinite(economy.PublicDebt) || !double.IsFinite(economy.MonthlyInflation))
                throw new InvalidDataException("The fixture produced an invalid AI economy.");
            witness.Write(economy.MonthlyOutput);
            witness.Write(economy.PublicDebt);
            witness.Write(economy.MonthlyInflation);
            witness.Write((int)economy.Policy);
        }

        decimal traded = 0, unmet = 0;
        for (int sector = 0; sector < positions.GetLength(1); sector++)
        {
            decimal imports = 0, exports = 0, remainingDemand = 0, remainingSupply = 0;
            for (int country = 0; country < countries.Length; country++)
            {
                var position = positions[country, sector];
                if (position.Unmet < 0 || position.Available < 0)
                    throw new InvalidDataException("The market allocated more than a country's shortage or surplus.");
                imports += position.Imports;
                exports += position.Exports;
                remainingDemand += position.Unmet;
                remainingSupply += position.Available;
                witness.Write(position.Output);
                witness.Write(position.Imports);
                witness.Write(position.Exports);
            }
            if (imports != exports || marketSectors.Contains(sector) && remainingDemand > 0 && remainingSupply > 0)
                throw new InvalidDataException("The market failed to clear against the shared stocks.");
            traded += imports;
            unmet += remainingDemand;
        }
        witness.Flush();
        digest.AppendData(state.GetBuffer().AsSpan(0, (int)state.Length));
        return new(updates, shipments, traded, unmet);
    }
}

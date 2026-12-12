using System.Security.Cryptography;
using System.Text;
using Sovereign.Core;

internal static class PowerBalance
{
    public static int Run(ulong firstSeed, int seedCount)
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var catalog = new Campaign(firstSeed, options).Policies;
        int solar = catalog.Single(program => program.Title == "Solar installation grants").Id;
        int standard = catalog.Single(program => program.Title == "Thermal emissions standard").Id;
        (string Name, bool Invest, bool Cap)[] plans =
        [
            ("Baseline", false, false),
            ("Solar investment", true, false),
            ("Autumn emissions standard", false, true),
            ("Solar and autumn standard", true, true),
        ];
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Console.WriteLine(FormattableString.Invariant(
            $"Power balance matrix · {seedCount * plans.Length} campaigns · seeds {firstSeed}–{firstSeed + (ulong)seedCount - 1}"));

        foreach (var (name, invest, cap) in plans)
        {
            double aggregateEmissions = 0, aggregateRenewable = 0, aggregatePower = 0, aggregateUnmet = 0;
            decimal aggregateFuelImports = 0;
            for (int index = 0; index < seedCount; index++)
            {
                ulong seed = firstSeed + (ulong)index;
                var campaign = new Campaign(seed, options);
                double emissions = 0, renewable = 0, generated = 0, unmet = 0;
                decimal fuelImports = 0;
                while (!campaign.World.Calendar.IsComplete)
                {
                    int month = campaign.World.Calendar.Month.Month;
                    int program = invest && month is 1 or 3 or 5 ? solar : cap && month is >= 9 and <= 11 ? standard : 0;
                    campaign.EndMonth(new CampaignDecision(TaxPolicy.Baseline, PolicyId: program));
                    var economy = campaign.EconomySnapshot!;
                    var power = economy.Power!;
                    var utilities = economy.Sectors.Single(sector => sector.Id == "UTL");
                    var importedPower = campaign.TradeSnapshot!.Flows.Where(flow => flow.SectorId == utilities.Id)
                        .Sum(flow => flow.MarketImportQuantity);
                    if (!double.IsFinite(power.TotalOutput) || power.TotalOutput < 0 || power.TotalOutput > power.GridCapacity + 0.000001 ||
                        power.ClosingFuel < 0 || power.ThermalEmissionsLimit is { } limit && economy.Emissions!.Power > (double)limit)
                        throw new InvalidDataException($"Invalid energy balance in {name}, seed {seed}, month {month}.");

                    emissions += economy.Emissions!.Power;
                    renewable += power.WindOutput + power.SolarOutput + power.HydroOutput;
                    generated += power.TotalOutput;
                    fuelImports += power.ImportedFuel;
                    unmet += Math.Max(0, utilities.Demand - utilities.MarketOutput - importedPower);
                }

                aggregateEmissions += emissions;
                aggregateRenewable += renewable;
                aggregatePower += generated;
                aggregateFuelImports += fuelImports;
                aggregateUnmet += unmet;
                string recorded = FormattableString.Invariant(
                    $"{name},{seed},{emissions:F6},{renewable:F6},{generated:F6},{fuelImports:F6},{unmet:F6}\n");
                digest.AppendData(Encoding.UTF8.GetBytes(recorded));
            }

            Console.WriteLine(FormattableString.Invariant(
                $"{name} · renewable {aggregateRenewable / aggregatePower:P1} · thermal emissions {aggregateEmissions / seedCount:F2} · fuel imports {aggregateFuelImports / seedCount:F2} · unmet utility demand {aggregateUnmet / seedCount:F2}"));
        }

        Console.WriteLine($"Result SHA-256 {Convert.ToHexString(digest.GetHashAndReset()).ToLowerInvariant()}");
        return 0;
    }
}

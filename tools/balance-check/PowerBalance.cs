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
        int battery = catalog.Single(program => program.Title == "Charge grid batteries").Id;
        int grain = catalog.Single(program => program.Title == "Cooperative grain reserves").Id;
        int crews = catalog.Single(program => program.Title == "Grid maintenance crews").Id;
        int irrigation = catalog.Single(program => program.Title == "Drip irrigation grants").Id;
        (string Name, bool Invest, bool Cap, bool PrepareReserves, int Grid, int Irrigation)[] plans =
        [
            ("Baseline", false, false, false, 0, 0),
            ("Solar investment", true, false, false, 0, 0),
            ("Autumn emissions standard", false, true, false, 0, 0),
            ("Solar and autumn standard", true, true, false, 0, 0),
            ("Prepared reserves", false, false, true, 0, 0),
            ("Reserves and autumn standard", false, true, true, 0, 0),
            ("Grid maintenance", false, false, false, crews, 0),
            ("Drip irrigation", false, false, false, 0, irrigation),
            ("Grid and irrigation investment", false, false, false, crews, irrigation),
            ("Grid and irrigation with autumn standard", false, true, false, crews, irrigation),
        ];
        using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Console.WriteLine(FormattableString.Invariant(
            $"Power balance matrix · {seedCount * plans.Length} campaigns · seeds {firstSeed}–{firstSeed + (ulong)seedCount - 1}"));

        foreach (var (name, invest, cap, prepareReserves, gridProgram, irrigationProgram) in plans)
        {
            double aggregateEmissions = 0, aggregateRenewable = 0, aggregatePower = 0, aggregateUnmet = 0;
            decimal aggregateFuelImports = 0, aggregateBatterySupply = 0, aggregateGrainReleased = 0;
            double aggregateUnmetFood = 0;
            decimal aggregateWaterUsed = 0;
            int aggregateWaterConstrainedMonths = 0;
            for (int index = 0; index < seedCount; index++)
            {
                ulong seed = firstSeed + (ulong)index;
                var campaign = new Campaign(seed, options);
                double emissions = 0, renewable = 0, generated = 0, unmet = 0;
                decimal fuelImports = 0, batterySupply = 0, grainReleased = 0;
                double unmetFood = 0;
                decimal waterUsed = 0;
                int waterConstrainedMonths = 0;
                while (!campaign.World.Calendar.IsComplete)
                {
                    int month = campaign.World.Calendar.Month.Month;
                    int program = (month, prepareReserves, invest, cap) switch
                    {
                        (1 or 3, true, _, _) => grain,
                        (7 or 8, true, _, _) => battery,
                        (1 or 3 or 5, _, true, _) => solar,
                        (>= 9 and <= 11, _, _, true) => standard,
                        (2 or 4, _, _, _) => irrigationProgram,
                        (3 or 7, _, _, _) => gridProgram,
                        _ => 0,
                    };
                    campaign.EndMonth(new CampaignDecision(TaxPolicy.Baseline, PolicyId: program));
                    var economy = campaign.EconomySnapshot!;
                    var power = economy.Power!;
                    var utilities = economy.Sectors.Single(sector => sector.Id == "UTL");
                    var trade = campaign.TradeSnapshot!;
                    var batteryStock = power.Storage!;
                    var food = FoodSupply.Account(economy, trade);
                    var grainStock = food.Reserve!;
                    var water = economy.Water!;
                    var importedPower = trade.Flows.Where(flow => flow.SectorId == utilities.Id)
                        .Sum(flow => flow.MarketImportQuantity);
                    if (!double.IsFinite(power.TotalOutput) || power.TotalOutput < 0 || power.TotalOutput > power.GridCapacity + 0.000001 ||
                        power.ClosingFuel < 0 || power.ThermalEmissionsLimit is { } limit && economy.Emissions!.Power > (double)limit)
                        throw new InvalidDataException($"Invalid energy balance in {name}, seed {seed}, month {month}.");
                    if (batteryStock.Closing < 0 || batteryStock.Closing > batteryStock.Capacity ||
                        grainStock.Closing < 0 || grainStock.Closing > grainStock.Capacity ||
                        batteryStock.Discharged > batteryStock.Opening || grainStock.Released > grainStock.Opening - grainStock.Spoiled ||
                        power.WindOutput + (double)batteryStock.Charged > power.WindCapacity + 0.000001)
                        throw new InvalidDataException($"Invalid reserve balance in {name}, seed {seed}, month {month}.");

                    emissions += economy.Emissions!.Power;
                    renewable += power.WindOutput + power.SolarOutput + power.HydroOutput + (double)batteryStock.Discharged;
                    batterySupply += batteryStock.Discharged;
                    grainReleased += grainStock.Released;
                    unmetFood += food.Unmet;
                    waterUsed += water.Used;
                    if (water.ConstrainsOutput)
                        waterConstrainedMonths++;
                    generated += power.TotalOutput;
                    fuelImports += power.ImportedFuel;
                    unmet += Math.Max(0, utilities.Demand - utilities.MarketOutput - importedPower);
                }

                aggregateEmissions += emissions;
                aggregateRenewable += renewable;
                aggregatePower += generated;
                aggregateFuelImports += fuelImports;
                aggregateUnmet += unmet;
                aggregateBatterySupply += batterySupply;
                aggregateGrainReleased += grainReleased;
                aggregateUnmetFood += unmetFood;
                aggregateWaterUsed += waterUsed;
                aggregateWaterConstrainedMonths += waterConstrainedMonths;
                string recorded = FormattableString.Invariant(
                    $"{name},{seed},{emissions:F6},{renewable:F6},{generated:F6},{fuelImports:F6},{unmet:F6},{batterySupply:F6},{grainReleased:F6},{unmetFood:F6},{waterUsed:F6},{waterConstrainedMonths}\n");
                digest.AppendData(Encoding.UTF8.GetBytes(recorded));
            }

            Console.WriteLine(FormattableString.Invariant(
                $"{name} · renewable {aggregateRenewable / aggregatePower:P1} · thermal emissions {aggregateEmissions / seedCount:F2} · fuel imports {aggregateFuelImports / seedCount:F2} · unmet utility demand {aggregateUnmet / seedCount:F2}"));
            Console.WriteLine(FormattableString.Invariant(
                $"  Battery supply {aggregateBatterySupply / seedCount:F2} · grain released {aggregateGrainReleased / seedCount:F2} · unmet food demand {aggregateUnmetFood / seedCount:F2}"));
            Console.WriteLine(FormattableString.Invariant(
                $"  Farm water used {aggregateWaterUsed / seedCount:F2} · months with water-constrained farm output {(double)aggregateWaterConstrainedMonths / seedCount:F2}"));
        }

        Console.WriteLine($"Result SHA-256 {Convert.ToHexString(digest.GetHashAndReset()).ToLowerInvariant()}");
        return 0;
    }
}

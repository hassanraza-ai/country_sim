namespace Sovereign.Core;

internal sealed record EconomyDefinition(
    double LaborForceThousands,
    double StructuralUnemployment,
    double MonthlyPriceTrend,
    double PriceAdjustmentSpeed,
    double DemandPriceResponse,
    double ScarcityPriceResponse,
    SectorDefinition[] Sectors);

internal sealed record SectorDefinition(
    string Id,
    string Name,
    double OpeningOutput,
    double Capacity,
    double OpeningJobsThousands,
    double ConsumerWeight)
{
    public double JobsPerUnit => OpeningJobsThousands / OpeningOutput;
}

public sealed record SectorSnapshot(
    string Id,
    string Name,
    double Demand,
    double Output,
    double Capacity,
    double JobsThousands,
    double PriceIndex);

public sealed record EconomySnapshot(
    IReadOnlyList<SectorSnapshot> Sectors,
    double TotalDemand,
    double Output,
    double EmploymentThousands,
    double UnemploymentRate,
    double ConsumerPriceIndex,
    double MonthlyInflation);

internal static class Economy
{
    public static EconomySnapshot Open(EconomyDefinition definition) => Summarize(
        definition,
        definition.Sectors.Select(sector => new SectorSnapshot(
            sector.Id, sector.Name, sector.OpeningOutput, sector.OpeningOutput, sector.Capacity,
            sector.OpeningJobsThousands, 100)).ToArray(),
        previousPriceIndex: 100);

    public static EconomySnapshot Resolve(EconomyDefinition definition, EconomySnapshot previous, double demandGrowth)
    {
        // Apply capacity limits first, then ration scarce labor across industries by their hiring needs.
        var demand = new double[definition.Sectors.Length];
        var capacityLimitedOutput = new double[demand.Length];
        double laborNeeded = 0;
        for (int index = 0; index < demand.Length; index++)
        {
            SectorDefinition sector = definition.Sectors[index];
            demand[index] = Round(previous.Sectors[index].Demand * (1 + demandGrowth));
            capacityLimitedOutput[index] = Math.Min(demand[index], sector.Capacity);
            laborNeeded += capacityLimitedOutput[index] * sector.JobsPerUnit;
        }

        double availableLabor = definition.LaborForceThousands * (1 - definition.StructuralUnemployment);
        double employmentShare = laborNeeded <= availableLabor ? 1 : availableLabor / laborNeeded;
        var sectors = new SectorSnapshot[demand.Length];
        for (int index = 0; index < sectors.Length; index++)
        {
            SectorDefinition sector = definition.Sectors[index];
            SectorSnapshot old = previous.Sectors[index];
            double output = Round(capacityLimitedOutput[index] * employmentShare);
            double demandChange = demand[index] / old.Demand - 1;
            double unmetDemand = (demand[index] - output) / demand[index];
            double priceChange = definition.PriceAdjustmentSpeed *
                (definition.MonthlyPriceTrend + demandChange * definition.DemandPriceResponse
                    + unmetDemand * definition.ScarcityPriceResponse);

            sectors[index] = old with
            {
                Demand = demand[index],
                Output = output,
                JobsThousands = Round(output * sector.JobsPerUnit),
                PriceIndex = Round(old.PriceIndex * (1 + priceChange)),
            };
        }

        return Summarize(definition, sectors, previous.ConsumerPriceIndex);
    }

    private static EconomySnapshot Summarize(
        EconomyDefinition definition, SectorSnapshot[] sectors, double previousPriceIndex)
    {
        double totalDemand = 0;
        double output = 0;
        double jobs = 0;
        double weightedPrices = 0;
        double weights = 0;
        for (int index = 0; index < sectors.Length; index++)
        {
            SectorSnapshot sector = sectors[index];
            double weight = definition.Sectors[index].ConsumerWeight;
            totalDemand += sector.Demand;
            output += sector.Output;
            jobs += sector.JobsThousands;
            weightedPrices += sector.PriceIndex * weight;
            weights += weight;
        }

        double priceIndex = Round(weightedPrices / weights);
        return new EconomySnapshot(
            Array.AsReadOnly(sectors), Round(totalDemand), Round(output), Round(jobs),
            Round(1 - jobs / definition.LaborForceThousands), priceIndex,
            Round(priceIndex / previousPriceIndex - 1));
    }

    private static double Round(double value) => Math.Round(value, 6, MidpointRounding.ToEven);
}

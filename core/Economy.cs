using System.Collections.Immutable;
using System.Text.Json.Serialization;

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
    double PriceIndex,
    double DomesticPriceIndex = 100,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] IndustrialInventory? Inventory = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] double? NominalWageIndex = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] double NextCapacityBonus = 0,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] SectorSkills? Skills = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] ResourceReserve? Reserve = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] decimal FuelReserved = 0,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GrainReserve? Grain = null)
{
    [JsonIgnore]
    public double MarketOutput => Output - (double)((Inventory?.Added ?? 0) + FuelReserved) + (Grain?.MarketAdjustment ?? 0);
}

public sealed record EconomySnapshot(
    ImmutableArray<SectorSnapshot> Sectors,
    double TotalDemand,
    double Output,
    double EmploymentThousands,
    double UnemploymentRate,
    double ConsumerPriceIndex,
    double MonthlyInflation,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] WageReport? Wages = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CorePriceReport? CorePrices = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] LaborParticipation? Labor = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] PowerGeneration? Power = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] EmissionsReport? Emissions = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AgriculturalWater? Water = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] AirPollution? Air = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] CultivableLand? Land = null);

public sealed record CorePriceReport(double Index, double MonthlyInflation);

public sealed record SeasonalAdjustment(int Month, string SectorId, double CapacityChange = 0, double DemandChange = 0);

internal static class Economy
{
    public static EconomySnapshot Open(EconomyDefinition definition) => Summarize(
        definition,
        definition.Sectors.Select(sector => new SectorSnapshot(
            sector.Id, sector.Name, sector.OpeningOutput, sector.OpeningOutput, sector.Capacity,
            sector.OpeningJobsThousands, 100)).ToArray(),
        previousPriceIndex: 100);

    public static EconomySnapshot Resolve(EconomyDefinition definition, EconomySnapshot previous, double demandGrowth,
        TradeMonth? trade, PolicyDefinition? program,
        ImmutableArray<SeasonalAdjustment> season, ImmutableArray<SeasonalAdjustment> previousSeason,
        ImmutableArray<MinisterialTaskResult> ministerialTasks, IndustrialInputs? industrialInputs = null, WageRules? wageRules = null,
        CapacityInvestment? investment = null, LaborRules? laborRules = null, decimal industrialImportShare = 0,
        SkillRules? skillRules = null, ResourceRules? resources = null, PowerRules? powerRules = null, int month = 1,
        AgriculturalWaterRules? waterRules = null, AirPollutionRules? airRules = null, CultivableLandRules? landRules = null, decimal rechargeMultiplier = 1, WaterEfficiencyRules? waterEfficiency = null, SolarRules? solarRules = null, HydroRules? hydroRules = null, decimal? windLullShare = null, UtilityResponse? utilityResponse = null, decimal nextSolarBonus = 0, decimal? thermalEmissionsLimit = null, GridStorageRules? storageRules = null, GrainReserveRules? grainRules = null)
    {
        // Apply capacity limits first, then ration scarce labor across industries by their hiring needs.
        var demand = new double[definition.Sectors.Length];
        var capacityLimitedOutput = new double[demand.Length];
        var capacity = new double[demand.Length];
        var skills = skillRules is null ? null : new SectorSkills?[demand.Length];
        var reserves = resources is null ? null : new ResourceReserve?[demand.Length];
        AgriculturalWater? water = null;
        var air = airRules?.Open(previous.Air);
        CultivableLand? land = null;
        double laborNeeded = 0;
        for (int index = 0; index < demand.Length; index++)
        {
            SectorDefinition sector = definition.Sectors[index];
            var policy = program?.SectorId == sector.Id ? program : null;
            var adjustment = season.FirstOrDefault(effect => effect.SectorId == sector.Id);
            var previousAdjustment = previousSeason.FirstOrDefault(effect => effect.SectorId == sector.Id);
            double ministerialDemand = 0, ministerialCapacity = 0;
            foreach (var result in ministerialTasks)
            {
                if (result.Task.SectorId == sector.Id)
                {
                    ministerialDemand += result.DemandGrowth;
                    ministerialCapacity += result.CapacityChange;
                }
            }
            // Remove last month's temporary effects before applying this month's changes.
            bool utilities = sector.Id == GreenTransitionRules.Utilities;
            double previousDemandFactor = utilities ? 1 - (previous.Power?.Response?.DemandReduction ?? 0) : 1;
            double currentDemandFactor = utilities ? 1 - (utilityResponse?.DemandReduction ?? 0) : 1;
            double unadjustedDemand = previous.Sectors[index].Demand / ((1 + (previousAdjustment?.DemandChange ?? 0)) * previousDemandFactor);
            demand[index] = Round(unadjustedDemand * (1 + demandGrowth + (policy?.DemandGrowth ?? 0) + ministerialDemand) *
                (1 + (adjustment?.DemandChange ?? 0)) * currentDemandFactor);
            double storedCapacity = investment is null ? 0 : previous.Sectors[index].NextCapacityBonus;
            capacity[index] = sector.Capacity * (1 + (policy?.CapacityChange ?? 0) + ministerialCapacity + storedCapacity) *
                (1 + (adjustment?.CapacityChange ?? 0));
            double exportOrders = trade?.ExportOrders(sector.Id) ?? 0;
            capacityLimitedOutput[index] = Math.Min(demand[index] + exportOrders, capacity[index]);
            if (skills is not null)
            {
                var skillPool = skillRules!.Forecast(sector, previous.Sectors[index], program?.Id ?? 0, capacityLimitedOutput[index]);
                skills[index] = skillPool;
                if (skillPool is { ConstrainsOutput: true })
                    capacityLimitedOutput[index] = skillPool.OutputLimit;
            }
            if (reserves is not null && sector.Id == resources!.SectorId)
            {
                double reserve = previous.Sectors[index].Reserve?.Remaining ?? resources.OpeningReserve;
                reserves[index] = new(reserve, 0, reserve < capacityLimitedOutput[index]);
                capacityLimitedOutput[index] = Math.Min(capacityLimitedOutput[index], reserve);
            }
            if (air is not null)
                capacityLimitedOutput[index] *= air.OutputFactor(sector.Id);
            if (landRules is not null && sector.Id == "AGR")
            {
                land = landRules.Allocate(previous, program, adjustment?.CapacityChange ?? 0, capacityLimitedOutput[index]);
                capacityLimitedOutput[index] = Math.Min(capacityLimitedOutput[index], land.OutputLimit);
            }
            if (waterRules is not null && sector.Id == "AGR")
            {
                water = waterRules.Allocate(previous.Water, month, program?.Id ?? 0, capacityLimitedOutput[index],
                    rechargeMultiplier, waterEfficiency);
                capacityLimitedOutput[index] = Math.Min(capacityLimitedOutput[index], water.OutputLimit);
            }
            laborNeeded += capacityLimitedOutput[index] * sector.JobsPerUnit;
        }

        var labor = laborRules?.Settle(definition, previous, program);
        double availableLabor = (labor?.LaborForceThousands ?? definition.LaborForceThousands) * (1 - definition.StructuralUnemployment);
        double employmentShare = laborNeeded <= availableLabor ? 1 : availableLabor / laborNeeded;
        var industrial = industrialInputs?.Settle(previous, capacityLimitedOutput, employmentShare, trade, industrialImportShare,
            powerRules?.FuelImportReserveShare ?? 0);
        PowerGeneration? power = null;
        decimal fuelReserved = 0;
        if (powerRules is not null && industrial is not null)
        {
            int utility = Array.FindIndex(definition.Sectors, sector => sector.Id == GreenTransitionRules.Utilities);
            int extraction = Array.FindIndex(definition.Sectors, sector => sector.Id == GreenTransitionRules.Extraction);
            fuelReserved = powerRules.ReserveFuel((double)industrial[extraction].Output, industrial[extraction].Inventory.Added);
            power = powerRules.Dispatch(previous.Power, month, (double)industrial[utility].Output, capacity[utility], trade,
                industrialImportShare, solarRules, hydroRules?.AvailableCapacity(water?.Recharge ?? 0) ?? 0, windLullShare,
                thermalEmissionsLimit, storageRules, chargeStorage: storageRules is not null && program?.Id == storageRules.Program.Id)
                with { FuelReservedForNextMonth = fuelReserved, Response = utilityResponse, SolarBonusNextMonth = nextSolarBonus };
        }
        var sectors = new SectorSnapshot[demand.Length];
        for (int index = 0; index < sectors.Length; index++)
        {
            SectorDefinition sector = definition.Sectors[index];
            SectorSnapshot old = previous.Sectors[index];
            double output = industrial is null ? Round(capacityLimitedOutput[index] * employmentShare) : (double)industrial[index].Output;
            if (power is not null && sector.Id == GreenTransitionRules.Utilities)
                output = power.TotalOutput;
            if (water is not null && sector.Id == "AGR")
                water = water with { Used = (decimal)output * water.WaterPerUnit };
            var inventory = industrial is null ? null : industrial[index].Inventory;
            var reserve = reserves?[index];
            decimal powerFuel = sector.Id == GreenTransitionRules.Extraction ? fuelReserved : 0;
            double marketOutput = output - (double)((inventory?.Added ?? 0) + powerFuel);
            var grain = grainRules is not null && sector.Id == grainRules.Program.SectorId
                ? grainRules.Settle(old.Grain, marketOutput, demand[index], purchase: program?.Id == grainRules.Program.Id)
                : null;
            marketOutput += grain?.MarketAdjustment ?? 0;
            double demandChange = demand[index] / old.Demand - 1;
            double shortage = demand[index] - marketOutput;
            double domesticPriceIndex = old.PriceIndex;
            var imports = (Imports: 0.0, ImportCostWithTariffs: 0.0);
            if (trade is not null)
            {
                domesticPriceIndex = old.DomesticPriceIndex;
                imports = trade.ClearSector(sector.Id, demand[index], marketOutput, domesticPriceIndex);
                shortage = Math.Max(0, shortage - imports.Imports);
            }

            double unmetDemand = shortage / demand[index];
            double priceChange = definition.PriceAdjustmentSpeed *
                (definition.MonthlyPriceTrend + demandChange * definition.DemandPriceResponse
                    + unmetDemand * definition.ScarcityPriceResponse);

            double nextDomesticPriceIndex = Round(domesticPriceIndex * (1 + priceChange));
            double served = Math.Min(marketOutput, demand[index]) + imports.Imports;
            double consumerPriceIndex = imports.Imports > 0
                ? Round((nextDomesticPriceIndex * Math.Min(marketOutput, demand[index]) + imports.ImportCostWithTariffs) / served)
                : nextDomesticPriceIndex;
            int project = program is { } funded && funded.SectorId == sector.Id ? funded.Id : 0;

            sectors[index] = old with
            {
                Demand = demand[index],
                Output = output,
                Capacity = capacity[index],
                JobsThousands = Round(output * sector.JobsPerUnit),
                PriceIndex = consumerPriceIndex,
                DomesticPriceIndex = nextDomesticPriceIndex,
                Inventory = inventory,
                NominalWageIndex = wageRules?.SettleNominalWage(sector, old, previous.MonthlyInflation),
                NextCapacityBonus = investment?.BonusNextMonth(old.NextCapacityBonus, project) ?? 0,
                Skills = skills?[index],
                Reserve = reserve is null ? null : reserve with { Extracted = output },
                FuelReserved = powerFuel,
                Grain = grain,
            };
        }

        if (air is not null)
            air = airRules!.Settle(air, power!, sectors.Single(sector => sector.Id == "MAN").Output);
        var economy = Summarize(definition, sectors, previous.ConsumerPriceIndex, labor)
            with { Power = power, Water = water, Air = air, Land = land };
        if (wageRules is null)
            return economy;

        double coreWeight = 0, corePrices = 0;
        for (int index = 0; index < sectors.Length; index++)
        {
            if (!InCoreBasket(sectors[index].Id))
                continue;
            double weight = definition.Sectors[index].ConsumerWeight;
            corePrices += sectors[index].PriceIndex * weight;
            coreWeight += weight;
        }
        double coreIndex = Round(corePrices / coreWeight);
        var core = new CorePriceReport(coreIndex, Round(coreIndex / (previous.CorePrices?.Index ?? 100) - 1));

        // Hold the sector weights fixed so a shift in jobs cannot masquerade as a pay rise.
        double openingJobs = definition.Sectors.Sum(sector => sector.OpeningJobsThousands);
        double nominal = Round(sectors.Select((sector, index) =>
            sector.NominalWageIndex!.Value * definition.Sectors[index].OpeningJobsThousands).Sum() / openingJobs);
        double real = Round(nominal / economy.ConsumerPriceIndex * 100);
        return economy with { Wages = new(nominal, real, Round(real / (previous.Wages?.RealIndex ?? 100) - 1)), CorePrices = core };
    }

    internal static bool InCoreBasket(string sectorId) => sectorId is not ("AGR" or "UTL");

    private static EconomySnapshot Summarize(
        EconomyDefinition definition, SectorSnapshot[] sectors, double previousPriceIndex, LaborParticipation? labor = null)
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
            sectors.ToImmutableArray(), Round(totalDemand), Round(output), Round(jobs),
            Round(1 - jobs / (labor?.LaborForceThousands ?? definition.LaborForceThousands)), priceIndex,
            Round(priceIndex / previousPriceIndex - 1), Labor: labor);
    }

    private static double Round(double value) => Math.Round(value, 6, MidpointRounding.ToEven);
}

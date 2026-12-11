using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class IntermediateProductionTests
{
    [Fact]
    public void ScarceInputsConstrainOutputAndUnusedAllocationsStayInStock()
    {
        ProductionSector[] sectors =
        [
            new("MET", 0m, 30m),
            new("AUT", 20m, 0m),
            new("MAC", 20m, 0m),
            new("ELE", 0m, 4m),
        ];
        InputRequirement[] inputs = [new("MET", "AUT", 2m), new("MET", "MAC", 1m), new("ELE", "AUT", 1m)];

        var settled = IntermediateProduction.Settle(sectors, inputs);
        Assert.Equal(new("AUT", 4m, 0m, 0m, "ELE"), settled[0]);
        Assert.Equal(new("ELE", 0m, 4m, 0m, null), settled[1]);
        Assert.Equal(new("MAC", 10m, 0m, 0m, "MET"), settled[2]);
        Assert.Equal(new("MET", 0m, 18m, 12m, null), settled[3]);
        Assert.Equal(settled.ToArray(), IntermediateProduction.Settle(sectors.Reverse().ToArray(), inputs.Reverse().ToArray()).ToArray());
    }

    [Fact]
    public void FractionalAllocationsConserveStocksAcrossCompetingConsumers()
    {
        ProductionSector[] sectors = [new("UTL", 0m, 1m), new("AGR", 8m, 0m), new("FOD", 11m, 0m)];
        var settled = IntermediateProduction.Settle(sectors, [new("UTL", "AGR", 1m), new("UTL", "FOD", 1m)]);
        var utility = Assert.Single(settled, sector => sector.Id == "UTL");
        Assert.InRange(utility.InputUsed, 0.999998m, 1m);
        Assert.Equal(1m, utility.InputUsed + utility.UnusedStock);
        Assert.Equal(utility.InputUsed, settled.Where(sector => sector.Id != "UTL").Sum(sector => sector.Output));
    }

    [Fact]
    public void ProductionUsesOpeningStockEvenWhenRecipesFormACycle()
    {
        ProductionSector[] sectors = [new("OIL", 12m, 0m), new("UTL", 12m, 6m)];
        var settled = IntermediateProduction.Settle(sectors, [new("UTL", "OIL", 1m), new("OIL", "UTL", 1m)]);
        Assert.Equal(6m, settled[0].Output);
        Assert.Equal(0m, settled[1].Output);
        Assert.Equal(6m, settled[1].InputUsed);
        Assert.Equal(0m, settled[1].UnusedStock);
    }

    [Fact]
    public void RecipesRejectMissingSuppliersAndDuplicateLinks()
    {
        ProductionSector[] sectors = [new("UTL", 1m, 1m), new("AGR", 1m, 1m)];
        Assert.Throws<ArgumentException>(() => IntermediateProduction.Settle(sectors, [new("OIL", "AGR", 1m)]));
        InputRequirement input = new("UTL", "AGR", 1m);
        Assert.Throws<ArgumentException>(() => IntermediateProduction.Settle(sectors, [input, input]));
    }
}

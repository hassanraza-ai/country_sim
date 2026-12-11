using System.Text;
using System.Text.Json.Nodes;
using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class PolicyModTests
{
    private const string Sample = """
        {"schemaVersion":1,"id":"dock-repairs","baseContentVersion":1,"policyOverrides":[
            {"id":8,"title":"Dock repairs","category":0,"description":"Repair loading bays.","sectorId":"TRD",
             "spending":0.64,"demandGrowth":0.01,"capacityChange":0.02,"importSupplyChange":0}
        ]}
        """;

    [Fact]
    public void AValidOverrideKeepsStableIdsAndLeavesTheBaseCatalogIntact()
    {
        var catalog = PolicyModLoader.Load([Source("repairs.json", Sample)]);
        Assert.Equal(40, catalog.Policies.Length);
        Assert.Equal("Dock repairs", catalog.Policies.Single(item => item.Id == 8).Title);
        Assert.Equal("dock-repairs", catalog.Replacements[8]);
        Assert.Equal("Harbor warehouse leases", new Campaign(2025).Policies.Single(item => item.Id == 8).Title);
    }

    [Fact]
    public void ConflictingPacksIdentifyTheEarlierOwner()
    {
        var later = Sample.Replace("dock-repairs", "more-repairs", StringComparison.Ordinal);
        var error = Assert.Throws<InvalidDataException>(() =>
            PolicyModLoader.Load([Source("first.json", Sample), Source("second.json", later)]));
        Assert.Contains("second.json", error.Message);
        Assert.Contains("Program 8 is already replaced by 'dock-repairs'", error.Message);
    }

    [Theory]
    [InlineData("\"TRD\"", "\"BAD\"", "Unknown sector")]
    [InlineData("\"baseContentVersion\":1", "\"baseContentVersion\":2", "base content version 1")]
    [InlineData("\"spending\":0.64", "\"spending\":8.0", "outside the supported range")]
    [InlineData("\"id\":8", "\"id\":401", "not in the base catalog")]
    [InlineData("\"schemaVersion\":1", "\"unknownField\":1", "Invalid mod JSON")]
    public void MalformedOverridesReportTheirSource(string find, string replace, string diagnostic)
    {
        var error = Assert.Throws<InvalidDataException>(() =>
            PolicyModLoader.Load([Source("broken.json", Sample.Replace(find, replace, StringComparison.Ordinal))]));
        Assert.Contains("broken.json", error.Message);
        Assert.Contains(diagnostic, error.Message);
    }

    [Theory]
    [InlineData("schemaVersion")]
    [InlineData("policyOverrides")]
    [InlineData("category", true)]
    [InlineData("spending", true)]
    [InlineData("demandGrowth", true)]
    [InlineData("capacityChange", true)]
    [InlineData("importSupplyChange", true)]
    public void RejectsIncompleteModFields(string field, bool policyField = false)
    {
        var pack = JsonNode.Parse(Sample)!.AsObject();
        var edited = policyField ? pack["policyOverrides"]![0]!.AsObject() : pack;
        Assert.True(edited.Remove(field));
        var error = Assert.Throws<InvalidDataException>(() =>
            PolicyModLoader.Load([Source("incomplete.json", pack.ToJsonString())]));
        Assert.Contains(field, error.Message);
    }

    [Theory]
    [InlineData("\"schemaVersion\":1", "\"schemaVersion\":2,\"schemaVersion\":1")]
    [InlineData("\"spending\":0.64", "\"spending\":8.0,\"spending\":0.64")]
    public void RejectsAmbiguousOverrides(string find, string replace)
    {
        var error = Assert.Throws<InvalidDataException>(() =>
            PolicyModLoader.Load([Source("ambiguous.json", Sample.Replace(find, replace, StringComparison.Ordinal))]));
        Assert.Contains("Duplicate field", error.Message);
    }

    private static PolicyModSource Source(string name, string json) => new(name, Encoding.UTF8.GetBytes(json));
}

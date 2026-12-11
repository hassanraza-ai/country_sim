using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record ResourceReserve(double Opening, double Extracted, bool ConstrainsOutput)
{
    [JsonIgnore]
    public double Remaining => Math.Round(Opening - Extracted, 6);
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record ResourceRules(int Version, string SectorId, double OpeningReserve)
{
    public static ResourceRules V1 { get; } = Load();

    private static ResourceRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.ResourceReserves.V1.json", ScenarioJsonContext.Default.ResourceRules);
        var sector = Scenario.HarborRecovery.Economy.Sectors.SingleOrDefault(item => item.Id == rules.SectorId);
        if (rules.Version != 1 || sector is null || !double.IsFinite(rules.OpeningReserve) || rules.OpeningReserve < sector.OpeningOutput)
            throw new InvalidDataException("The extraction reserve values are invalid.");
        return rules;
    }
}

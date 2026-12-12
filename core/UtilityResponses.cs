using System.Text.Json.Serialization;

namespace Sovereign.Core;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record UtilityResponse(int EventId, int OptionId, double StandbyCapacity, double DemandReduction);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record UtilityResponseRules(int Version, UtilityResponse[] Choices)
{
    public static UtilityResponseRules V1 { get; } = Load();

    public UtilityResponse? Find((int EventId, int OptionId)? choice) =>
        choice is { } selected
            ? Array.Find(Choices, response => response.EventId == selected.EventId && response.OptionId == selected.OptionId)
            : null;

    private static UtilityResponseRules Load()
    {
        var rules = ScenarioData.Load("Sovereign.UtilityResponse.V1.json", ScenarioJsonContext.Default.UtilityResponseRules);
        if (rules.Version != 1 || rules.Choices is not { Length: > 0 } ||
            rules.Choices.DistinctBy(choice => (choice.EventId, choice.OptionId)).Count() != rules.Choices.Length ||
            rules.Choices.Any(choice => !double.IsFinite(choice.StandbyCapacity) || choice.StandbyCapacity < 0 ||
                !double.IsFinite(choice.DemandReduction) || choice.DemandReduction is < 0 or >= 1 ||
                (choice.StandbyCapacity > 0) == (choice.DemandReduction > 0) ||
                !SliceContent.V1.Events.Definitions.Any(item => item.Id == choice.EventId &&
                    item.Options.Any(option => option.Id == choice.OptionId))))
            throw new InvalidDataException("The utility response balance values are invalid.");
        return rules;
    }
}

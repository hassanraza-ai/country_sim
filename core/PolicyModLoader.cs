using System.Collections.Immutable;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record PolicyModSource(string Name, ReadOnlyMemory<byte> Json);

public sealed record PolicyModCatalog(
    ImmutableArray<PolicyDefinition> Policies, ImmutableDictionary<int, string> Replacements);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record PolicyModDefinition(
    [property: JsonRequired] int SchemaVersion,
    [property: JsonRequired] string Id,
    [property: JsonRequired] int BaseContentVersion,
    [property: JsonRequired] PolicyDefinition[] PolicyOverrides);

public static class PolicyModLoader
{
    public static PolicyModCatalog Load(IEnumerable<PolicyModSource> sources)
    {
        var policies = SliceContent.V1.Policies.ToDictionary(policy => policy.Id);
        var mods = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var replacements = ImmutableDictionary.CreateBuilder<int, string>();
        foreach (var source in sources)
        {
            var mod = Read(source);
            if (!mods.Add(mod.Id))
                throw new InvalidDataException($"{source.Name}: Duplicate mod ID '{mod.Id}'.");
            foreach (var policy in mod.PolicyOverrides)
            {
                if (SliceContent.PolicyValidationError(policy, Scenario.HarborRecovery) is { } error)
                    throw new InvalidDataException($"{source.Name}: Program {policy?.Id}. {error}");
                if (!policies.ContainsKey(policy.Id))
                    throw new InvalidDataException($"{source.Name}: Program {policy.Id} is not in the base catalog.");
                if (!replacements.TryAdd(policy.Id, mod.Id))
                    throw new InvalidDataException($"{source.Name}: Program {policy.Id} is already replaced by '{replacements[policy.Id]}'.");
                policies[policy.Id] = policy;
            }
        }

        var ordered = policies.Values.OrderBy(policy => policy.Id).ToImmutableArray();
        var duplicate = ordered.GroupBy(policy => policy.Title, StringComparer.OrdinalIgnoreCase).FirstOrDefault(group => group.Count() > 1);
        if (duplicate is not null)
            throw new InvalidDataException($"Programs {string.Join(", ", duplicate.Select(policy => policy.Id))} share the title '{duplicate.Key}'.");
        return new(ordered, replacements.ToImmutable());
    }

    private static PolicyModDefinition Read(PolicyModSource source)
    {
        PolicyModDefinition? mod;
        try
        {
            using var document = JsonDocument.Parse(source.Json);
            var definition = document.RootElement;
            RejectDuplicateFields(definition, "$");
            if (definition.ValueKind == JsonValueKind.Object &&
                definition.TryGetProperty("policyOverrides", out var overrides) && overrides.ValueKind == JsonValueKind.Array)
            {
                int index = 0;
                foreach (var policy in overrides.EnumerateArray())
                    RejectDuplicateFields(policy, $"$.policyOverrides[{index++}]");
            }
            mod = definition.Deserialize(ScenarioJsonContext.Default.PolicyModDefinition);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException($"{source.Name}: Invalid mod JSON at {error.Path ?? "$"}. {error.Message}", error);
        }
        if (mod is null || mod.SchemaVersion != 1 || mod.BaseContentVersion != SliceContent.Version ||
            string.IsNullOrWhiteSpace(mod.Id) || mod.PolicyOverrides is not { Length: > 0 })
            throw new InvalidDataException($"{source.Name}: A mod needs schema version 1, base content version {SliceContent.Version}, an ID, and overrides.");
        return mod;
    }
    private static void RejectDuplicateFields(JsonElement element, string path)
    {
        if (element.ValueKind != JsonValueKind.Object)
            return;

        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in element.EnumerateObject())
            if (!seen.Add(field.Name))
                throw new JsonException($"Duplicate field '{field.Name}' in {path}.");
    }

}

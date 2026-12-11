using System.Collections.Immutable;

namespace Sovereign.Core;

internal sealed record ProductionSector(string Id, decimal PlannedOutput, decimal InputStock);
internal sealed record InputRequirement(string SupplierId, string ConsumerId, decimal UnitsPerOutput);
internal sealed record IntermediateSettlement(string Id, decimal Output, decimal InputUsed, decimal UnusedStock, string? LimitingInput);

internal static class IntermediateProduction
{
    public static ImmutableArray<IntermediateSettlement> Settle(
        IReadOnlyCollection<ProductionSector> sectors, IReadOnlyCollection<InputRequirement> requirements)
    {
        var ordered = sectors.OrderBy(sector => sector.Id, StringComparer.Ordinal).ToArray();
        if (ordered.Any(sector => string.IsNullOrWhiteSpace(sector.Id) || sector.PlannedOutput < 0 || sector.InputStock < 0))
            throw new ArgumentException("Each sector needs an ID and nonnegative output and stock.", nameof(sectors));

        var positions = ordered.Select((sector, index) => (sector.Id, Index: index))
            .ToDictionary(item => item.Id, item => item.Index, StringComparer.Ordinal);
        var inputs = requirements.OrderBy(input => input.SupplierId, StringComparer.Ordinal)
            .ThenBy(input => input.ConsumerId, StringComparer.Ordinal).ToArray();
        if (inputs.Any(input => input.UnitsPerOutput <= 0 ||
                !positions.ContainsKey(input.SupplierId) || !positions.ContainsKey(input.ConsumerId)) ||
            inputs.DistinctBy(input => (input.SupplierId, input.ConsumerId)).Count() != inputs.Length)
            throw new ArgumentException("Each input must link two declared sectors with a unique positive requirement.", nameof(requirements));

        var supplierDemand = new decimal[ordered.Length];
        foreach (var input in inputs)
            supplierDemand[positions[input.SupplierId]] += ordered[positions[input.ConsumerId]].PlannedOutput * input.UnitsPerOutput;

        var fills = ordered.Select((sector, index) => supplierDemand[index] > sector.InputStock
            ? sector.InputStock / supplierDemand[index]
            : 1m).ToArray();
        var output = ordered.Select(sector => sector.PlannedOutput).ToArray();
        var limitingInput = new string?[ordered.Length];
        foreach (var input in inputs)
        {
            int consumer = positions[input.ConsumerId];
            decimal cap = ordered[consumer].PlannedOutput * fills[positions[input.SupplierId]];
            if (cap < output[consumer])
            {
                output[consumer] = cap;
                limitingInput[consumer] = input.SupplierId;
            }
        }

        // Quantize settled output before charging stock, so each supplier can cover its allocation.
        for (int index = 0; index < output.Length; index++)
            output[index] = decimal.Round(output[index], 6, MidpointRounding.ToZero);
        var used = new decimal[ordered.Length];
        foreach (var input in inputs)
            used[positions[input.SupplierId]] += output[positions[input.ConsumerId]] * input.UnitsPerOutput;

        return ordered.Select((sector, index) => new IntermediateSettlement(
            sector.Id, output[index], used[index], sector.InputStock - used[index], limitingInput[index])).ToImmutableArray();
    }
}

using Sovereign.Core;

if (args.Length == 0)
{
    Console.Error.WriteLine("Pass one or more JSON policy mod files in load order.");
    return 2;
}

try
{
    var catalog = PolicyModLoader.Load(args.Select(path => new PolicyModSource(path, File.ReadAllBytes(path))));
    foreach (var policy in catalog.Policies.Where(policy => catalog.Replacements.ContainsKey(policy.Id)))
        Console.WriteLine($"{catalog.Replacements[policy.Id]} · Program {policy.Id} · {policy.Title}");
    Console.WriteLine($"Validated {catalog.Replacements.Count} replacements across {catalog.Policies.Length} programs.");
    return 0;
}
catch (Exception error) when (error is IOException or InvalidDataException or UnauthorizedAccessException)
{
    Console.Error.WriteLine(error.Message);
    return 1;
}

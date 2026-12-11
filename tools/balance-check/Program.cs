using System.Security.Cryptography;
using System.Text;
using Sovereign.Core;

const ulong firstSeed = 2025;
const int defaultSeeds = 3334;
const int maximumSeeds = 100_000;
bool scenarioMatrix = args.FirstOrDefault() == "--scenario-matrix";
var positional = scenarioMatrix ? args[1..] : args;
int seedCount = scenarioMatrix ? 128 : defaultSeeds;
if (positional.Length > 1 || positional.Length == 1 &&
    (!int.TryParse(positional[0], out seedCount) || seedCount is < 1 or > maximumSeeds))
{
    Console.Error.WriteLine($"Use [--scenario-matrix] [seed count from 1 to {maximumSeeds}].");
    return 2;
}

CampaignOptions[] settings = scenarioMatrix
    ? (from scenario in Enum.GetValues<CampaignScenario>()
       from difficulty in Enum.GetValues<CampaignDifficulty>()
       from length in Enum.GetValues<CampaignLength>()
       select new CampaignOptions(length, difficulty, Scenario: scenario)).ToArray()
    : [default];
var policies = Enum.GetValues<TaxPolicy>();
string workload = scenarioMatrix ? "Scenario balance matrix" : "Harbor Recovery balance check";
Console.WriteLine(FormattableString.Invariant(
    $"{workload} · {seedCount * policies.Length * settings.Length} campaigns · seeds {firstSeed}–{firstSeed + (ulong)seedCount - 1}"));
using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
foreach (var options in settings)
{
    string group = scenarioMatrix ? $"{options.Scenario},{options.Difficulty},{options.Length}," : "";
    if (scenarioMatrix)
        Console.WriteLine($"\n{Campaign.ScenarioName(options.Scenario)} · {options.Difficulty} · {options.Length}");

    foreach (var tax in policies)
    {
        var sample = new Cohort(seedCount, options.Scenario == CampaignScenario.DebtTrap);
        for (int index = 0; index < seedCount; index++)
        {
            ulong seed = firstSeed + (ulong)index;
            var campaign = new Campaign(seed, options);
            int restructurings = 0;
            while (!campaign.Snapshot.IsComplete)
            {
                int month = campaign.Snapshot.MonthsResolved + 1;
                int remaining = campaign.Snapshot.DurationMonths - month;
                var outreach = remaining switch
                {
                    2 => CampaignAction.BudgetDebate,
                    1 or 0 => CampaignAction.JobsRally,
                    _ => CampaignAction.None,
                };
                var order = month == 5 ? ConflictOrder.SeekCeasefire : ConflictOrder.Hold;
                var settled = campaign.EndMonth(new CampaignDecision(tax, Conflict: order, Outreach: outreach));
                if (settled.LastReport?.Financing is { WriteDown: > 0 })
                    restructurings++;
            }
            var government = campaign.CompleteGovernment(campaign.GovernmentOptions[0].ChosenPartner).Government!;
            var result = new Result(campaign.Snapshot.MonthlyOutput, campaign.Snapshot.PublicDebt,
                campaign.PoliticsSnapshot!.NationalApproval, campaign.LegacyReport!.Score, government.Outcome, restructurings);
            sample.Record(index, result);
            digest.AppendData(Encoding.UTF8.GetBytes(FormattableString.Invariant(
                $"{group}{seed},{tax},{result.Output:F6},{result.Debt:F6},{result.Approval:F6},{result.Legacy:F2},{result.Government},{result.Restructurings}\n")));
        }
        sample.Print(tax);
    }
}
Console.WriteLine($"Result SHA-256 {Convert.ToHexString(digest.GetHashAndReset()).ToLowerInvariant()}");
return 0;

readonly record struct Result(
    double Output, double Debt, double Approval, double Legacy, GovernmentOutcome Government, int Restructurings);

sealed class Cohort(int count, bool trackRestructuring)
{
    private readonly double[] output = new double[count];
    private readonly double[] debt = new double[count];
    private readonly double[] approval = new double[count];
    private readonly double[] legacy = new double[count];
    private readonly int[] governments = new int[Enum.GetValues<GovernmentOutcome>().Length];
    private int restructuredCampaigns;
    private int restructuringCount;

    public void Record(int index, Result result)
    {
        if (!double.IsFinite(result.Output) || !double.IsFinite(result.Debt) || !double.IsFinite(result.Approval) ||
            !double.IsFinite(result.Legacy))
            throw new InvalidDataException("A campaign ended with a non-finite metric.");
        output[index] = result.Output;
        debt[index] = result.Debt;
        approval[index] = result.Approval;
        legacy[index] = result.Legacy;
        governments[(int)result.Government]++;
        if (result.Restructurings > 0)
            restructuredCampaigns++;
        restructuringCount += result.Restructurings;
    }

    public void Print(TaxPolicy tax)
    {
        Console.WriteLine(
            $"{tax} · majority {governments[(int)GovernmentOutcome.Majority]} · coalition {governments[(int)GovernmentOutcome.Coalition]} " +
            $"· opposition {governments[(int)GovernmentOutcome.Opposition]} · caretaker {governments[(int)GovernmentOutcome.Caretaker]}");
        Report("Output", output);
        Report("Public debt", debt);
        if (trackRestructuring)
            Console.WriteLine($"  Debt restructuring · {restructuredCampaigns}/{count} campaigns · {restructuringCount} total");
        Report("Approval", approval);
        Report("Legacy", legacy);
    }

    private static void Report(string metric, double[] values)
    {
        Array.Sort(values);
        double p05 = values[(int)Math.Floor((values.Length - 1) * 0.05)];
        double p95 = values[(int)Math.Ceiling((values.Length - 1) * 0.95)];
        Console.WriteLine(FormattableString.Invariant(
            $"  {metric} · mean {values.Average():F2} · p05 {p05:F2} · p95 {p95:F2}"));
    }
}

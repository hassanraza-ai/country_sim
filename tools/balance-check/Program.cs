using System.Security.Cryptography;
using System.Text;
using Sovereign.Core;

const ulong firstSeed = 2025;
const int defaultSeeds = 3334;
const int maximumSeeds = 100_000;
bool scenarioMatrix = args.FirstOrDefault() == "--scenario-matrix";
bool monetaryMatrix = args.FirstOrDefault() == "--monetary-matrix";
bool powerMatrix = args.FirstOrDefault() == "--power-matrix";
bool matrix = scenarioMatrix || monetaryMatrix || powerMatrix;
var positional = matrix ? args[1..] : args;
int seedCount = matrix ? 128 : defaultSeeds;
if (positional.Length > 1 || positional.Length == 1 &&
    (!int.TryParse(positional[0], out seedCount) || seedCount is < 1 or > maximumSeeds))
{
    Console.Error.WriteLine($"Use [--scenario-matrix | --monetary-matrix | --power-matrix] [seed count from 1 to {maximumSeeds}].");
    return 2;
}

if (powerMatrix)
    return PowerBalance.Run(firstSeed, seedCount);

CampaignScenario[] scenarios = monetaryMatrix ? [CampaignScenario.GreenTransition] : Enum.GetValues<CampaignScenario>();
CampaignOptions[] settings = matrix
    ? (from scenario in scenarios
       from difficulty in Enum.GetValues<CampaignDifficulty>()
       from length in Enum.GetValues<CampaignLength>()
       select new CampaignOptions(length, difficulty, Scenario: scenario)).ToArray()
    : [default];
Strategy[] strategies = monetaryMatrix
    ? [new("Maintain neutral rate", TaxPolicy.Baseline, MonetaryStance.Maintain),
       new("Ease", TaxPolicy.Baseline, MonetaryStance.Ease),
       new("Tighten", TaxPolicy.Baseline, MonetaryStance.Tighten)]
    : Enum.GetValues<TaxPolicy>().Select(tax => new Strategy(tax.ToString(), tax, MonetaryStance.Maintain)).ToArray();
string workload = monetaryMatrix ? "Monetary balance matrix" :
    scenarioMatrix ? "Scenario balance matrix" : "Harbor Recovery balance check";
Console.WriteLine(FormattableString.Invariant(
    $"{workload} · {seedCount * strategies.Length * settings.Length} campaigns · seeds {firstSeed}–{firstSeed + (ulong)seedCount - 1}"));
using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
foreach (var options in settings)
{
    string group = matrix ? $"{options.Scenario},{options.Difficulty},{options.Length}," : "";
    if (matrix)
        Console.WriteLine($"\n{Campaign.ScenarioName(options.Scenario)} · {options.Difficulty} · {options.Length}");

    foreach (var strategy in strategies)
    {
        var sample = new Cohort(seedCount, options.Scenario == CampaignScenario.DebtTrap, monetaryMatrix);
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
                var settled = campaign.EndMonth(new CampaignDecision(
                    strategy.Tax, Conflict: order, Outreach: outreach, Monetary: strategy.Monetary));
                if (settled.LastReport?.Financing is { WriteDown: > 0 })
                    restructurings++;
            }
            var government = campaign.CompleteGovernment(campaign.GovernmentOptions[0].ChosenPartner).Government!;
            var result = new Result(campaign.Snapshot.MonthlyOutput, campaign.Snapshot.PublicDebt,
                campaign.PoliticsSnapshot!.NationalApproval, campaign.LegacyReport!.Score, government.Outcome,
                restructurings, campaign.EconomySnapshot!.MonthlyInflation * 100);
            sample.Record(index, result);
            string recorded = FormattableString.Invariant(
                $"{group}{seed},{strategy.Label},{result.Output:F6},{result.Debt:F6},{result.Approval:F6},{result.Legacy:F2},{result.Government},{result.Restructurings},{result.Inflation:F6}");
            digest.AppendData(Encoding.UTF8.GetBytes(recorded + "\n"));
        }
        sample.Print(strategy.Label);
    }
}
Console.WriteLine($"Result SHA-256 {Convert.ToHexString(digest.GetHashAndReset()).ToLowerInvariant()}");
return 0;

readonly record struct Strategy(string Label, TaxPolicy Tax, MonetaryStance Monetary);

readonly record struct Result(
    double Output, double Debt, double Approval, double Legacy, GovernmentOutcome Government, int Restructurings, double Inflation);

sealed class Cohort(int count, bool trackRestructuring, bool trackInflation)
{
    private readonly double[] output = new double[count];
    private readonly double[] debt = new double[count];
    private readonly double[] approval = new double[count];
    private readonly double[] legacy = new double[count];
    private readonly double[] inflation = new double[count];
    private readonly int[] governments = new int[Enum.GetValues<GovernmentOutcome>().Length];
    private int restructuredCampaigns;
    private int restructuringCount;

    public void Record(int index, Result result)
    {
        if (!double.IsFinite(result.Output) || !double.IsFinite(result.Debt) || !double.IsFinite(result.Approval) ||
            !double.IsFinite(result.Legacy) || !double.IsFinite(result.Inflation))
            throw new InvalidDataException("A campaign ended with a non-finite metric.");
        output[index] = result.Output;
        debt[index] = result.Debt;
        approval[index] = result.Approval;
        legacy[index] = result.Legacy;
        inflation[index] = result.Inflation;
        governments[(int)result.Government]++;
        if (result.Restructurings > 0)
            restructuredCampaigns++;
        restructuringCount += result.Restructurings;
    }

    public void Print(string label)
    {
        Console.WriteLine(
            $"{label} · majority {governments[(int)GovernmentOutcome.Majority]} · coalition {governments[(int)GovernmentOutcome.Coalition]} " +
            $"· opposition {governments[(int)GovernmentOutcome.Opposition]} · caretaker {governments[(int)GovernmentOutcome.Caretaker]}");
        Report("Output", output);
        if (trackInflation)
            Report("Final monthly inflation (%)", inflation);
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

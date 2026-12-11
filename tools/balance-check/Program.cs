using System.Security.Cryptography;
using System.Text;
using Sovereign.Core;

const ulong firstSeed = 2025;
const int defaultSeeds = 3334;
const int maximumSeeds = 100_000;
int seedCount = defaultSeeds;
if (args.Length > 1 || args.Length == 1 &&
    (!int.TryParse(args[0], out seedCount) || seedCount is < 1 or > maximumSeeds))
{
    Console.Error.WriteLine($"Pass a seed count from 1 to {maximumSeeds}.");
    return 2;
}

var policies = Enum.GetValues<TaxPolicy>();
Console.WriteLine(FormattableString.Invariant(
    $"Harbor Recovery balance check · {seedCount * policies.Length} campaigns · seeds {firstSeed}–{firstSeed + (ulong)seedCount - 1}"));
using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
foreach (var tax in policies)
{
    var sample = new Cohort(seedCount);
    for (int index = 0; index < seedCount; index++)
    {
        ulong seed = firstSeed + (ulong)index;
        var campaign = new Campaign(seed);
        for (int month = 1; month <= 12; month++)
        {
            var outreach = month switch
            {
                10 => CampaignAction.BudgetDebate,
                11 or 12 => CampaignAction.JobsRally,
                _ => CampaignAction.None,
            };
            var order = month == 5 ? ConflictOrder.SeekCeasefire : ConflictOrder.Hold;
            campaign.EndMonth(new CampaignDecision(tax, Conflict: order, Outreach: outreach));
        }
        var government = campaign.CompleteGovernment(campaign.GovernmentOptions[0].ChosenPartner).Government!;
        var result = new Result(campaign.Snapshot.MonthlyOutput, campaign.Snapshot.PublicDebt,
            campaign.PoliticsSnapshot!.NationalApproval, campaign.LegacyReport!.Score, government.Outcome);
        sample.Record(index, result);
        digest.AppendData(Encoding.UTF8.GetBytes(FormattableString.Invariant(
            $"{seed},{tax},{result.Output:F6},{result.Debt:F6},{result.Approval:F6},{result.Legacy:F2},{result.Government}\n")));
    }
    sample.Print(tax);
}
Console.WriteLine($"Result SHA-256 {Convert.ToHexString(digest.GetHashAndReset()).ToLowerInvariant()}");
return 0;

readonly record struct Result(double Output, double Debt, double Approval, double Legacy, GovernmentOutcome Government);

sealed class Cohort(int count)
{
    private readonly double[] output = new double[count];
    private readonly double[] debt = new double[count];
    private readonly double[] approval = new double[count];
    private readonly double[] legacy = new double[count];
    private readonly int[] governments = new int[Enum.GetValues<GovernmentOutcome>().Length];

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
    }

    public void Print(TaxPolicy tax)
    {
        Console.WriteLine(FormattableString.Invariant(
            $"{tax} · majority {governments[(int)GovernmentOutcome.Majority]} · coalition {governments[(int)GovernmentOutcome.Coalition]} " +
            $"· opposition {governments[(int)GovernmentOutcome.Opposition]} · caretaker {governments[(int)GovernmentOutcome.Caretaker]}"));
        Report("Output", output);
        Report("Public debt", debt);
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

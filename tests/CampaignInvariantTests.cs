using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class CampaignInvariantTests
{
    [Theory]
    [InlineData(2025UL, CampaignScenario.HarborRecovery, CampaignLength.Full, CampaignDifficulty.Normal)]
    [InlineData(2048UL, CampaignScenario.HarborRecovery, CampaignLength.Short, CampaignDifficulty.Hard)]
    [InlineData(1UL, CampaignScenario.DebtTrap, CampaignLength.Short, CampaignDifficulty.Normal)]
    [InlineData(3999UL, CampaignScenario.DebtTrap, CampaignLength.Full, CampaignDifficulty.Easy)]
    [InlineData(2048UL, CampaignScenario.GreenTransition, CampaignLength.Full, CampaignDifficulty.Hard)]
    public void AccountingReconcilesAcrossCampaignSettings(
        ulong seed, CampaignScenario scenario, CampaignLength length, CampaignDifficulty difficulty)
    {
        var campaign = new Campaign(seed, new CampaignOptions(length, difficulty, Scenario: scenario));
        var country = campaign.World.PlayerCountry;
        int openingPopulation = country.Population;
        long previousMonth = campaign.Snapshot.Month.DayNumber;
        while (!campaign.Snapshot.IsComplete)
        {
            int turn = campaign.Snapshot.MonthsResolved;
            var draft = new CampaignDecision((TaxPolicy)(turn % 3), (TariffPolicy)((turn + 1) % 3),
                Conflict: turn == 4 ? ConflictOrder.SeekCeasefire : ConflictOrder.Hold,
                PolicyId: turn % 2 == 0 ? 1 : 0,
                Diplomacy: turn % 3 == 0 ? new DiplomaticOrder(new CountryId(2), DiplomaticAction.CulturalExchange) : null,
                Ministers: turn % 4 == 0 ? new MinisterialOrders(Finance: 1) : default,
                Monetary: scenario == CampaignScenario.GreenTransition && turn == 0 ? MonetaryStance.Ease : MonetaryStance.Maintain);
            if (campaign.PreviewGovernance(draft)!.BlockedReason is not null)
                draft = new CampaignDecision(draft.Tax, draft.Tariff, Monetary: draft.Monetary);
            var before = campaign.World;
            var preview = campaign.PreviewGovernance(draft)!;
            var forecast = campaign.PreviewSpending(draft);
            var after = campaign.AdvanceMonth(draft);
            var governance = after.Governance!;
            var systems = after.PlayerCountry.Systems!;
            var report = systems.LastReport!;
            var trade = systems.Trade!;
            Assert.True(after.Calendar.Month.DayNumber > previousMonth);
            previousMonth = after.Calendar.Month.DayNumber;

            Assert.Equal(openingPopulation, after.PlayerCountry.Population);
            Assert.Equal(openingPopulation, after.Provinces.Where(province => province.CountryId == country.Id).Sum(province => province.Population));
            Assert.InRange(Math.Abs(systems.MonthlyOutput - systems.Economy!.Sectors.Sum(sector => sector.Output)), 0, 0.000002);
            Assert.InRange(Math.Abs(systems.Economy.EmploymentThousands - systems.Economy.Sectors.Sum(sector => sector.JobsThousands)), 0, 0.000002);
            Assert.Equal(report.Spending, forecast.Total);
            Assert.Equal(report.BudgetBalance, report.Revenue - report.Spending, 6);
            Assert.Equal(systems.PublicDebt,
                before.PlayerCountry.Systems!.PublicDebt - report.BudgetBalance - (report.Financing?.WriteDown ?? 0), 6);
            Assert.Equal(report.TariffRevenue, trade.Flows.Sum(flow => flow.TariffRevenue), 6);
            Assert.Equal(trade.Exports, trade.Flows.Sum(flow => flow.ExportValue), 6);
            Assert.Equal(trade.Imports, trade.Flows.Sum(flow => flow.ImportValue), 6);
            if (systems.Economy.Labor is { } labor)
            {
                Assert.Equal(1 - systems.Economy.EmploymentThousands / labor.LaborForceThousands, systems.Economy.UnemploymentRate, 6);
                Assert.All(systems.Economy.Sectors, sector =>
                {
                    var stock = sector.Inventory!;
                    Assert.True(stock.ClosingStock >= 0);
                    Assert.Equal((double)stock.Imported, trade.Flows.Where(flow => flow.SectorId == sector.Id)
                        .Sum(flow => flow.IntermediateImportQuantity), 6);
                });
                var banking = report.Banking!;
                var capital = banking.Capital!;
                Assert.InRange(banking.LoanToDepositRatio, 0, 0.85);
                Assert.InRange(banking.Loans, 0, capital.Equity / capital.MinimumRatio + 0.000002);
            }
            Assert.Equal(preview.Total.PoliticalCapital, governance.LastCapitalSpent);
            Assert.Equal(preview.Total.AdministrativeCapacity, governance.LastCapacityUsed);
            Assert.Equal(before.Governance!.PoliticalCapital - governance.LastCapitalSpent + governance.LastCapitalRecovered,
                governance.PoliticalCapital);
            Assert.All(campaign.MetricHistory[^1].Readings, reading => Assert.True(double.IsFinite(reading.Value)));
        }

        var election = campaign.PoliticsSnapshot!.Election!;
        Assert.Equal(100, election.Parties.Sum(party => party.Seats));
        Assert.Equal(1, election.Parties.Sum(party => party.VoteShare), 5);
        campaign.CompleteGovernment(campaign.GovernmentOptions[0].ChosenPartner);
        byte[] packed = CampaignSave.Write(campaign, TaxPolicy.Baseline);
        var restored = CampaignSave.Read(packed);
        Assert.Equal(packed, CampaignSave.Write(restored.Campaign, restored.PendingDecision));
        Assert.Equal(campaign.LegacyReport!.Score, restored.Campaign.LegacyReport!.Score);
    }

    [Fact]
    public void SingleByteSaveDamageAndTruncationAreRejected()
    {
        var campaign = new Campaign(2025, new CampaignOptions(Scenario: CampaignScenario.DebtTrap));
        for (int turn = 0; turn < 5; turn++)
            campaign.EndMonth(TaxPolicy.Baseline);
        var valid = CampaignSave.Write(campaign, TaxPolicy.Baseline);

        var damaged = (byte[])valid.Clone();
        for (int offset = 5; offset < damaged.Length; offset += 47)
        {
            damaged[offset] ^= 1;
            Assert.Throws<InvalidDataException>(() => CampaignSave.Read(damaged));
            damaged[offset] ^= 1;
        }
        foreach (int length in new[] { 0, 4, 5, 36, 37, valid.Length / 2, valid.Length - 1 })
            Assert.Throws<InvalidDataException>(() => CampaignSave.Read(valid.AsSpan(0, length)));
        Assert.Equal(campaign.Snapshot, CampaignSave.Read(valid).Campaign.Snapshot);
    }
}

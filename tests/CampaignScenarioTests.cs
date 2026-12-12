using System.Collections.Immutable;
using Sovereign.Core;
using Xunit;

namespace Sovereign.Tests;

public sealed class CampaignScenarioTests
{
    [Fact]
    public void TheDebtTrapUsesItsOwnBudgetAndFiscalObjectives()
    {
        var options = new CampaignOptions(CampaignLength.Short, Scenario: CampaignScenario.DebtTrap);
        var campaign = new Campaign(2025, options);
        var harbor = new Campaign(2025);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        Assert.Equal("debt-trap", campaign.World.ScenarioId);
        Assert.Equal("The Debt Trap", campaign.Snapshot.Scenario);
        Assert.Equal(164, campaign.Snapshot.PublicDebt);
        Assert.Equal(21.1, campaign.PreviewSpending(baseline).Operating);
        Assert.Equal(120, harbor.Snapshot.PublicDebt);
        Assert.Equal(20, harbor.PreviewSpending(baseline).Operating);
        Assert.Equal(2, Assert.Single(campaign.Objectives, item => item.Id == CampaignObjectiveId.BalancedMonths).Target);
        Assert.Equal(164, Assert.Single(campaign.Objectives, item => item.Id == CampaignObjectiveId.NoBorrowing).Target);

        var settled = campaign.EndMonth(baseline).LastReport!;
        Assert.Equal(0.656, settled.DebtService);
        Assert.Equal(21.756, settled.Spending);
        var file = CampaignSave.Write(campaign, baseline);
        var loaded = CampaignSave.Read(file);
        Assert.Equal(Campaign.CurrentRulesVersion, file[4]);
        Assert.Equal(options, loaded.Campaign.Options);
        Assert.Equal(campaign.Objectives.ToArray(), loaded.Campaign.Objectives.ToArray());
        Assert.Equal(file, CampaignSave.Write(loaded.Campaign, loaded.PendingDecision));
        Assert.Equal(campaign.EndMonth(baseline), loaded.Campaign.EndMonth(loaded.PendingDecision));
    }

    [Fact]
    public void TheDebtTrapForecastsInterestAndRetainsInterestFreeOlderSaves()
    {
        var options = new CampaignOptions(CampaignLength.Short, Scenario: CampaignScenario.DebtTrap);
        var current = new Campaign(2025, options);
        var earlier = new Campaign(2025, Campaign.GreenTransitionRulesVersion, options: options);
        var draft = new CampaignDecision(TaxPolicy.Increase);
        var forecast = current.ForecastBudget(draft);
        Assert.Equal(0.656, forecast.Spending.DebtService);
        Assert.Equal(forecast.Revenue - forecast.Spending.Operating, forecast.PrimaryBalance, 6);
        var earlierForecast = earlier.ForecastBudget(draft);
        Assert.Equal(0, earlierForecast.Spending.DebtService);
        Assert.Equal(earlierForecast.Balance, earlierForecast.PrimaryBalance);
        var settled = current.EndMonth(draft);
        var report = settled.LastReport!;
        Assert.Equal(forecast.Spending.DebtPricing, report.DebtPricing);
        Assert.Equal(report.Revenue - forecast.Spending.Operating, report.PrimaryBalance, 6);
        Assert.Equal(164 - report.BudgetBalance, settled.PublicDebt, 6);
        Assert.Contains(current.MetricHistory[^1].Find(MetricId.Spending)!.Contributors,
            entry => entry.Name == "Debt service" && entry.Amount == 0.656);

        var legacySave = CampaignSave.Read(CampaignSave.Write(earlier, draft));
        var legacyReport = legacySave.Campaign.EndMonth(legacySave.PendingDecision).LastReport!;
        Assert.Equal(0, legacyReport.DebtService);
        Assert.Equal(legacyReport.BudgetBalance, legacyReport.PrimaryBalance);
    }

    [Fact]
    public void TheDebtTrapChargesARiskPremiumAsDebtRisesAndRetainsFixedRateSaves()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.DebtTrap);
        var current = new Campaign(2025, options);
        var fixedRate = new Campaign(2025, Campaign.DebtServiceRulesVersion, options: options);
        var draft = new CampaignDecision(TaxPolicy.Relief);
        for (int month = 0; month < 6; month++)
        {
            current.EndMonth(draft);
            fixedRate.EndMonth(draft);
        }

        var opening = current.Snapshot;
        var forecast = current.ForecastBudget(draft);
        var quote = Assert.IsType<DebtInterestQuote>(forecast.Spending.DebtPricing);
        Assert.Equal(opening.PublicDebt / (opening.MonthlyOutput * 12), quote.OpeningDebtRatio, 6);
        Assert.True(quote.OpeningDebtRatio > quote.PremiumThreshold);
        Assert.True(quote.AnnualRiskPremium > 0);
        Assert.Equal(opening.PublicDebt * quote.AnnualRate / 12, forecast.Spending.DebtService, 6);
        var report = current.EndMonth(draft).LastReport!;
        Assert.Equal(quote, report.DebtPricing);
        var metrics = current.MetricHistory[^1];
        var rate = metrics.Find(MetricId.AnnualDebtInterestRate)!;
        Assert.Equal(quote.AnnualRate * 100, rate.Value);
        Assert.Equal(MetricConfidence.Reconciled, rate.Provenance.Confidence);
        Assert.Contains(rate.Contributors, contributor =>
            contributor.Name == "Debt risk premium" && contributor.Amount == quote.AnnualRiskPremium * 100);
        var balance = metrics.Find(MetricId.PrimaryBalance)!;
        Assert.Equal(report.PrimaryBalance, balance.Value);
        Assert.Equal(MetricConfidence.Reconciled, balance.Provenance.Confidence);
        Assert.DoesNotContain(balance.Contributors, contributor => contributor.Name == "Debt service");

        var resumed = CampaignSave.Read(CampaignSave.Write(current, draft));
        Assert.Equal(quote, resumed.Campaign.Snapshot.LastReport!.DebtPricing);
        Assert.Equal(rate.Value, resumed.Campaign.MetricHistory[^1].Find(MetricId.AnnualDebtInterestRate)!.Value);
        Assert.Equal(current.EndMonth(draft), resumed.Campaign.EndMonth(resumed.PendingDecision));

        var legacy = CampaignSave.Read(CampaignSave.Write(fixedRate, draft));
        var oldForecast = legacy.Campaign.ForecastBudget(legacy.PendingDecision);
        Assert.Null(oldForecast.Spending.DebtPricing);
        Assert.Equal(legacy.Campaign.Snapshot.PublicDebt * 0.048 / 12, oldForecast.Spending.DebtService, 6);
        Assert.Null(legacy.Campaign.EndMonth(legacy.PendingDecision).LastReport!.DebtPricing);
    }

    [Theory]
    [InlineData(168, 0)]
    [InlineData(192, 0.01)]
    [InlineData(360, 0.06)]
    public void DebtPricingAppliesTheThresholdSlopeAndCap(double debt, double expectedPremium)
    {
        var quote = DebtPricingRules.V1.Quote(debt, monthlyOutput: 100, baseRate: 0.048);
        Assert.Equal(expectedPremium, quote.AnnualRiskPremium);
    }

    [Fact]
    public void TheDebtTrapForecastsTaxComplianceAndRetainsFullCollectionInEarlierSaves()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.DebtTrap);
        var current = new Campaign(2025, options);
        var earlier = new Campaign(2025, Campaign.DebtPricingRulesVersion, options: options);
        var hike = new CampaignDecision(TaxPolicy.Increase);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var forecast = current.ForecastBudget(hike);
        var assessment = Assert.IsType<IncomeTaxCollection>(forecast.IncomeTaxCollection);
        Assert.Equal(0.02, current.ForecastBudget(baseline).IncomeTaxCollection!.Compliance - assessment.Compliance, 6);
        Assert.Equal(assessment.Collected, forecast.IncomeTax);
        Assert.True(assessment.Uncollected > 0);
        Assert.True(forecast.Revenue < earlier.ForecastBudget(hike).Revenue);
        var settled = current.EndMonth(hike);
        var finalAssessment = settled.LastReport!.IncomeTaxCollection!;
        Assert.Equal(assessment.Compliance, finalAssessment.Compliance);
        Assert.Equal(settled.LastReport.Revenue, finalAssessment.Collected + settled.LastReport.TariffRevenue, 6);
        var revenue = current.MetricHistory[^1].Find(MetricId.Revenue)!;
        Assert.Equal(MetricConfidence.Reconciled, revenue.Provenance.Confidence);
        Assert.Contains(revenue.Contributors, contributor =>
            contributor.Name == "Uncollected income tax" && contributor.Amount == -finalAssessment.Uncollected);

        var resumed = CampaignSave.Read(CampaignSave.Write(current, baseline));
        Assert.Equal(finalAssessment, resumed.Campaign.Snapshot.LastReport!.IncomeTaxCollection);
        Assert.Equal(current.EndMonth(baseline), resumed.Campaign.EndMonth(resumed.PendingDecision));

        earlier.EndMonth(hike);
        var legacy = CampaignSave.Read(CampaignSave.Write(earlier, baseline));
        Assert.Null(legacy.Campaign.Snapshot.LastReport!.IncomeTaxCollection);
        Assert.Null(legacy.Campaign.ForecastBudget(legacy.PendingDecision).IncomeTaxCollection);
    }

    [Theory]
    [InlineData(60, TaxPolicy.Baseline, 1.0)]
    [InlineData(50, TaxPolicy.Baseline, 0.985)]
    [InlineData(50, TaxPolicy.Increase, 0.965)]
    [InlineData(0, TaxPolicy.Increase, 0.85)]
    public void TaxComplianceUsesOpeningApprovalAndRespectsTheCollectionFloor(
        double approval, TaxPolicy policy, double expectedCompliance)
    {
        var assessment = TaxComplianceRules.V1.Collect(100, approval, policy);
        Assert.Equal(expectedCompliance, assessment.Compliance);
        Assert.Equal(100 * expectedCompliance, assessment.Collected, 6);
    }

    [Fact]
    public void TheDebtTrapRestructuresWhenItRunsOutOfBorrowingHeadroom()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.DebtTrap);
        var campaign = new Campaign(2025, options);
        var earlier = new Campaign(2025, Campaign.TaxComplianceRulesVersion, options: options);
        var relief = new CampaignDecision(TaxPolicy.Relief);
        BudgetForecast forecast;
        CampaignSnapshot before;
        MonthlyReport report;
        do
        {
            before = campaign.Snapshot;
            forecast = campaign.ForecastBudget(relief);
            report = campaign.EndMonth(relief).LastReport!;
            earlier.EndMonth(relief);
        } while (report.Financing is { WriteDown: 0 } && !campaign.Snapshot.IsComplete);

        var financing = Assert.IsType<DebtFinancing>(report.Financing);
        Assert.True(financing.WriteDown > 0);
        Assert.True(financing.DebtBeforeRestructuring > financing.BorrowingLimit);
        Assert.Equal(before.MonthlyOutput * 12 * 0.18, financing.BorrowingLimit, 6);
        Assert.Equal(financing.BorrowingLimit, forecast.Financing!.BorrowingLimit);
        Assert.Equal(before.MonthlyOutput * 12 * 0.165, campaign.Snapshot.PublicDebt, 6);
        Assert.Equal(report.BudgetBalance, earlier.Snapshot.LastReport!.BudgetBalance);
        Assert.Null(earlier.Snapshot.LastReport.Financing);
        Assert.Equal(financing.DebtBeforeRestructuring, earlier.Snapshot.PublicDebt, 6);
        Assert.Equal(8, earlier.PoliticsSnapshot!.NationalApproval - campaign.PoliticsSnapshot!.NationalApproval, 5);

        var metrics = campaign.MetricHistory[^1];
        var debt = metrics.Find(MetricId.PublicDebt)!;
        var approval = metrics.Find(MetricId.Approval)!;
        Assert.Equal(MetricConfidence.Reconciled, debt.Provenance.Confidence);
        Assert.Equal(MetricConfidence.Reconciled, approval.Provenance.Confidence);
        Assert.Contains(debt.Contributors, contributor =>
            contributor.Name == "Debt restructuring" && contributor.Amount == -financing.WriteDown);
        Assert.Contains(approval.Contributors, contributor =>
            contributor.Name == "Debt restructuring" && contributor.Amount == -8);

        var resumed = CampaignSave.Read(CampaignSave.Write(campaign, relief));
        Assert.Equal(campaign.Snapshot, resumed.Campaign.Snapshot);
        Assert.Equal(debt.Value, resumed.Campaign.MetricHistory[^1].Find(MetricId.PublicDebt)!.Value);
        if (!campaign.Snapshot.IsComplete)
            Assert.Equal(campaign.EndMonth(relief), resumed.Campaign.EndMonth(resumed.PendingDecision));
    }

    [Theory]
    [InlineData(216, 0)]
    [InlineData(217, 19)]
    public void RestructuringStartsOnlyAboveTheBorrowingLimit(double debt, double writeDown)
    {
        var financing = DebtRestructuringRules.V1.Settle(100, debt);
        Assert.Equal(216, financing.BorrowingLimit);
        Assert.Equal(writeDown, financing.WriteDown);
    }

    [Fact]
    public void GreenTransitionRateAnnouncementsAffectDemandOneMonthLater()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var easing = new Campaign(2025, options);
        var tight = new Campaign(2025, options);
        var old = new Campaign(2025, Campaign.DebtRestructuringRulesVersion, options: options);
        var ease = new CampaignDecision(TaxPolicy.Baseline, Monetary: MonetaryStance.Ease);
        var tighten = ease with { Monetary = MonetaryStance.Tighten };
        var maintain = ease with { Monetary = MonetaryStance.Maintain };
        var neutral = ease with { Monetary = MonetaryStance.Neutral };
        var pending = CampaignSave.Read(CampaignSave.Write(easing, ease));
        Assert.Equal(ease, pending.PendingDecision);
        Assert.Throws<ArgumentOutOfRangeException>(() => old.EndMonth(ease));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Campaign(2025).EndMonth(ease));
        Assert.Equal(easing.PreviewMonetaryPolicy(ease.Monetary), pending.Campaign.EndMonth(ease).LastReport!.Monetary);

        Assert.Equal(easing.EndMonth(ease).MonthlyOutput, tight.EndMonth(tighten).MonthlyOutput);
        Assert.Null(old.EndMonth(maintain).LastReport!.Monetary);
        Assert.Equal(0, easing.Snapshot.LastReport!.Monetary!.DemandEffect);

        var easierFebruary = easing.EndMonth(neutral);
        var tighterFebruary = tight.EndMonth(maintain);
        Assert.True(easierFebruary.MonthlyOutput > tighterFebruary.MonthlyOutput);
        Assert.Equal(new MonetaryReport(0.02, 0.04, 0.0024, 0), easierFebruary.LastReport!.Monetary);
        Assert.Equal(new MonetaryReport(0.06, 0.06, -0.0024, -0.0024), tighterFebruary.LastReport!.Monetary);
        Assert.Contains(easing.MetricHistory[^1].DemandDrivers, driver =>
            driver.Name == "Central bank policy" && Math.Abs(driver.Amount - 0.24) < 0.000001);

        var resumed = CampaignSave.Read(CampaignSave.Write(easing, maintain));
        Assert.Equal(easierFebruary, resumed.Campaign.Snapshot);
        Assert.Equal(easing.EndMonth(maintain), resumed.Campaign.EndMonth(resumed.PendingDecision));
        Assert.Equal(0, easing.Snapshot.LastReport!.Monetary!.DemandEffect);
    }

    [Fact]
    public void GreenTransitionBankLendingCannotOutgrowDepositFunding()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var eased = new Campaign(2025, options);
        var earlier = new Campaign(2025, Campaign.MonetaryPolicyRulesVersion, options: options);
        var ease = new CampaignDecision(TaxPolicy.Baseline, Monetary: MonetaryStance.Ease);
        var maintain = new CampaignDecision(TaxPolicy.Baseline);
        Assert.Equal(eased.ForecastBanking(), eased.EndMonth(ease).LastReport!.Banking);
        Assert.Null(earlier.EndMonth(ease).LastReport!.Banking);
        BankingReport settled;
        do
        {
            var expected = eased.ForecastBanking();
            settled = eased.EndMonth(maintain).LastReport!.Banking!;
            Assert.Equal(expected, settled);
            Assert.InRange(settled.LoanToDepositRatio, 0, 0.85);
        } while (settled.CreditRestricted == 0 && !eased.Snapshot.IsComplete);

        Assert.True(settled.CreditRestricted > 0);
        Assert.True(settled.DemandEffect < 0);
        Assert.Contains(eased.MetricHistory[^1].DemandDrivers, driver =>
            driver.Name == "Bank lending restrictions" && driver.Amount == settled.DemandEffect * 100);
        var history = eased.MetricHistory[^1];
        Assert.Equal(75, eased.MetricHistory[0].Find(MetricId.LoanToDepositRatio)!.Value);
        Assert.Equal(settled.Deposits, history.Find(MetricId.BankDeposits)!.Value);
        Assert.Contains(history.Find(MetricId.BankLoans)!.Contributors,
            driver => driver.Name == "Lending limit" && driver.Amount == -settled.CreditRestricted);
        Assert.Equal(MetricConfidence.Reconciled, history.Find(MetricId.LoanToDepositRatio)!.Provenance.Confidence);
        var resumed = CampaignSave.Read(CampaignSave.Write(eased, maintain));
        Assert.Equal(settled, resumed.Campaign.Snapshot.LastReport!.Banking);
        if (!eased.Snapshot.IsComplete)
            Assert.Equal(eased.EndMonth(maintain), resumed.Campaign.EndMonth(resumed.PendingDecision));
        var fixedRules = CampaignSave.Read(CampaignSave.Write(earlier, maintain));
        Assert.Null(fixedRules.Campaign.ForecastBanking());
    }

    [Fact]
    public void CapitalLossesCanRestrictLoansEvenWithAvailableDeposits()
    {
        var banks = BankingRules.V1;
        var opening = new BankingReport(48, 36, 0, 0, 0, 0, new BankCapitalReport(3.7, 0, 0, 0.10, false));
        var settlement = banks.Settle(opening, 0.06, 0.04, BankCapitalRules.V1, unemployment: 0.25);
        var capital = settlement.Capital!;
        Assert.True(capital.LoanLosses > 0);
        Assert.Equal(opening.Capital.Equity + capital.RetainedEarnings - capital.LoanLosses, capital.Equity, 6);
        Assert.True(capital.ConstrainsLending);
        Assert.True(settlement.Loans <= capital.Equity / capital.MinimumRatio + 0.000002);
        Assert.True(settlement.LoanToDepositRatio < 0.85);
        Assert.True(settlement.DemandEffect < 0);
    }

    [Fact]
    public void GreenTransitionCarriesIndustrialStockAndAccountsForReservedOutput()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, Campaign.IndustrialInputsRulesVersion, options: options);
        var prior = new Campaign(2025, Campaign.BankingRulesVersion, options: options);
        var draft = new CampaignDecision(TaxPolicy.Baseline);
        bool bottleneck = false;
        for (int month = 0; month < 6; month++)
        {
            var opening = campaign.EconomySnapshot!.Sectors;
            var after = campaign.AdvanceMonth(draft).PlayerCountry.Systems!;
            var sectors = after.Economy!.Sectors;
            if (month == 0)
                Assert.DoesNotContain(sectors, sector => sector.Inventory!.Bottleneck is not null);
            for (int index = 0; index < sectors.Length; index++)
            {
                var sector = sectors[index];
                var stock = sector.Inventory!;
                if (opening[index].Inventory is { } previous)
                    Assert.Equal(previous.ClosingStock, stock.OpeningStock);
                Assert.InRange(stock.Used, 0, stock.OpeningStock);
                Assert.InRange(stock.Added, 0, (decimal)sector.Output);
                Assert.True(stock.ClosingStock >= 0);
                double exports = after.Trade!.Flows.Where(flow => flow.SectorId == sector.Id).Sum(flow => flow.ExportQuantity);
                Assert.InRange(exports, 0, Math.Max(0, sector.MarketOutput - sector.Demand) + 0.000002);
                bottleneck |= stock.Bottleneck is not null;
            }
        }
        Assert.True(bottleneck);
        prior.EndMonth(draft);
        Assert.All(prior.EconomySnapshot!.Sectors, sector => Assert.Null(sector.Inventory));
        var checkpoint = CampaignSave.Write(campaign, draft);
        var restored = CampaignSave.Read(checkpoint);
        Assert.Equal(checkpoint, CampaignSave.Write(restored.Campaign, restored.PendingDecision));
        Assert.Equal(campaign.EndMonth(draft), restored.Campaign.EndMonth(restored.PendingDecision));
    }

    [Fact]
    public void GreenTransitionIndustrialImportsFundProductionWithoutCountingAsHouseholdSupply()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var relief = new CampaignDecision(TaxPolicy.Relief, TariffPolicy.Reduced);
        bool imported = false;
        for (int month = 0; month < 6; month++)
        {
            var forecast = campaign.ForecastTrade(relief);
            Assert.Equal(campaign.ForecastBudget(relief).ImportDuties, forecast.Trade.TariffRevenue);
            var settled = campaign.AdvanceMonth(relief).PlayerCountry.Systems!;
            var trade = settled.Trade!;
            imported |= trade.Flows.Any(flow => flow.IntermediateImportQuantity > 0);
            double unmet = 0;
            foreach (var sector in settled.Economy!.Sectors)
            {
                var inventory = sector.Inventory!;
                var flows = trade.Flows.Where(flow => flow.SectorId == sector.Id).ToArray();
                Assert.Equal((double)inventory.Imported, flows.Sum(flow => flow.IntermediateImportQuantity), 6);
                Assert.InRange(inventory.Used, 0, inventory.OpeningStock + inventory.Imported);
                unmet += Math.Max(0, sector.Demand - sector.MarketOutput - flows.Sum(flow => flow.MarketImportQuantity));
            }
            Assert.InRange(Math.Abs(unmet - trade.UnmetDomesticDemand), 0, 0.00001);
        }
        Assert.True(imported);
        var reopened = CampaignSave.Read(CampaignSave.Write(campaign, relief));
        Assert.Equal(campaign.TradeSnapshot!.Flows.ToArray(), reopened.Campaign.TradeSnapshot!.Flows.ToArray());
        Assert.Equal(campaign.EndMonth(relief), reopened.Campaign.EndMonth(reopened.PendingDecision));
    }

    [Fact]
    public void GreenTransitionWagesRespondToInflationAndAffectDemandTheNextMonth()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var earlier = new Campaign(2025, Campaign.IndustrialInputsRulesVersion, options: options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var first = campaign.AdvanceMonth(baseline).PlayerCountry.Systems!;
        var january = first.Economy!.Wages!;
        Assert.Equal(100, january.NominalIndex);
        Assert.Equal(january.NominalIndex / first.Economy.ConsumerPriceIndex * 100, january.RealIndex, 6);
        var realWages = campaign.MetricHistory[^1].Find(MetricId.RealWages)!;
        Assert.Equal(january.RealIndex, realWages.Value);
        Assert.Equal(MetricConfidence.Reconciled, realWages.Provenance.Confidence);
        Assert.Contains(realWages.Contributors, contributor => contributor.Name == "Consumer prices" && contributor.Amount != 0);
        var core = campaign.MetricHistory[^1].Find(MetricId.CoreInflation)!;
        Assert.Equal(first.Economy.CorePrices!.MonthlyInflation * 100, core.Value);
        Assert.Equal(MetricConfidence.Reconciled, core.Provenance.Confidence);
        Assert.DoesNotContain(core.Contributors, contributor => contributor.Name is "Agriculture" or "Utilities");
        Assert.Equal(0, first.LastReport!.WageDemandEffect);

        var reopened = CampaignSave.Read(CampaignSave.Write(campaign, baseline));
        var second = campaign.AdvanceMonth(baseline).PlayerCountry.Systems!;
        var expected = Math.Round(january.RealGrowth * 0.25, 6);
        Assert.NotEqual(0, expected);
        Assert.Equal(expected, second.LastReport!.WageDemandEffect);
        Assert.Contains(campaign.MetricHistory[^1].DemandDrivers, driver =>
            driver.Name == "Household purchasing power" && driver.Amount == expected * 100);
        Assert.Equal(campaign.Snapshot, reopened.Campaign.EndMonth(reopened.PendingDecision));

        earlier.EndMonth(baseline);
        Assert.Null(CampaignSave.Read(CampaignSave.Write(earlier, baseline)).Campaign.EconomySnapshot!.Wages);
    }

    [Fact]
    public void GreenTransitionAllocatesEverySectorsRealWageFundAcrossHouseholds()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        Assert.Empty(campaign.DescribeHouseholdWages());
        campaign.EndMonth(baseline);
        var economy = campaign.EconomySnapshot!;
        var groups = campaign.DescribeHouseholdWages();
        double payroll = economy.Sectors.Sum(sector => sector.JobsThousands * sector.NominalWageIndex!.Value / 100);
        Assert.Equal(6, groups.Length);
        Assert.Equal(payroll, groups.Sum(group => group.NominalWageFund), 6);
        Assert.Equal(payroll / economy.ConsumerPriceIndex * 100, groups.Sum(group => group.RealWageFund), 6);
        Assert.Null(groups.Single(group => group.Group == "Retired households").RealIncomeIndex);
        Assert.NotEqual(groups.First().RealIncomeIndex, groups[1].RealIncomeIndex);
        var reopened = CampaignSave.Read(CampaignSave.Write(campaign, baseline));
        Assert.Equal(groups.ToArray(), reopened.Campaign.DescribeHouseholdWages().ToArray());
    }

    [Fact]
    public void GreenTransitionRepairsLeaveCapacityThatCarriesOverAndWearsDown()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var previousRules = new Campaign(2025, Campaign.WageRulesVersion, options: options);
        var project = campaign.Policies.Single(item => item.Id == 37);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var fund = baseline with { PolicyId = project.Id };
        Assert.Equal(0.035, campaign.PreviewCapacityInvestment(project));
        campaign.EndMonth(fund);
        previousRules.EndMonth(fund);
        Assert.Equal(Utilities(previousRules).Capacity, Utilities(campaign).Capacity, 6);
        Assert.Equal(0.035, Utilities(campaign).NextCapacityBonus);

        var reopened = CampaignSave.Read(CampaignSave.Write(campaign, baseline));
        campaign.EndMonth(baseline);
        previousRules.EndMonth(baseline);
        reopened.Campaign.EndMonth(reopened.PendingDecision);
        Assert.Equal(Utilities(campaign), Utilities(reopened.Campaign));
        Assert.Equal(1.035, Utilities(campaign).Capacity / Utilities(previousRules).Capacity, 6);
        Assert.Equal(0.03325, Utilities(campaign).NextCapacityBonus);
        Assert.Equal(0, Utilities(previousRules).NextCapacityBonus);

        static SectorSnapshot Utilities(Campaign candidate) => candidate.EconomySnapshot!.Sectors.Single(sector => sector.Id == "UTL");
    }

    [Fact]
    public void GreenTransitionParticipationRespondsToTheReturnToWorkProgram()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var control = new Campaign(2025, options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var supported = campaign.AdvanceMonth(baseline with { PolicyId = 14 }).PlayerCountry.Systems!.Economy!;
        var ordinary = control.AdvanceMonth(baseline).PlayerCountry.Systems!.Economy!;
        var labor = supported.Labor!;
        Assert.Equal(0.006, labor.ParticipationRate - ordinary.Labor!.ParticipationRate, 6);
        Assert.Equal(labor.WorkingAgeThousands * labor.ParticipationRate, labor.LaborForceThousands, 6);
        Assert.Equal(1 - supported.EmploymentThousands / labor.LaborForceThousands, supported.UnemploymentRate, 6);
        var unemployment = campaign.MetricHistory[^1].Find(MetricId.Unemployment)!;
        Assert.Equal(MetricConfidence.Reconciled, unemployment.Provenance.Confidence);
        Assert.Contains(unemployment.Contributors, item => item.Name == "Labor force participation" && item.Amount > 0);

        var reopened = CampaignSave.Read(CampaignSave.Write(campaign, baseline));
        Assert.Equal(labor, reopened.Campaign.EconomySnapshot!.Labor);
        Assert.Equal(campaign.EndMonth(baseline), reopened.Campaign.EndMonth(reopened.PendingDecision));
        var earlier = new Campaign(2025, Campaign.CapacityInvestmentRulesVersion, options: options);
        Assert.Null(earlier.AdvanceMonth(baseline).PlayerCountry.Systems!.Economy!.Labor);
    }

    [Fact]
    public void GreenTransitionTrainingRaisesTheFollowingMonthsSkillLimit()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var trained = new Campaign(2025, options);
        var control = new Campaign(2025, options);
        var program = trained.Policies.Single(item => item.Id == 13);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var added = trained.PreviewTraining(program);
        Assert.Equal(1.5, added);
        trained.EndMonth(baseline with { PolicyId = program.Id });
        control.EndMonth(baseline);
        Assert.Equal(Utilities(trained).Skills!.QualifiedThousands, Utilities(control).Skills!.QualifiedThousands);
        Assert.Equal(added, Utilities(trained).Skills!.NextMonthQualifiedThousands -
            Utilities(control).Skills!.NextMonthQualifiedThousands, 6);

        var reopened = CampaignSave.Read(CampaignSave.Write(trained, baseline));
        trained.EndMonth(baseline);
        control.EndMonth(baseline);
        reopened.Campaign.EndMonth(reopened.PendingDecision);
        var skills = Utilities(trained).Skills!;
        Assert.True(skills.OutputLimit > Utilities(control).Skills!.OutputLimit);
        Assert.True(skills.NextMonthQualifiedThousands < skills.QualifiedThousands);
        Assert.Equal(Utilities(trained), Utilities(reopened.Campaign));
        var earlier = new Campaign(2025, Campaign.BankCapitalRulesVersion, options: options);
        earlier.EndMonth(baseline);
        Assert.Null(Utilities(earlier).Skills);

        static SectorSnapshot Utilities(Campaign candidate) => candidate.EconomySnapshot!.Sectors.Single(sector => sector.Id == "UTL");
    }

    [Fact]
    public void GreenTransitionGrainReservesCarryHarvestIntoShortageMonths()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var program = Assert.Single(campaign.Policies, item => item.Title == "Cooperative grain reserves");
        var purchase = baseline with { PolicyId = program.Id };
        Assert.Equal(1.4m, campaign.PreviewGrainPurchase(program.Id));
        SectorSnapshot Farms(EconomySnapshot economy) => economy.Sectors.Single(sector => sector.Id == "AGR");

        while (Farms(campaign.ForecastTrade(purchase).Economy).Grain!.Stored == 0)
        {
            campaign.EndMonth(baseline);
            Assert.True(campaign.World.Calendar.MonthsRemaining > 1);
        }

        var routine = Farms(campaign.ForecastTrade(baseline).Economy);
        var committed = Farms(campaign.ForecastTrade(purchase).Economy);
        Assert.True(committed.Grain!.Stored > 0);
        Assert.Equal(routine.MarketOutput - (double)committed.Grain.Stored, committed.MarketOutput, 6);
        campaign.EndMonth(purchase);
        var file = CampaignSave.Write(campaign, baseline);
        var resumed = CampaignSave.Read(file).Campaign;
        Assert.Equal(Farms(campaign.EconomySnapshot!).Grain, Farms(resumed.EconomySnapshot!).Grain);
        Assert.Equal(file, CampaignSave.Write(resumed, baseline));

        bool supplied = false;
        while (!resumed.World.Calendar.IsComplete)
        {
            resumed.EndMonth(baseline);
            var farms = Farms(resumed.EconomySnapshot!);
            var grain = farms.Grain!;
            Assert.InRange(grain.Closing, 0, grain.Capacity);
            if (grain.Released == 0)
                continue;

            Assert.True(grain.Spoiled > 0);
            Assert.Equal(farms.Output + (double)grain.Released, farms.MarketOutput, 6);
            var coverage = resumed.MetricHistory[^1].Find(MetricId.DomesticFoodCoverage)!;
            Assert.Contains(coverage.Contributors, source => source.Name == "Grain reserves" && source.Amount > 0);
            var stock = resumed.MetricHistory[^1].Find(MetricId.GrainReserves)!;
            Assert.Equal((double)grain.Closing, stock.Value);
            Assert.Equal(stock.Value, stock.Contributors.Sum(source => source.Amount), 6);
            Assert.Contains(stock.Contributors, source => source.Name == "Grain released" && source.Amount < 0);
            Assert.Contains(resumed.World.Events!.Newspaper[^1].Entries, entry => entry.Headline == "Grain reserves release supplies");
            supplied = true;
            break;
        }

        Assert.True(supplied);
    }

    [Fact]
    public void GreenTransitionGridStorageShiftsWindSupplyAcrossTurns()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var program = Assert.Single(campaign.Policies, item => item.Title == "Charge grid batteries");
        var normal = campaign.ForecastTrade(baseline).Economy.Power!;
        var charge = campaign.ForecastTrade(baseline with { PolicyId = program.Id }).Economy.Power!;
        Assert.Equal(0.4m, campaign.PreviewStorageCharge(program.Id));
        Assert.Equal(0.4m, charge.Storage!.Charged);
        Assert.Equal(0.06m, charge.Storage.Loss);
        Assert.Equal(0.34m, charge.Storage.Closing);
        Assert.Equal(normal.WindOutput - 0.4, charge.WindOutput, 6);
        Assert.Equal(0, charge.Storage.Discharged);

        campaign.EndMonth(baseline with { PolicyId = program.Id });
        var saved = CampaignSave.Write(campaign, baseline);
        var resumed = CampaignSave.Read(saved).Campaign;
        var after = resumed.EconomySnapshot!.Power!;
        Assert.Equal(campaign.EconomySnapshot!.Power, after);
        Assert.Equal(saved, CampaignSave.Write(resumed, baseline));

        var stock = resumed.MetricHistory[^1].Find(MetricId.GridStorage)!;
        Assert.Equal(0.34, stock.Value);
        Assert.Equal(stock.Value, stock.Contributors.Sum(source => source.Amount), 6);
        Assert.Contains(stock.Contributors, source => source.Name == "Conversion loss" && source.Amount < 0);

        var depletedFuel = after with { OpeningFuel = 0, ImportedFuel = 0, FuelBurned = 0, FuelReservedForNextMonth = 0 };
        var supplied = PowerRules.V1.Dispatch(depletedFuel, 9, 3, 3, null, 0,
            windLullShare: 0.48m, storageRules: GridStorageRules.V1);
        Assert.Equal(0.32m, supplied.Storage!.Discharged);
        Assert.Equal(0.02m, supplied.Storage.Closing);
        Assert.Equal(supplied.WindOutput + 0.32, supplied.TotalOutput, 6);
        Assert.InRange(supplied.TotalOutput, 0, supplied.GridCapacity);

        var full = depletedFuel with { Storage = new GridStorage(0.75m, 0.75m, 0, 0, 0) };
        var supplyFromFull = PowerRules.V1.Dispatch(full, 9, 3, 3, null, 0,
            windLullShare: 0.48m, storageRules: GridStorageRules.V1, chargeStorage: true);
        Assert.Equal(0, supplyFromFull.Storage!.Charged);
        Assert.Equal(0.32m, supplyFromFull.Storage.Discharged);
    }

    [Fact]
    public void GreenTransitionEmissionsStandardCapsDomesticThermalOutput()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var program = Assert.Single(campaign.Policies, policy => policy.Title == "Thermal emissions standard");
        var regulated = baseline with { PolicyId = program.Id };
        var usual = campaign.ForecastTrade(baseline);
        var limited = campaign.ForecastTrade(regulated);
        Assert.Equal(0.32m, campaign.PreviewEmissionsStandard(program.Id));
        Assert.Equal(usual.Economy.Power!.WindOutput, limited.Economy.Power!.WindOutput);
        Assert.Equal(usual.Economy.Power.SolarOutput, limited.Economy.Power.SolarOutput);
        Assert.Equal(usual.Economy.Power.HydroOutput, limited.Economy.Power.HydroOutput);
        Assert.True(limited.Economy.Power.ThermalOutput < usual.Economy.Power.ThermalOutput);
        Assert.True(limited.Economy.Power.FuelBurned < usual.Economy.Power.FuelBurned);
        Assert.InRange(limited.Economy.Emissions!.Power, 0, 0.32);
        Assert.True(limited.Trade.UnmetDomesticDemand >= usual.Trade.UnmetDomesticDemand);

        campaign.EndMonth(regulated);
        var saved = CampaignSave.Write(campaign, baseline);
        var resumed = CampaignSave.Read(saved).Campaign;
        Assert.Equal(0.32m, resumed.EconomySnapshot!.Power!.ThermalEmissionsLimit);
        Assert.Equal(saved, CampaignSave.Write(resumed, baseline));
        Assert.Null(resumed.ForecastTrade(baseline).Economy.Power!.ThermalEmissionsLimit);
    }

    [Fact]
    public void GreenTransitionSolarProjectsAddCapacityFromNextMonth()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var legacy = new Campaign(2025, Campaign.UtilityResponseRulesVersion, options: options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var program = Assert.Single(campaign.Policies, policy => policy.Title == "Solar installation grants");
        Assert.DoesNotContain(legacy.Policies, policy => policy.Id == program.Id);
        Assert.DoesNotContain(new Campaign(2025).Policies, policy => policy.Id == program.Id);
        Assert.Equal(0.3m, campaign.PreviewSolarInvestment(program.Id));

        campaign.ScheduleProgram(campaign.World.Calendar.Month.AddMonths(1), program.Id);
        campaign.EndMonth(baseline);
        var before = campaign.EconomySnapshot!.Power!;
        Assert.Equal(0m, before.SolarBonusNextMonth);
        var checkpoint = CampaignSave.Read(CampaignSave.Write(campaign, baseline)).Campaign;
        Assert.Equal(program.Id, checkpoint.ProgramDue!.Id);
        checkpoint.EndMonth(baseline);
        var approved = checkpoint.EconomySnapshot!.Power!;
        Assert.Equal(0.1612, approved.SolarCapacity);
        Assert.Equal(0.3m, approved.SolarBonusNextMonth);
        var saved = CampaignSave.Write(checkpoint, baseline);
        var recovered = CampaignSave.Read(saved).Campaign;
        Assert.Equal(approved, recovered.EconomySnapshot!.Power);
        var march = recovered.ForecastTrade(baseline).Economy.Power!;
        Assert.Equal(0.3496, march.SolarCapacity);
        Assert.Equal(0.3m, march.SolarBonusNextMonth);
        Assert.Equal(0.9m, SolarInvestmentRules.V1.NextBonus(0.9m, program.Id));
    }

    [Fact]
    public void GreenTransitionUtilityBoardChoiceChangesCapacityOrDemandForOneTurn()
    {
        var campaign = new Campaign(2025, new CampaignOptions(Scenario: CampaignScenario.GreenTransition));
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        for (int month = 1; month <= 4 && !campaign.World.Events!.Inbox.Any(item => item.DefinitionId == 6); month++)
            campaign.EndMonth(baseline);
        var board = Assert.Single(campaign.World.Events!.Inbox, item => item.DefinitionId == 6);
        var rent = baseline with { Event = new EventResponse(board.InstanceId, 1) };
        var conserve = baseline with { Event = new EventResponse(board.InstanceId, 2) };
        Assert.Equal(0.65, campaign.PreviewUtilityResponse(6, 1)!.StandbyCapacity);
        Assert.Null(campaign.PreviewUtilityResponse(29, 2));

        var routine = campaign.ForecastTrade(baseline).Economy;
        var rented = campaign.ForecastTrade(rent).Economy;
        var conserved = campaign.ForecastTrade(conserve).Economy;
        Assert.Equal(routine.Power!.ThermalCapacity + 0.65, rented.Power!.ThermalCapacity);
        Assert.Equal(routine.Power.GridCapacity, rented.Power.GridCapacity);
        Assert.Equal(0.08, conserved.Power!.Response!.DemandReduction);
        Assert.True(conserved.Sectors.Single(sector => sector.Id == "UTL").Demand <
            routine.Sectors.Single(sector => sector.Id == "UTL").Demand);

        campaign.EndMonth(conserve);
        var stored = campaign.EconomySnapshot!.Power!.Response;
        var saved = CampaignSave.Write(campaign, baseline);
        var resumed = CampaignSave.Read(saved).Campaign;
        Assert.Equal(stored, resumed.EconomySnapshot!.Power!.Response);
        var next = resumed.ForecastTrade(baseline).Economy;
        Assert.Null(next.Power!.Response);
        Assert.True(next.Sectors.Single(sector => sector.Id == "UTL").Demand >
            resumed.EconomySnapshot!.Sectors.Single(sector => sector.Id == "UTL").Demand);
    }

    [Fact]
    public void GreenTransitionWindLullHasAdvanceWarningAndRecovers()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var legacy = new Campaign(2025, Campaign.HydroGenerationRulesVersion, options: options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);

        Assert.Null(campaign.ForecastWindLull());
        for (int month = 1; month <= 8; month++)
        {
            if (month == 7)
                Assert.Equal((new DateOnly(2025, 9, 1), 0.48m), campaign.ForecastWindLull()!.Value);
            campaign.EndMonth(baseline);
            legacy.EndMonth(baseline);
        }

        var forecast = campaign.ForecastTrade(baseline).Economy.Power!;
        var normal = legacy.ForecastTrade(baseline).Economy.Power!;
        Assert.Equal(0.48m, forecast.WindLullShare);
        Assert.Equal(normal.WindCapacity * 0.48, forecast.WindCapacity, 6);
        Assert.True(forecast.WindOutput < normal.WindOutput);
        Assert.True(forecast.FuelBurned > normal.FuelBurned || forecast.TotalOutput < normal.TotalOutput);
        campaign.EndMonth(baseline);
        var settled = campaign.EconomySnapshot!.Power!;
        var saved = CampaignSave.Write(campaign, baseline);
        Assert.Equal(settled, CampaignSave.Read(saved).Campaign.EconomySnapshot!.Power);

        campaign.EndMonth(baseline);
        campaign.EndMonth(baseline);
        Assert.Null(campaign.ForecastWindLull());
        Assert.Null(campaign.ForecastTrade(baseline).Economy.Power!.WindLullShare);
    }

    [Fact]
    public void GreenTransitionHydropowerFollowsRainfallAndSurvivesReplay()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var legacy = new Campaign(2025, Campaign.SolarGenerationRulesVersion, options: options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var january = campaign.ForecastTrade(baseline).Economy.Power!;
        Assert.Equal(0.32, january.HydroCapacity);
        Assert.Equal(january.HydroCapacity, january.HydroOutput);
        Assert.True(january.FuelBurned < legacy.ForecastTrade(baseline).Economy.Power!.FuelBurned);

        for (int month = 1; month <= 6; month++)
        {
            campaign.EndMonth(baseline);
            legacy.EndMonth(baseline);
        }

        var july = campaign.ForecastDrought()[0];
        Assert.Equal(new DateOnly(2025, 7, 1), july.Month);
        Assert.Equal((0.059904m, 0.089856m), july.HydroCapacity!.Value);
        Assert.Null(legacy.ForecastDrought()[0].HydroCapacity);
        campaign.EndMonth(baseline);
        legacy.EndMonth(baseline);
        var dry = campaign.EconomySnapshot!;
        Assert.Equal(0.07488, dry.Power!.HydroCapacity);
        Assert.Equal(dry.Power.HydroCapacity, dry.Power.HydroOutput);
        Assert.Equal(0, legacy.EconomySnapshot!.Power!.HydroCapacity);
        var saved = CampaignSave.Write(campaign, baseline);
        var resumed = CampaignSave.Read(saved);
        Assert.Equal(dry.Power, resumed.Campaign.EconomySnapshot!.Power);
        Assert.Equal(saved, CampaignSave.Write(resumed.Campaign, baseline));
        var generation = resumed.Campaign.MetricHistory[^1].Find(MetricId.DomesticGeneration)!;
        Assert.Contains(generation.Contributors, source => source.Name == "Hydro" && source.Amount == dry.Power.HydroOutput);
    }

    [Fact]
    public void GreenTransitionSolarDisplacesThermalPowerAndSurvivesReplay()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, Campaign.SolarGenerationRulesVersion, options: options);
        var legacy = new Campaign(2025, Campaign.EnvironmentalNewsRulesVersion, options: options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);

        var forecast = campaign.ForecastTrade(baseline).Economy.Power!;
        var withoutSolar = legacy.ForecastTrade(baseline).Economy.Power!;
        Assert.Equal(0.124, forecast.SolarCapacity);
        Assert.Equal(forecast.SolarCapacity, forecast.SolarOutput);
        Assert.Equal(0, withoutSolar.SolarOutput);
        Assert.True(forecast.FuelBurned < withoutSolar.FuelBurned);
        Assert.Equal(withoutSolar.TotalOutput, forecast.TotalOutput, 6);

        var curtailed = PowerRules.V1.Dispatch(null, 7, 1, 1, null, 0, SolarRules.V1);
        Assert.Equal(0.5084, curtailed.SolarCapacity);
        Assert.Equal(0, curtailed.SolarOutput);
        Assert.Equal(1, curtailed.TotalOutput);

        campaign.EndMonth(baseline);
        var power = campaign.EconomySnapshot!.Power!;
        var saved = CampaignSave.Write(campaign, baseline);
        var restored = CampaignSave.Read(saved);
        Assert.Equal(power, restored.Campaign.EconomySnapshot!.Power);
        Assert.Equal(saved, CampaignSave.Write(restored.Campaign, baseline));
        var generation = restored.Campaign.MetricHistory[^1].Find(MetricId.DomesticGeneration)!;
        Assert.Contains(generation.Contributors, source => source.Name == "Solar" && source.Amount == power.SolarOutput);
    }

    [Fact]
    public void GreenTransitionGenerationReconcilesGridOutputAndFuelAcrossTheCampaign()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var earlier = new Campaign(2025, Campaign.ResourceReservesRulesVersion, options: options);
        var windAndThermal = new Campaign(2025, Campaign.EnvironmentalNewsRulesVersion, options: options);
        var draft = new CampaignDecision(TaxPolicy.Baseline);
        decimal openingFuel = 0.5m;
        bool imported = false;
        bool fuelLimited = false;
        while (!campaign.Snapshot.IsComplete)
        {
            var forecast = campaign.ForecastTrade(draft);
            var current = campaign.AdvanceMonth(draft).PlayerCountry.Systems!;
            earlier.EndMonth(draft);
            var power = current.Economy!.Power!;
            var utilities = current.Economy.Sectors.Single(sector => sector.Id == "UTL");
            var extraction = current.Economy.Sectors.Single(sector => sector.Id == "EXT");
            Assert.Equal(power.WindOutput + power.SolarOutput + power.HydroOutput + power.ThermalOutput, utilities.Output, 6);
            Assert.InRange(power.SolarOutput, 0, power.SolarCapacity);
            Assert.InRange(power.HydroOutput, 0, power.HydroCapacity);
            Assert.InRange(utilities.Output, 0, power.GridCapacity);
            var generation = campaign.MetricHistory[^1].Find(MetricId.DomesticGeneration)!;
            var stock = campaign.MetricHistory[^1].Find(MetricId.PowerFuelStock)!;
            Assert.Equal(utilities.Output, generation.Value);
            var renewable = campaign.MetricHistory[^1].Find(MetricId.RenewableGenerationShare)!;
            Assert.Equal((utilities.Output - power.ThermalOutput) / utilities.Output * 100, renewable.Value, 6);
            Assert.Equal(renewable.Value, renewable.Contributors.Sum(source => source.Amount), 6);
            Assert.InRange(renewable.Value, 0, 100);
            Assert.Equal((double)power.ClosingFuel, stock.Value);
            Assert.Equal(MetricConfidence.Reconciled, generation.Provenance.Confidence);
            Assert.Equal(MetricConfidence.Reconciled, stock.Provenance.Confidence);
            Assert.InRange(power.WindOutput, 0, power.WindCapacity);
            Assert.InRange(power.ThermalOutput, 0, power.ThermalCapacity);
            Assert.Equal(openingFuel, power.OpeningFuel);
            Assert.InRange(power.FuelBurned, 0, power.OpeningFuel + power.ImportedFuel);
            Assert.Equal(power.FuelReservedForNextMonth, extraction.FuelReserved);
            Assert.Equal((double)power.ImportedFuel, current.Trade!.Flows.Sum(flow => flow.FuelImportQuantity), 6);
            Assert.Equal((double)forecast.Economy.Power!.ImportedFuel,
                forecast.Trade.Flows.Sum(flow => flow.FuelImportQuantity), 6);
            openingFuel = power.ClosingFuel;
            windAndThermal.EndMonth(draft);
            var legacyPower = windAndThermal.EconomySnapshot!.Power!;
            imported |= legacyPower.ImportedFuel > 0;
            fuelLimited |= legacyPower.FuelLimited;
        }
        Assert.True(imported);
        Assert.True(fuelLimited);
        Assert.Null(earlier.EconomySnapshot!.Power);
        var save = CampaignSave.Write(campaign, draft);
        var restored = CampaignSave.Read(save);
        Assert.Equal(campaign.EconomySnapshot!.Power, restored.Campaign.EconomySnapshot!.Power);
        Assert.Equal(campaign.MetricHistory[^1].Find(MetricId.PowerFuelStock)!.Value,
            restored.Campaign.MetricHistory[^1].Find(MetricId.PowerFuelStock)!.Value);
        Assert.Equal(save, CampaignSave.Write(restored.Campaign, restored.PendingDecision));
    }

    [Fact]
    public void GreenTransitionEmissionsReconcileAndSurviveReplay()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, Campaign.EmissionsRulesVersion, options: options);
        var old = new Campaign(2025, Campaign.PowerGenerationRulesVersion, options: options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        campaign.EndMonth(baseline);
        old.EndMonth(baseline);

        var economy = campaign.EconomySnapshot!;
        var emissions = economy.Emissions!;
        Assert.Equal((double)Math.Round(economy.Power!.FuelBurned * 1.8m, 6), emissions.Power);
        Assert.Equal(economy.Sectors.Single(sector => sector.Id == "MAN").Output * 0.04, emissions.Manufacturing, 6);
        Assert.Equal(economy.Sectors.Single(sector => sector.Id == "AGR").Output * 0.025, emissions.Agriculture, 6);
        var reading = campaign.MetricHistory[^1].Find(MetricId.MonthlyEmissions)!;
        Assert.Equal(emissions.Total, reading.Contributors.Sum(contributor => contributor.Amount), 6);
        Assert.Equal(MetricConfidence.Reconciled, reading.Provenance.Confidence);
        Assert.Null(old.EconomySnapshot!.Emissions);
        Assert.Equal(old.EconomySnapshot.Output, economy.Output);

        var restored = CampaignSave.Read(CampaignSave.Write(campaign, baseline));
        Assert.Equal(emissions, restored.Campaign.EconomySnapshot!.Emissions);
        Assert.Equal(reading.Value, restored.Campaign.MetricHistory[^1].Find(MetricId.MonthlyEmissions)!.Value);
    }

    [Fact]
    public void GreenTransitionWaterStressConstrainsFoodAndConservationHelps()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        decimal opening = 1.2m;
        while (!campaign.ForecastTrade(baseline).Economy.Water!.ConstrainsOutput)
        {
            Assert.False(campaign.Snapshot.IsComplete);
            campaign.EndMonth(baseline);
            var settled = campaign.EconomySnapshot!.Water!;
            Assert.Equal(opening, settled.OpeningStock);
            Assert.InRange(settled.ClosingStock, 0, 1.5m);
            opening = settled.ClosingStock;
            Assert.False(campaign.Snapshot.IsComplete);
        }

        var conserve = baseline with { PolicyId = 37 };
        var dry = campaign.ForecastTrade(baseline).Economy;
        var efficient = campaign.ForecastTrade(conserve).Economy;
        Assert.Equal(0.1m, campaign.PreviewWaterConservation(37));
        Assert.Equal(dry.Water!.WaterPerUnit * 0.9m, efficient.Water!.WaterPerUnit);
        Assert.True(efficient.Sectors.Single(sector => sector.Id == "AGR").Output >
            dry.Sectors.Single(sector => sector.Id == "AGR").Output);
        campaign.EndMonth(conserve);
        var saved = CampaignSave.Write(campaign, baseline);
        var reopened = CampaignSave.Read(saved);
        Assert.Equal(campaign.EconomySnapshot!.Water, reopened.Campaign.EconomySnapshot!.Water);
        Assert.Equal(saved, CampaignSave.Write(reopened.Campaign, reopened.PendingDecision));
    }

    [Fact]
    public void GreenTransitionFuelPriorityReallocatesSharedImportSupply()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, Campaign.FuelPriorityRulesVersion, options: options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var priority = baseline with { PolicyId = 20 };
        Assert.Equal(0.6m, campaign.PreviewFuelImportPriority(20));
        Assert.Null(campaign.PreviewFuelImportPriority(0));
        var older = new Campaign(2025, Campaign.WaterEfficiencyRulesVersion, options: options);
        Assert.Null(older.PreviewFuelImportPriority(20));

        bool reallocated = false;
        while (!campaign.Snapshot.IsComplete)
        {
            var usual = campaign.ForecastTrade(baseline).Economy;
            var urgent = campaign.ForecastTrade(priority).Economy;
            var ordinaryInputs = usual.Sectors.Single(sector => sector.Id == "EXT").Inventory!;
            var priorityInputs = urgent.Sectors.Single(sector => sector.Id == "EXT").Inventory!;
            if (usual.Power!.FuelLimited && urgent.Power!.ImportedFuel > usual.Power.ImportedFuel)
            {
                Assert.True(urgent.Power.ThermalOutput > usual.Power.ThermalOutput);
                Assert.True(priorityInputs.Imported < ordinaryInputs.Imported);
                Assert.InRange(urgent.Power.ImportedFuel + priorityInputs.Imported, 0,
                    usual.Power.ImportedFuel + ordinaryInputs.Imported + 0.000002m);
                campaign.EndMonth(priority);
                var replay = CampaignSave.Read(CampaignSave.Write(campaign, baseline)).Campaign;
                Assert.Equal(campaign.EconomySnapshot!.Power, replay.EconomySnapshot!.Power);
                reallocated = true;
                break;
            }
            campaign.EndMonth(baseline);
        }
        Assert.True(reallocated);
    }

    [Fact]
    public void GreenTransitionWaterMeterInvestmentConservesWaterInLaterMonths()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var previousRules = new Campaign(2025, Campaign.DrySpellRulesVersion, options: options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var meters = baseline with { PolicyId = 37 };
        campaign.EndMonth(meters);
        previousRules.EndMonth(meters);

        var installed = campaign.EconomySnapshot!.Water!;
        Assert.Equal(0.045m, installed.WaterPerUnit);
        Assert.Equal(0.035m, installed.ConservationNextMonth);
        Assert.Equal(0m, previousRules.EconomySnapshot!.Water!.ConservationNextMonth);
        var forecast = campaign.ForecastTrade(baseline).Economy.Water!;
        Assert.Equal(0.04825m, forecast.WaterPerUnit);
        Assert.Equal(0.0315m, forecast.ConservationNextMonth);
        Assert.Equal(0.05m, previousRules.ForecastTrade(baseline).Economy.Water!.WaterPerUnit);
        var restored = CampaignSave.Read(CampaignSave.Write(campaign, baseline)).Campaign;
        Assert.Equal(forecast, restored.ForecastTrade(baseline).Economy.Water);
        Assert.Equal(campaign.ForecastDrought().ToArray(), restored.ForecastDrought().ToArray());
        Assert.Equal(0.15m, WaterEfficiencyRules.V1.NextGain(0.15m, funded: true));
        campaign.EndMonth(baseline);
        restored.EndMonth(baseline);
        Assert.Equal(CampaignSave.Write(campaign, baseline), CampaignSave.Write(restored, baseline));
    }

    [Fact]
    public void GreenTransitionDrySpellReducesRechargeAndRecovers()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, Campaign.DrySpellRulesVersion, options: options);
        var older = new Campaign(2025, Campaign.CultivableLandRulesVersion, options: options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        for (int month = 1; month <= 4; month++)
        {
            campaign.EndMonth(baseline);
            older.EndMonth(baseline);
            Assert.Equal(older.EconomySnapshot!.Water, campaign.EconomySnapshot!.Water);
        }
        Assert.Equal(0.88m, campaign.ForecastDrought()[0].RechargeMultiplier);
        Assert.Equal(1m, older.ForecastDrought()[0].RechargeMultiplier);
        for (int month = 5; month <= 7; month++)
        {
            campaign.EndMonth(baseline);
            older.EndMonth(baseline);
            Assert.True(campaign.EconomySnapshot!.Water!.Recharge < older.EconomySnapshot!.Water!.Recharge);
        }

        var july = campaign.EconomySnapshot!;
        Assert.Equal(new RechargeAnomaly(0.26m, 0.72m), july.Water!.Anomaly);
        Assert.True(july.Water.ConstrainsOutput);
        Assert.True(july.Sectors.Single(sector => sector.Id == "AGR").Output <
            older.EconomySnapshot!.Sectors.Single(sector => sector.Id == "AGR").Output);
        var restored = CampaignSave.Read(CampaignSave.Write(campaign, baseline));
        Assert.Equal(july.Water, restored.Campaign.EconomySnapshot!.Water);
        Assert.Equal(campaign.ForecastDrought().ToArray(), restored.Campaign.ForecastDrought().ToArray());
        var reading = restored.Campaign.MetricHistory[^1].Find(MetricId.AgriculturalReservoir)!;
        Assert.Equal((double)july.Water.ClosingStock, reading.Value);
        Assert.Equal((double)july.Water.OpeningStock, reading.PreviousValue);
        Assert.Equal(MetricConfidence.Reconciled, reading.Provenance.Confidence);
        Assert.Contains(reading.Contributors, factor => factor.Name == "Dry spell" && factor.Amount < 0);
        Assert.Contains(reading.Contributors, factor => factor.Name == "Farm withdrawals" && factor.Amount < 0);

        campaign.EndMonth(baseline);
        var dry = campaign.EconomySnapshot!;
        campaign.EndMonth(baseline);
        var recovery = campaign.EconomySnapshot!;
        Assert.Equal(new RechargeAnomaly(0.40m, 1.25m), recovery.Water!.Anomaly);
        Assert.True(recovery.Sectors.Single(sector => sector.Id == "AGR").Output >
            dry.Sectors.Single(sector => sector.Id == "AGR").Output);
    }

    [Fact]
    public void GreenTransitionDroughtOutlookBoundsStorageAndWarnsOfShortages()
    {
        var campaign = new Campaign(2025, new CampaignOptions(Scenario: CampaignScenario.GreenTransition));
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var opening = campaign.ForecastDrought();
        Assert.Equal(3, opening.Length);
        Assert.Equal(new DateOnly(2025, 1, 1), opening[0].Month);
        Assert.Equal(0.6m, opening[0].DryClosingStock);
        Assert.Equal(0.6m, opening[0].WetClosingStock);
        Assert.DoesNotContain(opening, month => month.WetShortfall > 0);

        bool warned = false;
        while (!campaign.World.Calendar.IsComplete)
        {
            var forecast = campaign.ForecastDrought();
            Assert.Equal(Math.Min(3, campaign.World.Calendar.MonthsRemaining), forecast.Length);
            Assert.All(forecast, month =>
            {
                Assert.InRange(month.DryClosingStock, 0, month.WetClosingStock);
                Assert.InRange(month.WetClosingStock, 0, 1.5m);
                Assert.InRange(month.WetShortfall, 0, month.DryShortfall);
            });
            warned |= forecast.Any(month => month.DryShortfall > 0 && month.WetShortfall < month.DryShortfall);
            campaign.EndMonth(baseline);
        }

        Assert.True(warned);
        Assert.Empty(campaign.ForecastDrought());
    }

    [Fact]
    public void GreenTransitionLandLimitsYieldsAndTracksConversionByConstruction()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var opening = campaign.ForecastTrade(baseline).Economy;
        Assert.Equal(9.8m, opening.Land!.AvailableArea);
        Assert.Equal(0m, opening.Land.ConvertedArea);
        Assert.Equal(19.6, opening.Land.OutputLimit, 6);

        var preservation = campaign.ForecastTrade(baseline with { PolicyId = 1 }).Economy.Land!;
        Assert.Equal(opening.Land.AvailableArea, preservation.AvailableArea);
        Assert.True(preservation.OutputLimit > opening.Land.OutputLimit);
        campaign.EndMonth(baseline);
        var january = campaign.EconomySnapshot!;
        var february = campaign.ForecastTrade(baseline).Economy;
        Assert.Equal(january.Land!.AvailableArea, february.Land!.OpeningArea);
        double construction = january.Sectors.Single(sector => sector.Id == "CON").Output;
        Assert.True(construction > 0);
        Assert.Equal(Math.Round((decimal)construction * 0.003m, 6), february.Land.ConvertedArea);
        Assert.InRange(february.Sectors.Single(sector => sector.Id == "AGR").Output, 0, february.Land.OutputLimit);
        Assert.True(CultivableLandRules.V1.Allocate(january, null, -0.06, plannedOutput: 20).ConstrainsOutput);

        campaign.EndMonth(baseline);
        var restored = CampaignSave.Read(CampaignSave.Write(campaign, baseline));
        Assert.Equal(campaign.EconomySnapshot!.Land, restored.Campaign.EconomySnapshot!.Land);
        var older = new Campaign(2025, Campaign.AirPollutionRulesVersion, options: options);
        older.EndMonth(baseline);
        Assert.Null(older.EconomySnapshot!.Land);
    }

    [Fact]
    public void GreenTransitionFoodCoverageCountsOnlyFoodOnTheDomesticMarket()
    {
        var campaign = new Campaign(2025, new CampaignOptions(Scenario: CampaignScenario.GreenTransition));
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        var forecast = campaign.ForecastTrade(baseline);
        var economy = forecast.Economy with
        {
            Sectors = forecast.Economy.Sectors.Select(sector => sector.Id == "AGR"
                ? sector with { Demand = 10, Output = 5, PriceIndex = 120 } : sector).ToImmutableArray()
        };
        var trade = forecast.Trade with
        {
            Flows =
            [
                new("Partner", "AGR", 0, 3, 0, 3, 0, new CountryId(2), IntermediateImportQuantity: 1),
                new("Partner", "MAN", 0, 4, 0, 4, 0, new CountryId(2)),
            ],
        };
        var food = FoodSupply.Account(economy, trade);
        Assert.Equal(5, food.Domestic);
        Assert.Equal(2, food.Imports);
        Assert.Equal(3, food.Unmet);
        Assert.Equal(0.7, food.Coverage, 6);
        Assert.Equal(Math.Round(economy.Wages!.NominalIndex / 120 * 100, 6), food.WagePurchasingPower);

        campaign.EndMonth(baseline);
        var settled = FoodSupply.Account(campaign.EconomySnapshot!, campaign.TradeSnapshot!);
        var reading = campaign.MetricHistory[^1].Find(MetricId.DomesticFoodCoverage)!;
        Assert.Equal(settled.Coverage * 100, reading.Value);
        Assert.Equal(reading.Value, reading.Contributors.Sum(contributor => contributor.Amount), 6);
        var restored = CampaignSave.Read(CampaignSave.Write(campaign, baseline)).Campaign;
        Assert.Equal(reading.Value, restored.MetricHistory[^1].Find(MetricId.DomesticFoodCoverage)!.Value);
    }

    [Fact]
    public void GreenTransitionAirPollutionCarriesOverAndLimitsExposedSectors()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, Campaign.AirPollutionRulesVersion, options: options);
        var older = new Campaign(2025, Campaign.AgriculturalWaterRulesVersion, options: options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        campaign.EndMonth(baseline);
        older.EndMonth(baseline);
        var january = campaign.EconomySnapshot!;
        Assert.Equal(0, january.Air!.OpeningStock);
        Assert.Equal(0, january.Air.AgricultureOutputLoss);
        Assert.Equal(Math.Round(january.Power!.FuelBurned * 0.8m, 6), january.Air.Power);
        Assert.Equal(Math.Round((decimal)january.Sectors.Single(sector => sector.Id == "MAN").Output * 0.05m, 6),
            january.Air.Manufacturing);
        Assert.True(january.Air.ClosingStock > 0);
        Assert.Equal(older.EconomySnapshot!.Output, january.Output);

        var forecast = campaign.ForecastTrade(baseline).Economy;
        var clean = older.ForecastTrade(baseline).Economy;
        Assert.Equal(january.Air.ClosingStock, forecast.Air!.OpeningStock);
        Assert.Equal(Math.Round(january.Air.ClosingStock * 0.4m, 6), forecast.Air.Dispersed);
        Assert.InRange(forecast.Air.AgricultureOutputLoss, 0.000001, 0.04);
        Assert.InRange(forecast.Air.ManufacturingOutputLoss, 0.000001, 0.025);
        Assert.Null(clean.Air);
        Assert.True(forecast.Sectors.Single(sector => sector.Id == "MAN").Output <
            clean.Sectors.Single(sector => sector.Id == "MAN").Output);

        campaign.EndMonth(baseline);
        var actual = campaign.EconomySnapshot!.Air!;
        var reading = campaign.MetricHistory[^1].Find(MetricId.AirPollution)!;
        Assert.Equal((double)actual.ClosingStock, reading.Value);
        Assert.Equal((double)january.Air.ClosingStock, reading.PreviousValue);
        Assert.Equal(reading.Value, reading.Contributors.Sum(contributor => contributor.Amount), 6);
        var saved = CampaignSave.Write(campaign, baseline);
        var restored = CampaignSave.Read(saved);
        Assert.Equal(actual, restored.Campaign.EconomySnapshot!.Air);
        Assert.Equal(saved, CampaignSave.Write(restored.Campaign, restored.PendingDecision));
    }

    [Fact]
    public void GreenTransitionExtractionDepletesReservesAndLimitsLaterOutput()
    {
        var options = new CampaignOptions(Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        double remaining = 68;
        bool constrained = false;
        while (!campaign.Snapshot.IsComplete)
        {
            var sectors = campaign.AdvanceMonth(baseline).PlayerCountry.Systems!.Economy!.Sectors;
            var extraction = sectors.Single(sector => sector.Id == "EXT");
            var reserve = extraction.Reserve!;
            Assert.Equal(remaining, reserve.Opening);
            Assert.Equal(extraction.Output, reserve.Extracted);
            Assert.InRange(reserve.Extracted, 0, remaining);
            Assert.All(sectors.Where(sector => sector.Id != "EXT"), sector => Assert.Null(sector.Reserve));
            remaining = reserve.Remaining;
            constrained |= reserve.ConstrainsOutput;
        }
        Assert.True(constrained);
        Assert.InRange(remaining, 0, 0.0001);

        var saved = CampaignSave.Write(campaign, baseline);
        var reopened = CampaignSave.Read(saved);
        Assert.Equal(saved, CampaignSave.Write(reopened.Campaign, reopened.PendingDecision));
        Assert.Equal(remaining, reopened.Campaign.EconomySnapshot!.Sectors.Single(sector => sector.Id == "EXT").Reserve!.Remaining);
        var older = new Campaign(2025, Campaign.SectorSkillsRulesVersion, options: options);
        older.EndMonth(baseline);
        Assert.All(older.EconomySnapshot!.Sectors, sector => Assert.Null(sector.Reserve));
    }

    [Fact]
    public void GreenTransitionAppliesGridStressAndRecoversItsGoalsAfterHandover()
    {
        var options = new CampaignOptions(CampaignLength.Short, Scenario: CampaignScenario.GreenTransition);
        var campaign = new Campaign(2025, options);
        var harbor = new Campaign(2025);
        var baseline = new CampaignDecision(TaxPolicy.Baseline);
        Assert.Equal("green-transition", campaign.World.ScenarioId);
        Assert.Throws<ArgumentException>(() => new Campaign(2025, Campaign.ForeignPriorityRulesVersion, options: options));

        for (int month = 0; month < 3; month++)
        {
            campaign.AdvanceMonth(baseline);
            harbor.AdvanceMonth(baseline);
        }
        Assert.Equal(0.88,
            campaign.EconomySnapshot!.Sectors.Single(sector => sector.Id == "UTL").Capacity /
            harbor.EconomySnapshot!.Sectors.Single(sector => sector.Id == "UTL").Capacity, 6);
        var before = Assert.Single(campaign.Objectives, item => item.Id == CampaignObjectiveId.UtilityCoverage);
        Assert.Equal(CampaignObjectiveStatus.InProgress, before.Status);
        var grid = campaign.MetricHistory[^1].Find(MetricId.DomesticUtilityCoverage)!;
        Assert.Equal(before.Value, grid.Value);
        Assert.Equal(MetricConfidence.Reconciled, grid.Provenance.Confidence);
        Assert.Contains(grid.Contributors, contributor => contributor.Name == "Domestic utility output" && contributor.Amount < 0);
        Assert.Equal(MetricConfidence.Reconciled, campaign.MetricHistory[^1].Find(MetricId.NonExtractionOutputGrowth)!.Provenance.Confidence);

        var pending = new CampaignDecision(TaxPolicy.Baseline, PolicyId: 5);
        var save = CampaignSave.Read(CampaignSave.Write(campaign, pending));
        Assert.Equal(options, save.Campaign.Options);
        Assert.Equal(grid.Value, save.Campaign.MetricHistory[^1].Find(MetricId.DomesticUtilityCoverage)!.Value);
        Assert.Equal(pending, save.PendingDecision);
        campaign.AdvanceMonth(pending);
        save.Campaign.AdvanceMonth(save.PendingDecision);
        var after = Assert.Single(campaign.Objectives, item => item.Id == CampaignObjectiveId.UtilityCoverage);
        Assert.True(after.Value > before.Value);
        while (!campaign.Snapshot.IsComplete)
        {
            campaign.AdvanceMonth(baseline);
            save.Campaign.AdvanceMonth(baseline);
        }
        foreach (var result in new[] { campaign, save.Campaign })
            result.CompleteGovernment(result.GovernmentOptions[0].ChosenPartner);
        Assert.Equal(campaign.LegacyReport!.Score, save.Campaign.LegacyReport!.Score);
        Assert.Equal(campaign.Objectives.ToArray(), save.Campaign.Objectives.ToArray());
        Assert.Equal(CampaignSave.Write(campaign, baseline), CampaignSave.Write(save.Campaign, baseline));
    }

    [Fact]
    public void VersionTwentyOneContinuesToLoadHarborRecovery()
    {
        var original = new Campaign(2025, Campaign.CampaignObjectiveRulesVersion);
        var file = CampaignSave.Write(original, TaxPolicy.Baseline);
        var loaded = CampaignSave.Read(file);
        Assert.Equal(21, file[4]);
        Assert.Equal(CampaignScenario.HarborRecovery, loaded.Campaign.Options.Scenario);
        Assert.Equal(original.Objectives.ToArray(), loaded.Campaign.Objectives.ToArray());
        Assert.Equal(file, CampaignSave.Write(loaded.Campaign, TaxPolicy.Baseline));
    }
}

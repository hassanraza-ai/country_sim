using System.Buffers;
using System.Security.Cryptography;
using System.Text.Json;
using MessagePack;
using Sovereign.Core;
using Xunit;
using ZstdSharp;

namespace Sovereign.Tests;

public sealed class DiplomacyTests
{
    private static readonly CountryId Northshore = new(2);
    private static readonly CountryId Eastmark = new(3);

    [Theory]
    [InlineData(DiplomaticAction.StateVisit, 0.18, 8, 7)]
    [InlineData(DiplomaticAction.Summit, 0.24, 2, 2)]
    [InlineData(DiplomaticAction.Sanctions, 0, -16, -12)]
    [InlineData(DiplomaticAction.Aid, 0.65, 12, 9)]
    [InlineData(DiplomaticAction.CulturalExchange, 0.32, 6, 5)]
    public void AllFiveOrdersApplyToTheSelectedPartnerAndSave(DiplomaticAction action, double cost, int warmth, int trust)
    {
        var campaign = new Campaign(2025);
        var command = new CampaignDecision(TaxPolicy.Baseline, Diplomacy: new(Northshore, action));
        var saved = CampaignSave.Read(CampaignSave.Write(campaign, command));
        Assert.Equal(command, saved.PendingDecision);
        saved.Campaign.EndMonth(saved.PendingDecision);
        var result = saved.Campaign;
        Assert.Equal(5, result.DiplomaticActions.Length);
        Assert.Equal(4, result.DiplomaticAgreements.Length);
        Assert.Equal(new BilateralRelation(Northshore, 25 + warmth, 35 + trust), Relation(result, Northshore));
        Assert.Equal(Relation(campaign, Eastmark), Relation(result, Eastmark));
        Assert.Equal(cost, result.Snapshot.LastReport!.DiplomaticSpending);
        Assert.Equal(action == DiplomaticAction.CulturalExchange ? 0.0015 : 0, result.Snapshot.LastReport.DiplomaticDemandEffect);
        Assert.Equal(command.Diplomacy, result.World.Diplomacy!.LastDispatch!.Order);
        byte[] settled = CampaignSave.Write(result, TaxPolicy.Baseline);
        var reopened = CampaignSave.Read(settled).Campaign;
        Assert.Equal(settled, CampaignSave.Write(reopened, TaxPolicy.Baseline));
    }

    [Fact]
    public void SanctionsReduceTradeExpireAndCannotBreachASignedAgreement()
    {
        var campaign = new Campaign(2025);
        var baseline = new Campaign(2025);
        Step(campaign, Northshore, DiplomaticAction.Sanctions);
        baseline.EndMonth(TaxPolicy.Baseline);
        Assert.True(Exports(campaign, Northshore) < Exports(baseline, Northshore));
        Assert.Equal(new DateOnly(2025, 3, 1), Assert.Single(campaign.World.Diplomacy!.Sanctions).Expires);
        var repeat = new DiplomaticOrder(Northshore, DiplomaticAction.Sanctions);
        Assert.NotNull(campaign.PreviewDiplomacy(repeat).BlockedReason);
        Assert.Throws<ArgumentException>(() => campaign.EndMonth(new CampaignDecision(TaxPolicy.Baseline, Diplomacy: repeat)));
        campaign.EndMonth(TaxPolicy.Baseline);
        Assert.Empty(campaign.World.Diplomacy!.Sanctions);
        Assert.Null(campaign.PreviewDiplomacy(repeat).BlockedReason);

        var signatory = new Campaign(2025);
        Step(signatory, Northshore, DiplomaticAction.Summit, AgreementKind.Cultural);
        Assert.NotNull(signatory.PreviewDiplomacy(repeat).BlockedReason);
    }

    [Fact]
    public void TradeAgreementActivatesNextMonthAndOnlyChangesBilateralTerms()
    {
        var campaign = new Campaign(2025);
        var comparison = new Campaign(2025);
        Step(campaign, Northshore, DiplomaticAction.StateVisit);
        Step(comparison, Northshore, DiplomaticAction.StateVisit);
        Step(campaign, Northshore, DiplomaticAction.Summit, AgreementKind.Trade);
        Step(comparison, Northshore, DiplomaticAction.Summit);
        var signed = Assert.Single(campaign.World.Diplomacy!.Agreements);
        Assert.Equal(Northshore, signed.Partner);
        Assert.Equal(new DateOnly(2025, 3, 1), signed.Starts);
        Assert.Equal(Exports(comparison, Northshore), Exports(campaign, Northshore));
        campaign.EndMonth(TaxPolicy.Baseline);
        comparison.EndMonth(TaxPolicy.Baseline);
        Assert.True(Exports(campaign, Northshore) > Exports(comparison, Northshore));

        int heat = campaign.Policies.Single(item => item.Title == "Heating bill credit").Id;
        for (int index = 0; index < 3; index++)
            campaign.EndMonth(new CampaignDecision(TaxPolicy.Baseline, TariffPolicy.Raised, PolicyId: heat));
        var imports = campaign.TradeSnapshot!.Flows.Where(flow => flow.ImportValue > 0.002).ToArray();
        foreach (var partner in new[] { Northshore, Eastmark })
        {
            var bilateral = imports.Where(flow => flow.PartnerId == partner).ToArray();
            Assert.NotEmpty(bilateral);
            Assert.All(bilateral, flow => Assert.Equal(flow.ImportValue * (partner == Northshore ? 0.075 : 0.15),
                flow.TariffRevenue, 5));
        }
        Assert.Empty(campaign.World.Diplomacy!.Agreements);
    }

    [Fact]
    public void CulturalAgreementFundsExchangesAndBuildsTrustUntilExpiry()
    {
        var campaign = new Campaign(2025);
        Step(campaign, Northshore, DiplomaticAction.Summit, AgreementKind.Cultural);
        for (int index = 0; index < 4; index++)
        {
            campaign.EndMonth(TaxPolicy.Baseline);
            Assert.Equal(0.06, campaign.Snapshot.LastReport!.DiplomaticSpending);
            Assert.Equal(0.003, campaign.Snapshot.LastReport.DiplomaticDemandEffect);
        }
        Assert.Equal(45, Relation(campaign, Northshore).Trust);
        Assert.Empty(campaign.World.Diplomacy!.Agreements);
        campaign.EndMonth(TaxPolicy.Baseline);
        Assert.Equal(0, campaign.Snapshot.LastReport!.DiplomaticDemandEffect);
        Assert.Equal(0, campaign.Snapshot.LastReport.DiplomaticSpending);
    }

    [Fact]
    public void NonAggressionPactSettlesTheWestRidgeDispute()
    {
        var campaign = new Campaign(2025);
        BuildEastmarkRelations(campaign);
        Step(campaign, Eastmark, DiplomaticAction.Summit, AgreementKind.NonAggression);
        Assert.Equal(ConflictPhase.Pending, campaign.World.PlayerCountry.Systems!.Conflict!.Phase);
        campaign.EndMonth(new CampaignDecision(TaxPolicy.Baseline, Conflict: ConflictOrder.Resupply));
        var conflict = campaign.World.PlayerCountry.Systems!.Conflict!;
        Assert.Equal(ConflictPhase.Settled, conflict.Phase);
        Assert.Equal(SettlementTerms.MonitoredTruce, conflict.Settlement);
        Assert.Equal(0, campaign.Snapshot.LastReport!.ConflictSpending);
        var restored = CampaignSave.Read(CampaignSave.Write(campaign, TaxPolicy.Baseline)).Campaign;
        Assert.Equal(conflict.Settlement, restored.World.PlayerCountry.Systems!.Conflict!.Settlement);
    }

    [Fact]
    public void PortsForumRequiresBothPartnersAndReducesTheirLandedPricesForDues()
    {
        var early = new Campaign(2025);
        var membership = new DiplomaticOrder(Northshore, DiplomaticAction.Summit, AgreementKind.PortsForum);
        Assert.NotNull(early.PreviewDiplomacy(membership).RefusalReason);
        Step(early, Northshore, DiplomaticAction.Summit, AgreementKind.PortsForum);
        Assert.Empty(early.World.Diplomacy!.Agreements);
        Assert.Contains("Proposal declined", early.World.Diplomacy.LastDispatch!.Result);
        Assert.Equal(0.24, early.Snapshot.LastReport!.DiplomaticSpending);

        var campaign = new Campaign(2025);
        var comparison = new Campaign(2025);
        BuildEastmarkRelations(campaign);
        BuildEastmarkRelations(comparison);
        Step(campaign, Northshore, DiplomaticAction.Summit, AgreementKind.PortsForum);
        Step(comparison, Northshore, DiplomaticAction.Summit);
        var membershipTerms = Assert.Single(campaign.World.Diplomacy!.Agreements);
        Assert.Null(membershipTerms.Partner);
        Assert.Null(membershipTerms.Expires);
        int heat = campaign.Policies.Single(item => item.Title == "Heating bill credit").Id;
        var decision = new CampaignDecision(TaxPolicy.Baseline, TariffPolicy.Raised, PolicyId: heat);
        for (int index = 0; index < 3; index++)
        {
            campaign.EndMonth(decision);
            comparison.EndMonth(decision);
            Assert.Equal(0.14, campaign.Snapshot.LastReport!.DiplomaticSpending);
        }
        foreach (var partner in new[] { Northshore, Eastmark })
        {
            var favorable = Assert.Single(campaign.TradeSnapshot!.Flows, flow => flow.PartnerId == partner && flow.SectorId == "UTL");
            var original = Assert.Single(comparison.TradeSnapshot!.Flows, flow => flow.PartnerId == partner && flow.SectorId == "UTL");
            Assert.True(favorable.ImportQuantity > 0);
            Assert.Equal(original.ImportQuantity, favorable.ImportQuantity);
            Assert.True(favorable.ImportValue < original.ImportValue);
        }
    }

    [Fact]
    public void VersionTenRetainsItsElectionAndCannotQueueDiplomaticOrders()
    {
        var campaign = new Campaign(2025);
        var v10World = campaign.World with
        {
            Diplomacy = null, Governance = null, ProgramSchedule = default, DiplomaticSchedule = default,
            ConflictSchedule = default,
        };
        var buffer = new ArrayBufferWriter<byte>();
        var writer = new MessagePackWriter(buffer);
        writer.WriteArrayHeader(5);
        writer.Write(v10World.ScenarioId);
        writer.Write(2025UL);
        writer.WriteArrayHeader(6);
        writer.Write((int)TaxPolicy.Baseline);
        writer.Write((int)TariffPolicy.Standard);
        writer.Write((int)ConflictOrder.Hold);
        writer.WriteNil();
        writer.Write(0);
        writer.Write((int)CampaignAction.None);
        writer.WriteArrayHeader(0);
        writer.Write(JsonSerializer.SerializeToUtf8Bytes(v10World,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));
        writer.Flush();
        using var compressor = new Compressor();
        var payload = compressor.Wrap(buffer.WrittenSpan);
        Span<byte> header = stackalloc byte[5 + SHA256.HashSizeInBytes];
        "SVRN"u8.CopyTo(header);
        header[4] = 10;
        SHA256.HashData(payload, header[5..]);
        var legacy = CampaignSave.Read([.. header, .. payload]).Campaign;
        Assert.True(legacy.HasElectionCampaign);
        Assert.Null(legacy.World.Diplomacy);
        Assert.Throws<ArgumentException>(() => Step(legacy, Northshore, DiplomaticAction.StateVisit));
        Assert.Equal(10, CampaignSave.Write(legacy, TaxPolicy.Baseline)[4]);
    }

    private static void Step(Campaign campaign, CountryId partner, DiplomaticAction action, AgreementKind agreement = AgreementKind.None) =>
        campaign.EndMonth(new CampaignDecision(TaxPolicy.Baseline, Diplomacy: new(partner, action, agreement)));

    private static void BuildEastmarkRelations(Campaign campaign)
    {
        Step(campaign, Eastmark, DiplomaticAction.StateVisit);
        Step(campaign, Eastmark, DiplomaticAction.Aid);
    }

    private static BilateralRelation Relation(Campaign campaign, CountryId partner) =>
        campaign.World.Diplomacy!.Relations.Single(item => item.Partner == partner);

    private static double Exports(Campaign campaign, CountryId partner) =>
        campaign.TradeSnapshot!.Flows.Where(flow => flow.PartnerId == partner).Sum(flow => flow.ExportQuantity);
}

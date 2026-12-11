using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum BriefingSignal
{
    Always, Opening, PendingDecisions, Deficit, Debt, Inflation, Unemployment, Shortage,
    ConflictActive, Ceasefire, Diplomacy, Sanctions, Campaigning, Formation, Handover, Agreement,
}

public enum NewsKind { Legacy, Briefing, Response, Effect, DelayedEffect, Crisis, Economy, Diplomacy, Election, Handover }

public sealed record HarborCharacter(string Id, string Name, string Role, string Biography);
public sealed record AdvisorHint(int Id, string Title, string CharacterId, BriefingSignal Signal,
    double Threshold, string Advice);
public sealed record GlossaryTerm(string Term, string Category, string Definition);
public sealed record CrisisDefinition(EventDefinition Event, string CharacterId, BriefingSignal Signal,
    double Threshold, int Priority, int FallbackTurn);
public sealed record NewspaperTemplate(NewsKind Kind, string Section, string Layout);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record HarborBriefings(
    int Version, int MinimumCrisisGap, int InboxLimit, ImmutableArray<HarborCharacter> Characters,
    ImmutableArray<AdvisorHint> Hints, ImmutableArray<GlossaryTerm> Glossary,
    ImmutableArray<CrisisDefinition> Crises, ImmutableArray<NewspaperTemplate> Templates)
{
    public static HarborBriefings V1 { get; } = Load();

    private static HarborBriefings Load()
    {
        var pack = ScenarioData.Load("Sovereign.HarborRecovery.Briefings.V1.json", ScenarioJsonContext.Default.HarborBriefings);
        if (pack.Version != 1 || pack.MinimumCrisisGap is < 2 or > 3 || pack.InboxLimit <= 0 ||
            pack.Characters is not { IsDefault: false, Length: 10 } || pack.Hints is not { IsDefault: false, Length: 20 } ||
            pack.Glossary is not { IsDefault: false, Length: >= 50 } || pack.Crises is not { IsDefault: false, Length: 10 } ||
            pack.Templates.IsDefault)
            throw new InvalidDataException("Harbor Recovery briefing content has an invalid version or catalog size.");

        var people = pack.Characters.Select(item => item.Id).ToHashSet(StringComparer.Ordinal);
        if (people.Count != 10 || pack.Characters.Any(item => Empty(item.Id, item.Name, item.Role, item.Biography) ||
                item.Id.Any(character => (character is < 'a' or > 'z') && character != '-')) ||
            pack.Hints.Select(item => item.Id).Distinct().Count() != 20 ||
            pack.Hints.Any(item => item.Id <= 0 || !people.Contains(item.CharacterId) || !Enum.IsDefined(item.Signal) ||
                item.Threshold < 0 || Empty(item.Title, item.Advice)) ||
            pack.Glossary.Select(item => item.Term).Distinct(StringComparer.OrdinalIgnoreCase).Count() != pack.Glossary.Length ||
            pack.Glossary.Any(item => Empty(item.Term, item.Category, item.Definition)) ||
            pack.Crises.Any(item => item.Event.Id <= 30 || item.Event.EarliestTurn < 2 || item.Event.Trigger != EventTrigger.ScheduledBriefing ||
                item.FallbackTurn < item.Event.EarliestTurn || item.FallbackTurn >= Scenario.HarborRecovery.DurationMonths ||
                item.Priority <= 0 || !people.Contains(item.CharacterId) || !Enum.IsDefined(item.Signal) || item.Threshold < 0) ||
            !pack.Templates.Select(item => item.Kind).Order().SequenceEqual(Enum.GetValues<NewsKind>().Skip(1)) ||
            pack.Templates.Any(item => Empty(item.Section, item.Layout) ||
                !item.Layout.Contains("{headline}", StringComparison.Ordinal) || !item.Layout.Contains("{detail}", StringComparison.Ordinal) ||
                item.Layout.Replace("{headline}", "").Replace("{detail}", "").Replace("{source}", "").IndexOfAny(['{', '}']) >= 0))
            throw new InvalidDataException("Harbor Recovery contains invalid briefing content.");

        return pack;
    }

    public HarborCharacter Character(string id) => Characters.Single(item => item.Id == id);
    public CrisisDefinition? Crisis(int eventId) => Crises.FirstOrDefault(item => item.Event.Id == eventId);

    public ImmutableArray<AdvisorHint> AdviceFor(WorldSnapshot world) =>
        Hints.Where(hint => Matches(hint.Signal, hint.Threshold, world))
            .OrderByDescending(hint => hint.Signal switch
            {
                BriefingSignal.Formation or BriefingSignal.Handover => 3,
                BriefingSignal.ConflictActive or BriefingSignal.Campaigning => 2,
                BriefingSignal.PendingDecisions => 1,
                _ => 0,
            }).ToImmutableArray();

    public string FormatNews(NewspaperEntry entry)
    {
        if (entry.Kind == NewsKind.Legacy)
            return $"{entry.Headline}\n{entry.Detail}";

        var template = Templates.Single(item => item.Kind == entry.Kind);
        string source = entry.CharacterId is { } id ? Character(id).Name : "Herald desk";
        return $"{template.Section}\n{template.Layout.Replace("{source}", source).Replace("{headline}", entry.Headline).Replace("{detail}", entry.Detail)}";
    }

    internal CrisisDefinition? SelectCrisis(WorldSnapshot world, EventTurn turn, DateOnly month)
    {
        DateOnly recent = month.AddMonths(-1);
        if (turn.Inbox.Count(item => item.RaisedIn >= recent) >= InboxLimit ||
            turn.Inbox.Any(item => Crisis(item.DefinitionId) is not null) ||
            turn.LastCrisisMonth is { } last && last.AddMonths(MinimumCrisisGap) > month)
            return null;

        int resolved = world.Calendar.MonthsResolved;
        return Crises.Where(item => resolved >= item.Event.EarliestTurn &&
                !turn.Cooldowns.Any(cooldown => cooldown.DefinitionId == item.Event.Id && cooldown.AvailableFrom > month))
            .Select(item => (Item: item, Urgent: Matches(item.Signal, item.Threshold, world)))
            .Where(candidate => candidate.Urgent || resolved >= candidate.Item.FallbackTurn)
            .OrderByDescending(candidate => candidate.Urgent)
            .ThenByDescending(candidate => candidate.Item.Priority)
            .ThenBy(candidate => candidate.Item.Event.Id)
            .Select(candidate => candidate.Item).FirstOrDefault();
    }

    private static bool Matches(BriefingSignal signal, double threshold, WorldSnapshot world)
    {
        var systems = world.PlayerCountry.Systems!;
        return signal switch
        {
            BriefingSignal.Always => true,
            BriefingSignal.Opening => world.Calendar.MonthsResolved == 0,
            BriefingSignal.PendingDecisions => world.Events?.Inbox.Length > threshold && !world.Calendar.IsComplete,
            BriefingSignal.Deficit => systems.LastReport?.BudgetBalance < -threshold,
            BriefingSignal.Debt => systems.PublicDebt > threshold,
            BriefingSignal.Inflation => systems.Economy?.MonthlyInflation > threshold,
            BriefingSignal.Unemployment => systems.Economy?.UnemploymentRate > threshold,
            BriefingSignal.Shortage => systems.Trade?.UnmetDomesticDemand > threshold,
            BriefingSignal.ConflictActive => systems.Conflict is { Phase: ConflictPhase.Active },
            BriefingSignal.Ceasefire => systems.Conflict is { Phase: ConflictPhase.Settled },
            BriefingSignal.Diplomacy => world.Diplomacy is not null && !world.Calendar.IsComplete,
            BriefingSignal.Sanctions => world.Diplomacy?.Sanctions.Length > 0,
            BriefingSignal.Campaigning => world.Calendar.DurationMonths - world.Calendar.MonthsResolved is > 0 and <= 3,
            BriefingSignal.Formation => world.Calendar.IsComplete && world.Government is null,
            BriefingSignal.Handover => world.Government is not null,
            BriefingSignal.Agreement => world.Diplomacy?.Agreements.Length > 0,
            _ => false,
        };
    }

    private static bool Empty(params string[] values) => values.Any(string.IsNullOrWhiteSpace);
}

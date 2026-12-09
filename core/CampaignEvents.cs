using System.Collections.Immutable;

namespace Sovereign.Core;

public enum EventTrigger
{
    ExportsRecorded,
    DomesticShortage,
    CeasefireReached,
}

public sealed record EventEffect(int DelayMonths, double Spending, double DemandGrowth, string Headline);
public sealed record EventOption(int Id, string Label, ImmutableArray<EventEffect> Effects);
public sealed record EventDefinition(
    int Id, string Title, string Briefing, EventTrigger Trigger, int EarliestTurn,
    double Threshold, int CooldownMonths, ImmutableArray<EventOption> Options);

public readonly record struct EventResponse(int InstanceId, int OptionId);
public sealed record QueuedEvent(int InstanceId, int DefinitionId, DateOnly RaisedIn);
public sealed record EventCooldown(int DefinitionId, DateOnly AvailableFrom);
public sealed record ScheduledEventEffect(int DefinitionId, int OptionId, int EffectIndex, DateOnly Due);
public sealed record NewspaperEntry(string Headline, string Detail);
public sealed record NewspaperEdition(DateOnly Month, ImmutableArray<NewspaperEntry> Entries);

public sealed record CampaignEventsSnapshot(
    int NextInstanceId,
    ImmutableArray<QueuedEvent> Inbox,
    ImmutableArray<EventCooldown> Cooldowns,
    ImmutableArray<ScheduledEventEffect> ScheduledEffects,
    ImmutableArray<NewspaperEdition> Newspaper);

internal sealed class CampaignEvents
{
    private readonly ImmutableArray<EventDefinition> definitions;

    public CampaignEvents(EventDefinition[] events)
    {
        definitions = events.OrderBy(item => item.Id).ToImmutableArray();
        if (definitions.Select(item => item.Id).Distinct().Count() != definitions.Length ||
            definitions.Any(item => item.Id <= 0 || !Enum.IsDefined(item.Trigger) || item.EarliestTurn < 1 ||
                item.CooldownMonths < 1 || item.Options.Length < 2 || item.Options.Any(option =>
                    option.Id <= 0 || option.Effects.Any(effect => effect.DelayMonths < 0 || effect.Spending < 0 ||
                        Math.Abs(effect.DemandGrowth) > 0.05 || string.IsNullOrWhiteSpace(effect.Headline))) ||
                item.Options.Select(option => option.Id).Distinct().Count() != item.Options.Length))
            throw new InvalidDataException("The scenario contains invalid event definitions.");
    }

    public EventDefinition Get(int id) => definitions.FirstOrDefault(item => item.Id == id)
        ?? throw new InvalidDataException($"Unknown event definition {id}.");

    public static CampaignEventsSnapshot Open() => new(1, [], [], [], []);

    public void ValidateResponse(CampaignEventsSnapshot? state, EventResponse? response)
    {
        if (response is null)
            return;

        var queued = state?.Inbox.FirstOrDefault(item => item.InstanceId == response.Value.InstanceId);
        if (queued is null || !Get(queued.DefinitionId).Options.Any(option => option.Id == response.Value.OptionId))
            throw new ArgumentException("The selected event choice is no longer available.", nameof(response));
    }

    public EventTurn Begin(CampaignEventsSnapshot state, CalendarSnapshot calendar, EventResponse? response)
    {
        ValidateResponse(state, response);
        var month = calendar.Month;
        var closing = month.AddMonths(calendar.DurationMonths - calendar.MonthsResolved);
        var turn = new EventTurn(state);
        foreach (var scheduled in state.ScheduledEffects)
        {
            if (scheduled.Due > month)
                continue;

            turn.Scheduled.Remove(scheduled);
            var effect = Get(scheduled.DefinitionId).Options.Single(option => option.Id == scheduled.OptionId).Effects[scheduled.EffectIndex];
            turn.Apply(effect);
        }

        if (response is { } selected)
        {
            var queued = turn.Inbox.Single(item => item.InstanceId == selected.InstanceId);
            turn.Inbox.Remove(queued);
            var definition = Get(queued.DefinitionId);
            var option = definition.Options.Single(item => item.Id == selected.OptionId);
            turn.Cooldowns.RemoveAll(cooldown => cooldown.DefinitionId == definition.Id);
            turn.Cooldowns.Add(new EventCooldown(definition.Id, month.AddMonths(definition.CooldownMonths)));
            turn.Entries.Add(new NewspaperEntry(definition.Title, option.Label));
            for (int index = 0; index < option.Effects.Length; index++)
            {
                var effect = option.Effects[index];
                if (effect.DelayMonths == 0)
                    turn.Apply(effect);
                else if (month.AddMonths(effect.DelayMonths) < closing)
                    turn.Scheduled.Add(new ScheduledEventEffect(definition.Id, option.Id, index, month.AddMonths(effect.DelayMonths)));
            }
        }
        return turn;
    }

    public CampaignEventsSnapshot Finish(EventTurn turn, CalendarSnapshot calendar, CountrySystems systems)
    {
        if (calendar.MonthsResolved + 1 < calendar.DurationMonths)
        {
            foreach (var definition in definitions)
            {
                if (calendar.MonthsResolved + 1 < definition.EarliestTurn ||
                    turn.Inbox.Any(item => item.DefinitionId == definition.Id) ||
                    turn.Cooldowns.Any(item => item.DefinitionId == definition.Id && item.AvailableFrom > calendar.Month) ||
                    !Matches(definition, systems))
                    continue;

                turn.Inbox.Add(new QueuedEvent(turn.NextInstanceId++, definition.Id, calendar.Month));
                turn.Entries.Add(new NewspaperEntry(definition.Title, definition.Briefing));
            }
        }

        var editions = turn.Entries.Count == 0 ? turn.Previous.Newspaper :
            turn.Previous.Newspaper.Add(new NewspaperEdition(calendar.Month, turn.Entries.ToImmutableArray()));
        return new CampaignEventsSnapshot(turn.NextInstanceId, turn.Inbox.ToImmutableArray(),
            turn.Cooldowns.ToImmutableArray(), turn.Scheduled.ToImmutableArray(), editions);
    }

    private static bool Matches(EventDefinition definition, CountrySystems systems) => definition.Trigger switch
    {
        EventTrigger.ExportsRecorded => systems.Trade?.Exports > definition.Threshold,
        EventTrigger.DomesticShortage => systems.Trade?.UnmetDomesticDemand > definition.Threshold,
        EventTrigger.CeasefireReached => systems.Conflict is { Phase: ConflictPhase.Settled },
        _ => false,
    };

    public void ValidateState(CampaignEventsSnapshot state, CalendarSnapshot calendar)
    {
        if (state.Inbox.IsDefault || state.Cooldowns.IsDefault || state.ScheduledEffects.IsDefault ||
            state.Newspaper.IsDefault || state.NextInstanceId < 1 ||
            state.Inbox.Any(item => item is null || item.InstanceId <= 0 || item.InstanceId >= state.NextInstanceId ||
                item.RaisedIn >= calendar.Month || !definitions.Any(definition => definition.Id == item.DefinitionId)) ||
            state.Inbox.Select(item => item.InstanceId).Distinct().Count() != state.Inbox.Length ||
            state.Inbox.Select(item => item.DefinitionId).Distinct().Count() != state.Inbox.Length ||
            state.Cooldowns.Any(item => item is null || !definitions.Any(definition => definition.Id == item.DefinitionId)) ||
            state.Cooldowns.Select(item => item.DefinitionId).Distinct().Count() != state.Cooldowns.Length ||
            state.ScheduledEffects.Any(item => item is null || item.Due < calendar.Month || item.EffectIndex < 0 ||
                !Get(item.DefinitionId).Options.Any(option => option.Id == item.OptionId &&
                    item.EffectIndex < option.Effects.Length && option.Effects[item.EffectIndex].DelayMonths > 0)) ||
            state.Newspaper.Any(edition => edition is null || edition.Month >= calendar.Month || edition.Entries.IsDefaultOrEmpty ||
                edition.Entries.Any(entry => entry is null || string.IsNullOrWhiteSpace(entry.Headline))))
            throw new InvalidDataException("The save contains invalid event state.");
    }
}

internal sealed class EventTurn(CampaignEventsSnapshot previous)
{
    public CampaignEventsSnapshot Previous { get; } = previous;
    public int NextInstanceId { get; set; } = previous.NextInstanceId;
    public List<QueuedEvent> Inbox { get; } = previous.Inbox.ToList();
    public List<EventCooldown> Cooldowns { get; } = previous.Cooldowns.ToList();
    public List<ScheduledEventEffect> Scheduled { get; } = previous.ScheduledEffects.ToList();
    public List<NewspaperEntry> Entries { get; } = [];
    public double Spending { get; private set; }
    public double DemandGrowth { get; private set; }

    public void Apply(EventEffect effect)
    {
        Spending += effect.Spending;
        DemandGrowth += effect.DemandGrowth;
        string detail = FormattableString.Invariant(
            $"{effect.Spending:F2} spending · {effect.DemandGrowth * 100:+0.00;-0.00;0.00} pp demand");
        Entries.Add(new NewspaperEntry(effect.Headline, detail));
    }
}

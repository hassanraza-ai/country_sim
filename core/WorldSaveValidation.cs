namespace Sovereign.Core;

internal static class WorldSaveValidation
{
    public static void Validate(WorldSnapshot world, WorldSnapshot opening, AiBalance balance)
    {
        if (world.ScenarioId != opening.ScenarioId || world.Scenario != opening.Scenario ||
            world.PlayerCountryId != opening.PlayerCountryId || world.Countries.IsDefault || world.Provinces.IsDefault ||
            world.Countries.Length != opening.Countries.Length || world.Provinces.Length != opening.Provinces.Length)
            throw new InvalidDataException("The saved world does not match the scenario.");

        for (int index = 0; index < world.Countries.Length; index++)
        {
            var country = world.Countries[index];
            var original = opening.Countries[index];
            if (country is null || (country with { Systems = null, AiEconomy = null }) != (original with { Systems = null, AiEconomy = null }) ||
                (country.Systems is null) != (original.Systems is null) ||
                (country.AiEconomy is null) != (original.AiEconomy is null))
                throw new InvalidDataException("The save contains an invalid country.");

            if (country.AiEconomy is { } ai &&
                (ai.MonthlyOutput <= 0 || ai.PublicDebt < 0 ||
                 ai.MonthlyInflation < balance.MinimumInflation || ai.MonthlyInflation > balance.MaximumInflation ||
                 !Enum.IsDefined(ai.Policy)))
                throw new InvalidDataException("The save contains an invalid AI economy.");
        }

        if (!world.Provinces.SequenceEqual(opening.Provinces))
            throw new InvalidDataException("The save contains an invalid province.");

        var calendar = world.Calendar;
        if (calendar is null || calendar.DurationMonths != opening.Calendar.DurationMonths ||
            calendar.MonthsResolved < 0 || calendar.MonthsResolved > calendar.DurationMonths ||
            calendar.Month != opening.Calendar.Month.AddMonths(calendar.MonthsResolved))
            throw new InvalidDataException("The saved calendar is invalid.");

        ValidateSystems(world, opening);
        ValidateConflict(world, opening);
    }

    private static void ValidateConflict(WorldSnapshot world, WorldSnapshot opening)
    {
        var theater = world.PlayerCountry.Systems!.Conflict;
        var initial = opening.PlayerCountry.Systems!.Conflict;
        if ((theater is null) != (initial is null))
            throw new InvalidDataException("The save has an unexpected conflict theater.");
        if (theater is null || initial is null)
            return;

        if (theater.Name != initial.Name || theater.ProvinceId != initial.ProvinceId || theater.RivalId != initial.RivalId ||
            !Enum.IsDefined(theater.Phase) || theater.DaysElapsed < 0 || theater.SupplyStock < 0 ||
            theater.Morale is < 0 or > 100 || theater.RivalResolve is < 0 or > 100 || theater.Units.IsDefault ||
            theater.Units.Length != initial.Units.Length ||
            theater.Units.Where((unit, index) => unit is null || unit.Id != initial.Units[index].Id ||
                unit.Name != initial.Units[index].Name || unit.Readiness < 0 || unit.Readiness > initial.Units[index].Readiness).Any() ||
            (theater.Phase == ConflictPhase.Pending) != (theater.LastReport is null) ||
            (theater.Phase == ConflictPhase.Settled) != theater.Settlement.HasValue ||
            theater.Settlement is { } terms && !Enum.IsDefined(terms))
            throw new InvalidDataException("The saved conflict state is invalid.");

        if (theater.LastReport is { } report &&
            (report.Month < opening.Calendar.Month || report.Month >= world.Calendar.Month || report.DaysResolved < 0 ||
             report.DaysResolved > theater.DaysElapsed || report.SupplyDelivered < 0 || report.SupplyDelivered > report.SupplyNeeded ||
             report.PressureLoss < 0 || report.ShortageLoss < 0 || report.Cost < 0))
            throw new InvalidDataException("The saved conflict report is invalid.");
    }

    private static void ValidateSystems(WorldSnapshot world, WorldSnapshot opening)
    {
        var systems = world.PlayerCountry.Systems!;
        var initial = opening.PlayerCountry.Systems!;
        var calendar = world.Calendar;
        var economy = systems.Economy;
        var politics = systems.Politics;

        if (economy is null || economy.Sectors.IsDefault ||
            economy.Sectors.Any(sector => sector is null || sector.Demand <= 0 || sector.PriceIndex <= 0 || sector.DomesticPriceIndex <= 0) ||
            !economy.Sectors.Select(sector => sector.Id).SequenceEqual(initial.Economy!.Sectors.Select(sector => sector.Id)) ||
            economy.ConsumerPriceIndex <= 0 || systems.MonthlyOutput != economy.Output)
            throw new InvalidDataException("The saved economy is invalid.");

        if (politics is null || politics.Groups.IsDefault ||
            politics.Groups.Any(group => group is null || group.Approval is < 0 or > 100) ||
            !politics.Groups.Select(group => group.Id).SequenceEqual(initial.Politics!.Groups.Select(group => group.Id)) ||
            (politics.Election is not null) != calendar.IsComplete ||
            politics.Election is { } election && (election.Parties.IsDefaultOrEmpty || election.Parties.Any(party => party is null)))
            throw new InvalidDataException("The saved politics are invalid.");

        if (calendar.MonthsResolved == 0)
        {
            if (systems.LastReport is not null || systems.Trade is not null)
                throw new InvalidDataException("The save contains results before the first month.");
            if (economy.Power is not null || economy.Emissions is not null || economy.Water is not null ||
                economy.Air is not null || economy.Land is not null ||
                economy.Sectors.Any(sector => sector.Reserve is not null || sector.FuelReserved != 0 || sector.Grain is not null))
                throw new InvalidDataException("The save contains settled resources before the first month.");
            return;
        }

        if (systems.LastReport?.Month != calendar.Month.AddMonths(-1))
            throw new InvalidDataException("The saved monthly report is invalid.");

        if (systems.Trade is not { } trade || trade.Flows.IsDefault ||
            trade.Flows.Any(flow => flow is null || flow.PartnerId == world.PlayerCountryId ||
                !world.Countries.Any(country => country.Id == flow.PartnerId && country.Name == flow.Partner) ||
                !economy.Sectors.Any(sector => sector.Id == flow.SectorId)))
            throw new InvalidDataException("The saved trade routes are invalid.");
    }
}

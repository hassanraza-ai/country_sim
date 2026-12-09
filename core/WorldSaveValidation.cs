namespace Sovereign.Core;

internal static class WorldSaveValidation
{
    public static void Validate(WorldSnapshot world, WorldSnapshot opening)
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
                (ai.MonthlyOutput <= 0 || ai.PublicDebt < 0 || ai.MonthlyInflation is < -0.005 or > 0.015 ||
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

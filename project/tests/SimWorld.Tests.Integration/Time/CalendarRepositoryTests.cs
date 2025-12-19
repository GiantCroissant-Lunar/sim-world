using System;
using Plate.TimeDete.Time.Primitives;
using System.Collections.Generic;
using System.Threading.Tasks;
using ArangoDB.Client;
using SimWorld.Time;
using SimWorld.Storage.ArangoDB;
using SimWorld.Storage.ArangoDB.Repositories;
using Xunit;

namespace SimWorld.Tests.Integration.Time;

[Trait("Category", "Integration")]
public sealed class CalendarRepositoryTests
{
    private static bool IntegrationEnabled =>
        string.Equals(
            Environment.GetEnvironmentVariable("SIMWORLD_ENABLE_ARANGO_TESTS"),
            "1",
            StringComparison.OrdinalIgnoreCase);

    private static ArangoDbOptions CreateOptions(string? databaseOverride = null)
    {
        var url = Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_URL") ?? "http://localhost:8529";
        var database = databaseOverride
                       ?? Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_DATABASE")
                       ?? "simworld";
        var username = Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_USERNAME") ?? "root";
        var password = Environment.GetEnvironmentVariable("SIMWORLD_ARANGO_PASSWORD") ?? "simworld_dev";

        return new ArangoDbOptions
        {
            Url = url,
            Database = database,
            Username = username,
            Password = password
        };
    }

    private static void EnsureCalendarsCollection(ArangoDbContext context)
    {
        using var db = context.CreateDatabase();
        try
        {
            db.CreateCollection("calendars");
        }
        catch (ArangoServerException ex)
        {
            // Ignore "already exists" errors; rethrow anything else so tests still fail loudly
            if (!ex.Message.Contains("already exists", StringComparison.OrdinalIgnoreCase))
            {
                throw;
            }
        }
    }

    private static CalendarDefinition CreateSampleDefinition(string id, string? cultureId, long originTick)
    {
        var eras = new List<CalendarEra>
        {
            new("Era", new CanonicalTick(originTick), true)
        };

        return new CalendarDefinition
        {
            Id = id,
            Name = $"Calendar {id}",
            CultureId = cultureId,
            OriginTick = new CanonicalTick(originTick),
            Eras = eras
        };
    }

    [Fact]
    public async Task Create_and_Get_round_trip_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        EnsureCalendarsCollection(context);

        var repository = new ArangoCalendarRepository(context);

        var id = $"calendar_repo_{Guid.NewGuid():N}";
        var definition = CreateSampleDefinition(id, "culture_test", 0);

        await repository.CreateAsync(definition);

        var loaded = await repository.GetAsync(id);

        Assert.NotNull(loaded);
        Assert.Equal(definition.Id, loaded!.Id);
        Assert.Equal(definition.Name, loaded.Name);
        Assert.Equal(definition.CultureId, loaded.CultureId);
        Assert.Equal(definition.OriginTick.Value, loaded.OriginTick.Value);
    }

    [Fact]
    public async Task GetByCultureAsync_returns_only_matching_culture_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        EnsureCalendarsCollection(context);

        var repository = new ArangoCalendarRepository(context);

        var cultureId = "culture_shared";
        var def1 = CreateSampleDefinition($"calendar_culture_{Guid.NewGuid():N}", cultureId, 0);
        var def2 = CreateSampleDefinition($"calendar_culture_{Guid.NewGuid():N}", cultureId, 1_000_000);
        var defOther = CreateSampleDefinition($"calendar_culture_other_{Guid.NewGuid():N}", "culture_other", 0);

        await repository.CreateAsync(def1);
        await repository.CreateAsync(def2);
        await repository.CreateAsync(defOther);

        var results = await repository.GetByCultureAsync(cultureId);

        Assert.NotEmpty(results);
        Assert.All(results, d => Assert.Equal(cultureId, d.CultureId));
    }

    [Fact]
    public async Task GetActiveAtAsync_returns_calendars_with_origin_before_or_equal_tick_when_enabled()
    {
        if (!IntegrationEnabled)
        {
            return;
        }

        var options = CreateOptions();
        using var context = new ArangoDbContext(options);
        EnsureCalendarsCollection(context);

        var repository = new ArangoCalendarRepository(context);

        var early = CreateSampleDefinition($"calendar_active_{Guid.NewGuid():N}", "culture_active", 0);
        var later = CreateSampleDefinition($"calendar_active_{Guid.NewGuid():N}", "culture_active", 1_000_000);

        await repository.CreateAsync(early);
        await repository.CreateAsync(later);

        var atStart = await repository.GetActiveAtAsync(new CanonicalTick(0));
        Assert.Contains(atStart, d => d.Id == early.Id);
        Assert.DoesNotContain(atStart, d => d.Id == later.Id);

        var atLater = await repository.GetActiveAtAsync(new CanonicalTick(1_000_000));
        Assert.Contains(atLater, d => d.Id == early.Id);
        Assert.Contains(atLater, d => d.Id == later.Id);
    }
}

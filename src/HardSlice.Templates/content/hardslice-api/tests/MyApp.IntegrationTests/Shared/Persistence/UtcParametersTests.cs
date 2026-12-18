using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Shared.Persistence;

namespace MyApp.IntegrationTests.Shared.Persistence;

// A client may send a date and time with any offset: the application stores and compares its instant, without an error of Npgsql,
// which writes UTC only.
public sealed class UtcParametersTests(PostgresDatabase database)
{
    private static readonly DateTimeOffset Instant = new(2100, 1, 4, 14, 0, 0, TimeSpan.FromHours(5));

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Stores_an_instant_given_with_another_offset_than_UTC()
    {
        await using var isolated = await database.CreateIsolatedAsync();
        using var app = new AppFactory(isolated);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Add(OutboxMessage.Write("tests.offset", "tests.offset", "{}", Instant));
        await db.SaveChangesAsync(Token);

        var stored = await db.Set<OutboxMessage>().AsNoTracking().SingleAsync(Token);
        stored.WrittenAt.ShouldBe(Instant);
        stored.WrittenAt.Offset.ShouldBe(TimeSpan.Zero);
    }

    [Fact]
    public async Task Filters_a_query_on_an_instant_given_with_another_offset_than_UTC()
    {
        await using var isolated = await database.CreateIsolatedAsync();
        using var app = new AppFactory(isolated);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Add(OutboxMessage.Write("tests.offset", "tests.offset", "{}", Instant.ToUniversalTime()));
        await db.SaveChangesAsync(Token);
        var (from, after) = (Instant, Instant.AddMinutes(1));

        (await db.Set<OutboxMessage>().CountAsync(message => message.WrittenAt >= from, Token)).ShouldBe(1);
        (await db.Set<OutboxMessage>().CountAsync(message => message.WrittenAt >= after, Token)).ShouldBe(0);
    }

    [Fact]
    public async Task Sends_the_parameters_of_raw_SQL_in_UTC()
    {
        using var app = new AppFactory(database);
        await using var scope = app.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var (from, none) = (Instant, (DateTimeOffset?)null);

        var read = await db.Database
            .SqlQuery<DateTimeOffset>($"SELECT COALESCE({none}::timestamptz, {from}::timestamptz) AS \"Value\"")
            .SingleAsync(Token);

        read.ShouldBe(Instant);
    }
}

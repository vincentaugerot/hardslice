using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using MyApp.Shared.Http;
using MyApp.Shared.Persistence;
using Npgsql;

namespace MyApp.IntegrationTests.Shared.Http;

// GET /health/outbox, which a monitor calls to alert on the outbox: it reads every message, so each test takes a database of its own.
public sealed class OutboxHealthCheckTests(PostgresDatabase database)
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Answers_200_without_any_message()
    {
        await using var isolated = await database.CreateIsolatedAsync();
        await using var app = new AppFactory(isolated);

        var (status, body) = await GetAsync(app);

        status.ShouldBe(HttpStatusCode.OK);
        body.ShouldBe("Healthy: 0 messages failed for good, no message pending.");
    }

    // The description counts the messages, and never shows their content.
    [Fact]
    public async Task Answers_503_while_a_message_failed_for_good()
    {
        await using var isolated = await database.CreateIsolatedAsync();
        await using var app = new AppFactory(isolated);
        await InsertAsync(isolated, TestInstants.Start, failed: true);

        var (status, body) = await GetAsync(app);

        status.ShouldBe(HttpStatusCode.ServiceUnavailable);
        body.ShouldBe("Degraded: 1 messages failed for good, no message pending.");
    }

    // On the clock of the application: 15 minutes by default, Outbox:MaxPendingAge.
    [Fact]
    public async Task Answers_503_once_the_oldest_pending_message_is_older_than_the_maximum_age()
    {
        await using var isolated = await database.CreateIsolatedAsync();
        var clock = new FakeTimeProvider(TestInstants.Start);
        await using var factory = new AppFactory(isolated);
        var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services => services.AddSingleton<TimeProvider>(clock)));
        await InsertAsync(isolated, TestInstants.Start, failed: false);

        clock.Advance(TimeSpan.FromMinutes(15));
        (await GetAsync(app)).ShouldBe((HttpStatusCode.OK, "Healthy: 0 messages failed for good, the oldest pending message written 00:15:00 ago."));
        clock.Advance(TimeSpan.FromSeconds(1));
        (await GetAsync(app)).ShouldBe((HttpStatusCode.ServiceUnavailable, "Degraded: 0 messages failed for good, the oldest pending message written 00:15:01 ago."));
    }

    [Fact]
    public async Task Answers_503_without_a_reachable_database_while_GET_health_answers_200()
    {
        await using var app = new AppFactory(database);
        using var withoutDatabase = app.WithWebHostBuilder(builder => builder.UseSetting(
            $"ConnectionStrings:{PersistenceServiceCollectionExtensions.ConnectionStringName}",
            "Host=127.0.0.1;Port=1;Database=none;Username=none;Password=none;Timeout=1"));

        (await GetAsync(withoutDatabase)).ShouldBe((HttpStatusCode.ServiceUnavailable, "Degraded: The outbox cannot be read: the database is out of reach."));
        var health = await withoutDatabase.CreateClient().GetAsync(ApiHealthCheckServiceCollectionExtensions.HealthPath, Token);
        health.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await health.Content.ReadAsStringAsync(Token)).ShouldBe("Healthy");
    }

    private static async Task<(HttpStatusCode Status, string Body)> GetAsync(WebApplicationFactory<Program> app)
    {
        var response = await app.CreateClient().GetAsync(ApiHealthCheckServiceCollectionExtensions.OutboxHealthPath, Token);
        return (response.StatusCode, await response.Content.ReadAsStringAsync(Token));
    }

    private static async Task InsertAsync(IsolatedDatabase isolated, DateTimeOffset writtenAt, bool failed)
    {
        await using var connection = new NpgsqlConnection(isolated.ConnectionString);
        await connection.OpenAsync(Token);
        await using var command = new NpgsqlCommand(
            "INSERT INTO outbox_messages (id, event_name, handler_name, payload, written_at, attempts, next_attempt_at, failed_at) "
            + "VALUES (@id, 'tests.event', 'tests.handler', '{\"Secret\":\"never shown\"}'::jsonb, @written, 0, @written, @failed)",
            connection);
        command.Parameters.AddWithValue("id", Guid.CreateVersion7());
        command.Parameters.AddWithValue("written", writtenAt);
        command.Parameters.AddWithValue("failed", failed ? (object)writtenAt : DBNull.Value);
        await command.ExecuteNonQueryAsync(Token);
    }
}

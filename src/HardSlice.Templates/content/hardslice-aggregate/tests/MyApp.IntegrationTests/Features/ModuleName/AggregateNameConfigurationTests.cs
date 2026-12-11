using Microsoft.EntityFrameworkCore;
using MyApp.Domain.ModuleName;
#if (Singleton)
using MyApp.Shared.Persistence;
using Npgsql;
#endif

namespace MyApp.IntegrationTests.Features.ModuleName;

public sealed class AggregateNameConfigurationTests(PostgresDatabase database)
{
    // The concurrency token of AggregateNameConfiguration, read from the model of AppDbContext. Without it, a command that changes the
    // aggregate AggregateName after another request changed it since it loaded it overwrites that change without error, and a
    // migration that records its removal leaves the other tests green, those of the 409 aside. The test of the 409 comes with the
    // first command that changes the aggregate AggregateName.
    [Fact]
    public async Task Maps_the_Version_of_AggregateName_on_xmin_as_its_concurrency_token()
    {
        await using var db = database.CreateDbContext();

        var version = db.Model.FindEntityType(typeof(AggregateName))?.FindProperty("Version");

        version.ShouldNotBeNull("AggregateNameConfiguration maps no concurrency token: keep builder.Property<uint>(\"Version\").IsRowVersion();.");
        version.IsShadowProperty().ShouldBeTrue();
        version.ClrType.ShouldBe(typeof(uint));
        version.IsConcurrencyToken.ShouldBeTrue();
        version.ValueGenerated.ShouldBe(Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAddOrUpdate);
        version.GetColumnName().ShouldBe("xmin");
    }
#if (Singleton)

    // AggregateName is a singleton: two requests that both find no row create it at the same time, and its primary key stores one
    // row. It refuses the second save, a unique violation that TransactionBehavior answers with 409. The test runs on a database of
    // its own, which holds no AggregateName before. Give Create the state that its factory method takes once it has some.
    [Fact]
    public async Task Stores_one_AggregateName_when_two_first_saves_meet()
    {
        await using var isolated = await database.CreateIsolatedAsync();
        await using var first = isolated.CreateDbContext();
        await using var second = isolated.CreateDbContext();
        first.Set<AggregateName>().Add(AggregateName.Create());
        second.Set<AggregateName>().Add(AggregateName.Create());

        var refused = await Task.WhenAll(IsRefusedAsync(first), IsRefusedAsync(second));

        refused.Count(save => save).ShouldBe(1, "The primary key of AggregateName refuses the second of two first saves.");
        await using var db = isolated.CreateDbContext();
        (await db.Set<AggregateName>().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(1);
    }

    // Saves the context, and tells whether the primary key refused it: the unique violation that TransactionBehavior answers with 409.
    private static async Task<bool> IsRefusedAsync(AppDbContext db)
    {
        try
        {
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
            return false;
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return true;
        }
    }
#endif
}

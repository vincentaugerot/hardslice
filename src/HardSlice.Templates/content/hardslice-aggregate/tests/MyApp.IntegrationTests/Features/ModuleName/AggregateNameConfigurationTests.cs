using System.Reflection;
using Microsoft.EntityFrameworkCore;
using MyApp.Domain.ModuleName;
#if (Singleton)
using MyApp.Shared.Persistence;
using Npgsql;
#endif

namespace MyApp.IntegrationTests.Features.ModuleName;

public sealed class AggregateNameConfigurationTests(PostgresDatabase database)
{
    // The public properties of AggregateName that its table does not store, which AggregateNameConfiguration ignores with builder.Ignore,
    // such as a value computed from the others.
    private static readonly string[] NotStored = [nameof(AggregateName.DomainEvents)];

    // The concurrency token of AggregateNameConfiguration, read from the model of AppDbContext. Without it, a command that changes the
    // aggregate AggregateName after another request changed it since it loaded it overwrites that change without error, and a
    // migration that records its removal leaves the other tests green, those of the 409 aside. The test of the 409 comes with the
    // first command that changes the aggregate AggregateName.
    [Fact]
    public async Task Maps_the_RowVersion_of_AggregateName_on_xmin_as_its_concurrency_token()
    {
        await using var db = database.CreateDbContext();

        var version = db.Model.FindEntityType(typeof(AggregateName))?.FindProperty("RowVersion");

        version.ShouldNotBeNull("AggregateNameConfiguration maps no concurrency token: keep builder.Property<uint>(\"RowVersion\").IsRowVersion();.");
        version.IsShadowProperty().ShouldBeTrue(
            "AggregateName declares a property RowVersion, which takes the place of the concurrency token: rename it after its business meaning, such as Revision.");
        version.ClrType.ShouldBe(typeof(uint));
        version.IsConcurrencyToken.ShouldBeTrue();
        version.ValueGenerated.ShouldBe(Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAddOrUpdate);
        version.GetColumnName().ShouldBe("xmin");
    }

    // Every public property of AggregateName is stored, or listed in NotStored. EF Core maps by itself a property with a setter, even a
    // private one, and a collection of child entities, but a property without setter, as HS007 wants them, only once
    // AggregateNameConfiguration names it: without this test, a migration that leaves out its column passes every other test.
    [Fact]
    public async Task Maps_every_public_property_of_AggregateName()
    {
        await using var db = database.CreateDbContext();
        var entity = db.Model.FindEntityType(typeof(AggregateName)).ShouldNotBeNull();
        var mapped = entity.GetProperties().Select(property => property.Name)
            .Concat(entity.GetComplexProperties().Select(property => property.Name))
            .Concat(entity.GetNavigations().Select(navigation => navigation.Name))
            .Concat(entity.GetSkipNavigations().Select(navigation => navigation.Name))
            .ToHashSet();

        var unmapped = typeof(AggregateName).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name)
            .Where(name => !mapped.Contains(name) && !NotStored.Contains(name));

        unmapped.ShouldBeEmpty(
            "AggregateNameConfiguration maps none of these properties of AggregateName: name each one, such as "
            + "builder.Property(aggregate => aggregate.Name), then add the migration, or list in NotStored one that the table does not store.");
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

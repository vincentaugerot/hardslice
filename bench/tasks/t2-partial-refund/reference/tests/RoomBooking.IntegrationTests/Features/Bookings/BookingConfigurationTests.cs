using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using RoomBooking.Domain.Bookings;
using RoomBooking.Shared.Persistence;
using Npgsql;

namespace RoomBooking.IntegrationTests.Features.Bookings;

public sealed class BookingConfigurationTests(PostgresDatabase database)
{
    private static readonly DateTimeOffset Start = TestInstants.Start;

    // The public properties of Booking that its table does not store, which BookingConfiguration ignores with builder.Ignore.
    private static readonly string[] NotStored = [nameof(Booking.DomainEvents)];

    [Fact]
    public async Task Database_rejects_an_empty_period_even_when_bypassing_the_domain()
    {
        await using var db = database.CreateDbContext();
        var id = Guid.NewGuid();
        var roomId = Guid.NewGuid();
        try
        {
            var exception = await Should.ThrowAsync<PostgresException>(() => db.Database.ExecuteSqlInterpolatedAsync(
                $"""INSERT INTO "Bookings" ("Id", "RoomId", "Start", "End", "Status") VALUES ({id}, {roomId}, {Start}, {Start}, 'Confirmed')""",
                TestContext.Current.CancellationToken));

            exception.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
            exception.ConstraintName.ShouldBe("CK_Bookings_Period_Positive");
        }
        finally
        {
            await db.Database.ExecuteSqlInterpolatedAsync($"""DELETE FROM "Bookings" WHERE "Id" = {id}""", TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task Upgrade_preserves_bookings_and_requires_explicit_repair_of_legacy_empty_periods()
    {
        // A separate database exercises the old schema without changing the other tests' shared database.
        var connection = new NpgsqlConnectionStringBuilder(database.ConnectionString)
        {
            Database = $"period_upgrade_{Guid.NewGuid():N}"
        };
        await using var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection.ConnectionString).Options);
        try
        {
            await db.GetService<IMigrator>().MigrateAsync("20261029160532_AddBookingNoOverlapConstraint", TestContext.Current.CancellationToken);
            var valid = Booking.Confirm(Guid.NewGuid(), new BookingPeriod(Start, Start.AddHours(1)), []);
            // Written in SQL: the model of today has columns that the schema of that migration does not.
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""INSERT INTO "Bookings" ("Id", "RoomId", "Start", "End", "Status") VALUES ({valid.Id.Value}, {valid.RoomId}, {valid.Period.Start}, {valid.Period.End}, 'Confirmed')""",
                TestContext.Current.CancellationToken);
            var invalidId = Guid.NewGuid();
            var roomId = Guid.NewGuid();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""INSERT INTO "Bookings" ("Id", "RoomId", "Start", "End", "Status") VALUES ({invalidId}, {roomId}, {Start}, {Start}, 'Confirmed')""",
                TestContext.Current.CancellationToken);

            var exception = await Should.ThrowAsync<PostgresException>(() => db.Database.MigrateAsync(TestContext.Current.CancellationToken));

            exception.SqlState.ShouldBe(PostgresErrorCodes.CheckViolation);
            exception.ConstraintName.ShouldBe("CK_Bookings_Period_Positive");
            (await db.Set<Booking>().CountAsync(TestContext.Current.CancellationToken)).ShouldBe(2);
            // Simulate an operator restoring the intended bounds before retrying the migration.
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"""UPDATE "Bookings" SET "End" = {Start.AddHours(1)} WHERE "Id" = {invalidId}""", TestContext.Current.CancellationToken);
            await db.Database.MigrateAsync(TestContext.Current.CancellationToken);

            (await db.Database.GetPendingMigrationsAsync(TestContext.Current.CancellationToken)).ShouldBeEmpty();
            var reloaded = await db.Set<Booking>().AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);
            reloaded.Count.ShouldBe(2);
            reloaded.Single(booking => booking.Id == valid.Id).Period.ShouldBe(valid.Period);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync(CancellationToken.None);
        }
    }

    // The concurrency token of BookingConfiguration, read from the model of AppDbContext. Without it, a command that changes a booking
    // that another request changed since it loaded it overwrites that change without error. CancelBookingTests covers the 409 itself.
    [Fact]
    public async Task Maps_the_RowVersion_of_Booking_on_xmin_as_its_concurrency_token()
    {
        await using var db = database.CreateDbContext();

        var version = db.Model.FindEntityType(typeof(Booking))?.FindProperty("RowVersion");

        version.ShouldNotBeNull("BookingConfiguration maps no concurrency token: keep builder.Property<uint>(\"RowVersion\").IsRowVersion();.");
        version.IsShadowProperty().ShouldBeTrue(
            "Booking declares a property RowVersion, which takes the place of the concurrency token: rename it after its business meaning, such as Revision.");
        version.ClrType.ShouldBe(typeof(uint));
        version.IsConcurrencyToken.ShouldBeTrue();
        version.ValueGenerated.ShouldBe(Microsoft.EntityFrameworkCore.Metadata.ValueGenerated.OnAddOrUpdate);
        version.GetColumnName().ShouldBe("xmin");
    }

    // Every public property of Booking is stored, or listed in NotStored. EF Core maps by itself a property with a setter, even a
    // private one, and a collection of child entities, but a property without setter, as HS007 wants them, only once
    // BookingConfiguration names it: without this test, a migration that leaves out its column passes every other test.
    [Fact]
    public async Task Maps_every_public_property_of_Booking()
    {
        await using var db = database.CreateDbContext();
        var entity = db.Model.FindEntityType(typeof(Booking)).ShouldNotBeNull();
        var mapped = entity.GetProperties().Select(property => property.Name)
            .Concat(entity.GetComplexProperties().Select(property => property.Name))
            .Concat(entity.GetNavigations().Select(navigation => navigation.Name))
            .Concat(entity.GetSkipNavigations().Select(navigation => navigation.Name))
            .ToHashSet();

        var unmapped = typeof(Booking).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(property => property.Name)
            .Where(name => !mapped.Contains(name) && !NotStored.Contains(name));

        unmapped.ShouldBeEmpty(
            "BookingConfiguration maps none of these properties of Booking: name each one, such as "
            + "builder.Property(booking => booking.Status), then add the migration, or list in NotStored one that the table does not store.");
    }

    // Domain events describe what happened during one use case: they are not stored with the booking.
    [Fact]
    public async Task Reloads_a_booking_without_its_domain_events()
    {
        var booking = Booking.Confirm(Guid.NewGuid(), new BookingPeriod(Start, Start.AddHours(1)), []);
        await using (var db = database.CreateDbContext())
        {
            db.Set<Booking>().Add(booking);
            await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        await using var freshDb = database.CreateDbContext();
        var reloaded = await freshDb.Set<Booking>().SingleAsync(stored => stored.Id == booking.Id, TestContext.Current.CancellationToken);

        reloaded.DomainEvents.ShouldBeEmpty();
    }
}

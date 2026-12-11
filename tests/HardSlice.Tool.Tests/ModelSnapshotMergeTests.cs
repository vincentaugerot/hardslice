using static HardSlice.Tool.Tests.SnapshotTexts;

namespace HardSlice.Tool.Tests;

// PB-160: the model snapshot of EF Core merged entity by entity. Brenier 21: the upgrade to 0.3.0-preview.5 brought the migration
// AddOutbox, and left the snapshot of the application as is with a diff that removed every table of the application, the block of
// OutboxMessage to copy by hand.
public sealed class ModelSnapshotMergeTests
{
    private static ModelSnapshotMerge.Snapshot Parsed(string text) => ModelSnapshotMerge.Parse(text).ShouldNotBeNull();

    private static readonly ModelSnapshotMerge.Snapshot EmptyModel = new(null, [], null);

    [Fact]
    public void A_snapshot_written_back_from_its_blocks_is_the_same_text()
    {
        var text = Snapshot(Booking, Trip, Vehicle, TripOfVehicle);

        var snapshot = Parsed(text);

        snapshot.Blocks.Select(block => block.Key).ShouldBe([
            "Demo.Domain.Bookings.Booking#Definition", "Demo.Domain.Fleet.Trip#Definition", "Demo.Domain.Fleet.Vehicle#Definition", "Demo.Domain.Fleet.Trip#Relationships"]);
        ModelSnapshotMerge.Merge(text, snapshot, text).Text.ShouldBe(text);
    }

    // Brenier 21: the generation of 0.3.0-preview.4 without the sample held no snapshot, the template no entity. The entity of the
    // template joins those of the application, where dotnet ef would write it.
    [Fact]
    public void The_entity_that_the_template_adds_joins_those_of_the_application_in_the_order_of_dotnet_ef()
    {
        var result = ModelSnapshotMerge.Merge(Snapshot(Trip, Vehicle, TripOfVehicle), EmptyModel, Snapshot(Outbox));

        result.Failure.ShouldBeNull();
        result.Added.ShouldBe(["Demo.Shared.Persistence.OutboxMessage"]);
        result.Text.ShouldBe(Snapshot(Trip, Vehicle, Outbox, TripOfVehicle));
    }

    [Fact]
    public void A_solution_without_entities_gains_those_of_the_template()
    {
        var empty = Snapshot().Replace("UseIdentityByDefaultColumns(modelBuilder);\n", "UseIdentityByDefaultColumns(modelBuilder);\n\n", StringComparison.Ordinal);

        ModelSnapshotMerge.Merge(empty, EmptyModel, Snapshot(Outbox)).Text.ShouldBe(Snapshot(Outbox));
    }

    // With the sample, the generation holds a snapshot: git merge-file wrote the outbox and the entity of the application as a
    // conflict, both added after Booking.
    [Fact]
    public void The_entities_that_the_application_and_the_template_add_at_the_same_place_merge_without_conflict()
    {
        var result = ModelSnapshotMerge.Merge(Snapshot(Booking, Vehicle), Parsed(Snapshot(Booking)), Snapshot(Booking, Outbox));

        result.Failure.ShouldBeNull();
        result.Text.ShouldBe(Snapshot(Booking, Vehicle, Outbox));
    }

    [Fact]
    public void An_entity_that_only_the_template_changed_or_removed_is_changed_or_removed()
    {
        var outbox = Entity("Demo.Shared.Persistence.OutboxMessage", "outbox_messages", "Id", "LeaseId", "TraceId");

        var result = ModelSnapshotMerge.Merge(Snapshot(Booking, Vehicle, Outbox), Parsed(Snapshot(Booking, Outbox)), Snapshot(outbox));

        result.Failure.ShouldBeNull();
        result.Updated.ShouldBe(["Demo.Shared.Persistence.OutboxMessage"]);
        result.Removed.ShouldBe(["Demo.Domain.Bookings.Booking"]);
        result.Text.ShouldBe(Snapshot(Vehicle, outbox));
    }

    // An entity that the application changed, such as Booking given a column, is left to it when the template did not change it.
    [Fact]
    public void An_entity_that_only_the_application_changed_keeps_its_change()
    {
        var booking = Entity("Demo.Domain.Bookings.Booking", "Bookings", "Id", "RoomId", "GuestId");

        ModelSnapshotMerge.Merge(Snapshot(booking), Parsed(Snapshot(Booking)), Snapshot(Booking, Outbox)).Text.ShouldBe(Snapshot(booking, Outbox));
    }

    [Fact]
    public void An_entity_that_both_changed_is_not_merged_and_names_what_the_template_changed()
    {
        var solution = Entity("Demo.Shared.Persistence.OutboxMessage", "outbox_messages", "Id");
        var template = Entity("Demo.Shared.Persistence.OutboxMessage", "outbox_messages", "Id", "LeaseId", "TraceId");

        var result = ModelSnapshotMerge.Merge(Snapshot(Booking, solution), Parsed(Snapshot(Outbox)), Snapshot(Vehicle, template));

        result.Text.ShouldBeNull();
        result.Failure.ShouldBe("the solution and the template both changed the entity Demo.Shared.Persistence.OutboxMessage");
        result.ToBring.ShouldBe(["Demo.Domain.Fleet.Vehicle", "Demo.Shared.Persistence.OutboxMessage"]);
    }

    // A snapshot left with the markers of a conflict, or changed by hand out of the layout of dotnet ef, is never merged.
    [Theory]
    [InlineData("            modelBuilder.Entity(\"Demo.Domain.Fleet.Vehicle\"", "<<<<<<< solution\n            modelBuilder.Entity(\"Demo.Domain.Fleet.Vehicle\"")]
    [InlineData("\n            modelBuilder.Entity(\"Demo.Domain.Fleet.Vehicle\"", "            modelBuilder.Entity(\"Demo.Domain.Fleet.Vehicle\"")]
    [InlineData("                });\n#pragma", "                });\n            // the end of the model\n#pragma")]
    public void A_snapshot_out_of_the_layout_of_dotnet_ef_is_not_merged(string from, string to)
    {
        var solution = Snapshot(Booking, Vehicle).Replace(from, to, StringComparison.Ordinal);

        var result = ModelSnapshotMerge.Merge(solution, Parsed(Snapshot(Booking)), Snapshot(Booking, Outbox));

        result.Text.ShouldBeNull();
        result.Failure.ShouldBe("it is not in the layout that dotnet ef writes, a blank line before each block 'modelBuilder.Entity' and no other line between them");
        result.ToBring.ShouldBe(["Demo.Domain.Bookings.Booking", "Demo.Shared.Persistence.OutboxMessage"]);
    }

    [Fact]
    public void An_unknown_base_merges_nothing_and_names_the_entities_of_the_template_that_the_solution_lacks()
    {
        var result = ModelSnapshotMerge.Merge(Snapshot(Booking, Vehicle), null, Snapshot(Booking, Outbox));

        result.Text.ShouldBeNull();
        result.Failure.ShouldBe("the model that the template generated before, the base of the merge, cannot be read");
        result.ToBring.ShouldBe(["Demo.Shared.Persistence.OutboxMessage"]);
    }

    // The version of EF Core that wrote the snapshot changes with each migration of the application or of the template: it never
    // makes a conflict. The using directives that the template adds join those of the solution.
    [Fact]
    public void The_version_of_EF_Core_never_conflicts_and_the_using_directives_of_the_template_join_those_of_the_solution()
    {
        var solution = Snapshot("10.0.15", ["System.Text.Json"], Booking, Vehicle);

        var result = ModelSnapshotMerge.Merge(solution, Parsed(Snapshot("10.0.12", [], Booking)), Snapshot("10.0.14", ["System.Collections.Generic"], Booking, Outbox));

        result.Text.ShouldBe(Snapshot("10.0.15", ["System.Collections.Generic", "System.Text.Json"], Booking, Vehicle, Outbox));
    }

    [Fact]
    public void Lines_around_the_entities_that_only_the_template_changed_are_those_of_the_template()
    {
        var template = Snapshot(Booking, Outbox).Replace(".HasAnnotation(\"Relational:MaxIdentifierLength\", 63)", ".HasAnnotation(\"Relational:MaxIdentifierLength\", 64)", StringComparison.Ordinal);

        ModelSnapshotMerge.Merge(Snapshot(Booking, Vehicle), Parsed(Snapshot(Booking)), template).Text
            .ShouldBe(Snapshot(Booking, Vehicle, Outbox).Replace("MaxIdentifierLength\", 63)", "MaxIdentifierLength\", 64)", StringComparison.Ordinal));
    }

    [Fact]
    public void Lines_around_the_entities_that_both_changed_are_not_merged()
    {
        var solution = Snapshot(Booking, Vehicle).Replace("#nullable disable\n", "#nullable disable\n// the application\n", StringComparison.Ordinal);
        var template = Snapshot(Booking, Outbox).Replace("#nullable disable\n", "#nullable disable\n// the template\n", StringComparison.Ordinal);

        var result = ModelSnapshotMerge.Merge(solution, Parsed(Snapshot(Booking)), template);

        result.Failure.ShouldBe("the solution and the template both changed its lines around the entities");
        result.ToBring.ShouldBe(["Demo.Shared.Persistence.OutboxMessage"]);
    }

    // Without a snapshot recorded, the base is the target model of the last migration of the template that the solution holds.
    [Theory]
    [InlineData("20261103115729_AddBookingConcurrencyToken.Designer.cs", "Demo.Domain.Bookings.Booking")]
    [InlineData("", "")]
    public void The_base_without_a_recorded_snapshot_is_the_model_of_the_last_migration_of_the_template_that_the_solution_holds(string held, string entities)
    {
        Dictionary<string, string> designers = new()
        {
            ["20261208161054_AddOutbox.Designer.cs"] = Designer("20261208161054_AddOutbox", Booking, Outbox),
            ["20261103115729_AddBookingConcurrencyToken.Designer.cs"] = Designer("20261103115729_AddBookingConcurrencyToken", Booking),
        };

        var model = ModelSnapshotMerge.BaseFromMigrations([.. designers.Keys], name => name == held, name => designers[name]).ShouldNotBeNull();

        string.Join(',', model.Blocks.Select(block => block.Name)).ShouldBe(entities);
        model.Head.ShouldBeNull();
        model.Tail.ShouldBeNull();
    }

    [Fact]
    public void The_base_of_a_solution_that_holds_every_migration_of_the_template_is_the_model_of_the_last_one()
    {
        var designer = Designer("20261208161054_AddOutbox", Outbox);

        var model = ModelSnapshotMerge.BaseFromMigrations(["20261208161054_AddOutbox.Designer.cs"], _ => true, _ => designer).ShouldNotBeNull();

        model.Blocks.Select(block => block.Name).ShouldBe(["Demo.Shared.Persistence.OutboxMessage"]);
    }

    // The base drawn from the migrations holds the blocks of the snapshot of the template: the target model of its last migration
    // is written as its snapshot, with the sample and without it.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_snapshot_of_the_template_holds_the_blocks_of_its_last_migration(bool sample)
    {
        var folder = Path.Combine(Repository.Template, "src", "MyApp", "Shared", "Persistence", "Migrations");
        var designers = Directory.GetFiles(folder, "*.Designer.cs").Select(Path.GetFileName).Order(StringComparer.Ordinal).ToArray();

        var snapshot = Parsed(Generated(File.ReadAllText(Path.Combine(folder, "AppDbContextModelSnapshot.cs")), sample));
        var last = Parsed(Generated(File.ReadAllText(Path.Combine(folder, designers[^1]!)), sample));

        snapshot.Blocks.Select(block => block.Text).ShouldBe(last.Blocks.Select(block => block.Text));
        snapshot.Blocks.Select(block => block.Name).ShouldContain("MyApp.Shared.Persistence.OutboxMessage");
        snapshot.Blocks.Any(block => block.Name == "MyApp.Domain.Bookings.Booking").ShouldBe(sample);
    }

    // The text that dotnet new generates from a file of the template, with the sample or without it.
    private static string Generated(string text, bool sample)
    {
        var lines = new List<string>();
        var kept = true;
        foreach (var line in text.TrimStart('﻿').Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            if (line == "#if (!NoSample)")
                kept = sample;
            else if (line == "#endif")
                kept = true;
            else if (kept)
                lines.Add(line);
        }

        return string.Join('\n', lines);
    }
}

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using static HardSlice.Analyzers.Tests.AnalyzerHarness;

namespace HardSlice.Analyzers.Tests;

// HS900 to HS902 on an application and its Domain compiled as two assemblies, as in a generated solution.
public sealed class ClassificationAnalyzerTests
{
    private const string Configuration =
        """
        {
          "version": 1,
          "style": "slices",
          "contracts": {
            "entity": "MyApp.Domain.IEntity, MyApp.Domain",
            "aggregateRoot": "MyApp.Domain.IAggregateRoot, MyApp.Domain",
            "domainEvent": "MyApp.Domain.IDomainEvent, MyApp.Domain",
            "command": "MyApp.Shared.Messaging.ICommand`1, MyApp",
            "query": "MyApp.Shared.Messaging.IQuery`1, MyApp",
            "requestHandler": "MyApp.Shared.Messaging.IRequestHandler`2, MyApp",
            "domainEventHandler": "MyApp.Shared.Messaging.IDomainEventHandler`1, MyApp"
          },
          "shared": {
            "allowedFolders": ["Messaging", "Persistence", "Behaviors"]
          }
        }
        """;

    private const string DomainContracts =
        """
        namespace MyApp.Domain;

        public interface IEntity;

        public interface IAggregateRoot : IEntity;

        public interface IDomainEvent;
        """;

    private const string Messaging =
        """
        namespace MyApp.Shared.Messaging;

        public interface IRequest<TResponse>;

        public interface ICommand<TResponse> : IRequest<TResponse>;

        public interface IQuery<TResponse> : IRequest<TResponse>;

        public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse>
        {
            Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
        }

        public interface IDomainEventHandler<in TEvent>
        {
            Task Handle(TEvent domainEvent, CancellationToken cancellationToken);
        }
        """;

    private const string EntityFrameworkUsings =
        """
        global using Microsoft.EntityFrameworkCore;
        global using Microsoft.EntityFrameworkCore.Metadata.Builders;
        global using MyApp.Domain;
        global using MyApp.Shared.Messaging;
        """;

    private const string Room =
        """
        namespace MyApp.Domain.Rooms;

        public sealed class Room
        {
            public Guid Id { get; private set; }
        }
        """;

    private const string RoomMappings =
        """
        using MyApp.Domain.Rooms;

        namespace MyApp.Features.Rooms;

        internal sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
        {
            public void Configure(EntityTypeBuilder<Room> builder) => builder.HasKey(room => room.Id);
        }

        internal sealed class RoomsContext(DbContextOptions<RoomsContext> options) : DbContext(options)
        {
            public DbSet<Room> Rooms => Set<Room>();

            protected override void OnModelCreating(ModelBuilder modelBuilder)
            {
                modelBuilder.Entity<Room>();
                modelBuilder.Entity<Room>(room => room.HasKey(r => r.Id));
            }
        }
        """;

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Reports_nothing_on_contracted_aggregates_owned_entities_complex_types_and_requests(bool domainAsMetadata)
    {
        var domain = CompileDomain(
            """
            namespace MyApp.Domain.Bookings;

            public sealed class Booking : IAggregateRoot
            {
                private readonly List<BookingLine> _lines = [];

                public Guid Id { get; private set; }

                public BookingPeriod Period { get; private set; } = null!;

                public IReadOnlyList<BookingLine> Lines => _lines;
            }

            public sealed record BookingPeriod(DateTimeOffset Start, DateTimeOffset End);

            public sealed class BookingLine : IEntity
            {
                public Guid Id { get; private set; }
            }

            public sealed record BookingConfirmed(Guid BookingId) : IDomainEvent;
            """);
        var application = CompileApplication(
            Reference(domain, domainAsMetadata),
            """
            using MyApp.Domain.Bookings;

            namespace MyApp.Features.Bookings;

            internal sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
            {
                public void Configure(EntityTypeBuilder<Booking> builder)
                {
                    builder.HasKey(booking => booking.Id);
                    builder.ComplexProperty(booking => booking.Period);
                    builder.OwnsMany(booking => booking.Lines);
                }
            }

            internal sealed class BookingsContext(DbContextOptions<BookingsContext> options) : DbContext(options)
            {
                public DbSet<Booking> Bookings => Set<Booking>();

                protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<Booking>();
            }

            public sealed record ConfirmBookingCommand(Guid RoomId) : ICommand<Guid>;

            public sealed record BookingDto(Guid Id);

            public sealed record GetBookingQuery(Guid Id) : IQuery<BookingDto?>;

            internal sealed class GetBookingHandler : IRequestHandler<GetBookingQuery, BookingDto?>
            {
                public Task<BookingDto?> Handle(GetBookingQuery query, CancellationToken cancellationToken) => Task.FromResult<BookingDto?>(null);
            }
            """);

        (await AnalyzeAllAsync(domain, Configuration)).ShouldBeEmpty();
        // The requests stay in their module here: HS004, which checks the shape of a slice, would report them.
        (await AnalyzeAllAsync(WithSeverities(application, ("HS004", ReportDiagnostic.Suppress)), Configuration)).ShouldBeEmpty();
    }

    // MyApp.Domain does not reference MyApp: ICommand<T>, IQuery<T> and IRequestHandler<,> are invisible, not missing.
    [Fact]
    public async Task Does_not_require_the_messaging_contracts_in_the_domain_compiled_alone()
    {
        var domain = CompileDomain("namespace MyApp.Domain.Rooms; public sealed class Room : IAggregateRoot;");

        (await AnalyzeAllAsync(domain, Configuration)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Reports_HS900_in_the_domain_and_the_application_when_IEntity_is_removed()
    {
        var domain = Compile(
            "MyApp.Domain",
            [("Contracts.cs", "namespace MyApp.Domain; public interface IAggregateRoot; public interface IDomainEvent;"), ("Usings.cs", ImplicitUsings)]);
        var application = CompileApplication(domain.ToMetadataReference(), "namespace MyApp.Features;");

        foreach (var compilation in new Compilation[] { domain, application })
        {
            var diagnostic = (await AnalyzeAllAsync(compilation, Configuration)).ShouldHaveSingleItem();

            diagnostic.Id.ShouldBe(ClassificationAnalyzer.ConfigurationId);
            diagnostic.GetMessage().ShouldBe(
                "contract 'contracts.entity' of hardslice.json, 'MyApp.Domain.IEntity', is not declared by assembly 'MyApp.Domain'. "
                + "The contracts of hardslice.json classify the types checked by HS005, HS006, HS007, HS008, HS010, HS901 and HS902. "
                + "Fix: restore the contract type 'MyApp.Domain.IEntity' in project 'MyApp.Domain', or hardslice.json, from version control. "
                + "Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.");
            var position = diagnostic.Location.GetLineSpan();
            position.Path.ShouldBe(ConfigurationPath);
            position.StartLinePosition.Line.ShouldBe(4);
        }
    }

    [Fact]
    public async Task Reports_HS900_only_in_the_application_when_the_command_contract_is_renamed()
    {
        var configuration = Configuration.Replace("ICommand`1, MyApp", "ICommandX`1, MyApp");
        var domain = CompileDomain();
        var application = CompileApplication(domain.ToMetadataReference());

        (await AnalyzeAllAsync(domain, configuration)).ShouldBeEmpty();
        var diagnostic = (await AnalyzeAllAsync(application, configuration)).ShouldHaveSingleItem();
        diagnostic.Id.ShouldBe(ClassificationAnalyzer.ConfigurationId);
        diagnostic.GetMessage().ShouldStartWith(
            "contract 'contracts.command' of hardslice.json, 'MyApp.Shared.Messaging.ICommandX`1', is not declared by assembly 'MyApp'. "
            + "The contracts of hardslice.json classify the types checked by HS004, HS005 and HS901.");
    }

    // PB-075: the fix also covers a type that became a value object while still mapped, and names the mapping to remove: the
    // configuration, the DbSet, or the call to Entity<T>, never the whole OnModelCreating.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Reports_HS902_on_each_mapping_form_of_a_domain_type_without_contract(bool domainAsMetadata)
    {
        var domain = CompileDomain(Room);
        var application = CompileApplication(Reference(domain, domainAsMetadata), RoomMappings);

        (await AnalyzeAllAsync(domain, Configuration)).ShouldBeEmpty();
        var diagnostics = await AnalyzeAllAsync(application, Configuration);

        Located(diagnostics).ShouldBe(
            ["HS902 Entity<Room>", "HS902 Entity<Room>", "HS902 RoomConfiguration", "HS902 Rooms"],
            ignoreOrder: true);
        diagnostics.Select(diagnostic => diagnostic.GetMessage()).Distinct().ShouldBe(
            [
                "'Room' is mapped as an EF Core entity by 'RoomConfiguration' but implements neither 'IEntity' nor 'IAggregateRoot'. "
                + "HardSlice classifies domain types only through these contracts. "
                + "Fix: implement IAggregateRoot if 'Room' is the root of its aggregate, IEntity otherwise, "
                + "or, if 'Room' is a value object, remove 'RoomConfiguration' or map it with ComplexProperty in its entity. "
                + "Skill: add-aggregate. Doc: 'docs/rules/HS902.md'.",
                "'Room' is mapped as an EF Core entity by 'RoomsContext.Rooms' but implements neither 'IEntity' nor 'IAggregateRoot'. "
                + "HardSlice classifies domain types only through these contracts. "
                + "Fix: implement IAggregateRoot if 'Room' is the root of its aggregate, IEntity otherwise, "
                + "or, if 'Room' is a value object, remove 'RoomsContext.Rooms' or map it with ComplexProperty in its entity. "
                + "Skill: add-aggregate. Doc: 'docs/rules/HS902.md'.",
                "'Room' is mapped as an EF Core entity by 'RoomsContext.OnModelCreating' but implements neither 'IEntity' nor 'IAggregateRoot'. "
                + "HardSlice classifies domain types only through these contracts. "
                + "Fix: implement IAggregateRoot if 'Room' is the root of its aggregate, IEntity otherwise, "
                + "or, if 'Room' is a value object, remove 'Entity<Room>' or map it with ComplexProperty in its entity. "
                + "Skill: add-aggregate. Doc: 'docs/rules/HS902.md'."
            ],
            ignoreOrder: true);
    }

    [Fact]
    public async Task Does_not_submit_owned_or_complex_types_nor_types_outside_the_domain_assembly()
    {
        var domain = CompileDomain(
            """
            namespace MyApp.Domain.Rooms;

            public sealed class Room : IAggregateRoot
            {
                public Guid Id { get; private set; }

                public Address Address { get; private set; } = null!;

                public Capacity Capacity { get; private set; } = null!;

                public IReadOnlyList<Equipment> Equipment { get; } = [];
            }

            public sealed class Address
            {
                public string Street { get; private set; } = "";
            }

            public sealed record Capacity(int Seats);

            public sealed class Equipment
            {
                public string Name { get; private set; } = "";
            }
            """);
        var application = CompileApplication(
            domain.ToMetadataReference(),
            """
            using MyApp.Domain.Rooms;

            namespace MyApp.Features.Rooms;

            internal sealed class AuditEntry
            {
                public Guid Id { get; private set; }
            }

            internal sealed class RoomsContext(DbContextOptions<RoomsContext> options) : DbContext(options)
            {
                public DbSet<AuditEntry> AuditEntries => Set<AuditEntry>();

                protected override void OnModelCreating(ModelBuilder modelBuilder) =>
                    modelBuilder.Entity<Room>(room =>
                    {
                        room.OwnsOne(r => r.Address);
                        room.ComplexProperty(r => r.Capacity);
                        room.OwnsMany(r => r.Equipment);
                    });
            }
            """);

        (await AnalyzeAllAsync(application, Configuration)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Classifies_through_a_generic_base_class_a_derived_interface_and_generic_definitions(bool domainAsMetadata)
    {
        var domain = CompileDomain(
            """
            namespace MyApp.Domain.Billing;

            public abstract class Entity<TId> : IEntity
            {
                public TId Id { get; protected set; } = default!;
            }

            public interface IAuditedEntity : IEntity;

            public sealed class Customer : Entity<Guid>, IAggregateRoot;

            public sealed class Invoice : IAuditedEntity
            {
                public Guid Id { get; private set; }
            }

            public sealed class Tagged<T> : IEntity
            {
                public Guid Id { get; private set; }
            }

            public sealed class Untagged<T>
            {
                public Guid Id { get; private set; }
            }
            """);
        var application = CompileApplication(
            Reference(domain, domainAsMetadata),
            """
            using MyApp.Domain.Billing;

            namespace MyApp.Features.Billing;

            internal abstract class ConfigurationBase<T> : IEntityTypeConfiguration<T> where T : class
            {
                public void Configure(EntityTypeBuilder<T> builder) { }
            }

            internal sealed class InvoiceConfiguration : ConfigurationBase<Invoice>;

            internal sealed class UntaggedConfiguration : ConfigurationBase<Untagged<long>>;

            internal sealed class BillingContext(DbContextOptions<BillingContext> options) : DbContext(options)
            {
                public DbSet<Customer> Customers => Set<Customer>();

                public DbSet<Tagged<int>> Tagged => Set<Tagged<int>>();

                protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.Entity<Untagged<int>>();
            }
            """);

        var diagnostics = await AnalyzeAllAsync(application, Configuration);

        Located(diagnostics).ShouldBe(["HS902 Entity<Untagged<int>>", "HS902 UntaggedConfiguration"], ignoreOrder: true);
        diagnostics.ShouldAllBe(diagnostic => diagnostic.GetMessage().StartsWith("'Untagged<T>' is mapped as an EF Core entity by '"));
        diagnostics.Select(diagnostic => diagnostic.GetMessage()).ShouldContain(message => message.Contains(
            "or, if 'Untagged<T>' is a value object, remove 'Entity<Untagged<int>>' or map it with ComplexProperty in its entity."));
    }

    // Only the contract hardslice.json names, in its declaring assembly, classifies: a lookalike never does.
    [Fact]
    public async Task Ignores_homonymous_contracts_of_another_namespace_or_assembly()
    {
        var lookalike = Compile("Lookalike", [("IEntity.cs", "namespace MyApp.Domain; public interface IEntity;")]);
        var lookalikeReference = lookalike.ToMetadataReference(aliases: ["lookalike"]);
        var domain = Compile(
            "MyApp.Domain",
            [
                ("Contracts.cs", DomainContracts),
                ("Usings.cs", ImplicitUsings),
                ("Rooms.cs",
                    """
                    extern alias lookalike;

                    namespace MyApp.Domain.Other
                    {
                        public interface IEntity;
                    }

                    namespace MyApp.Domain.Rooms
                    {
                        public sealed class Room : MyApp.Domain.Other.IEntity
                        {
                            public Guid Id { get; private set; }
                        }

                        public sealed class Hall : lookalike::MyApp.Domain.IEntity
                        {
                            public Guid Id { get; private set; }
                        }
                    }
                    """)
            ],
            [lookalikeReference]);
        var application = CompileApplication(
            [domain.ToMetadataReference(), lookalikeReference],
            """
            using MyApp.Domain.Rooms;

            namespace MyApp.Features.Rooms;

            internal sealed class RoomsContext(DbContextOptions<RoomsContext> options) : DbContext(options)
            {
                public DbSet<Room> Rooms => Set<Room>();

                public DbSet<Hall> Halls => Set<Hall>();
            }
            """);

        Located(await AnalyzeAllAsync(application, Configuration)).ShouldBe(["HS902 Halls", "HS902 Rooms"], ignoreOrder: true);
    }

    [Fact]
    public async Task Reports_HS901_on_a_domain_type_that_is_both_an_entity_and_a_domain_event()
    {
        var domain = CompileDomain(
            """
            namespace MyApp.Domain.Bookings;

            public sealed class BookingSnapshot : IAggregateRoot, IDomainEvent;
            """);

        var diagnostic = (await AnalyzeAllAsync(domain, Configuration)).ShouldHaveSingleItem();

        Located([diagnostic]).ShouldBe(["HS901 BookingSnapshot"]);
        diagnostic.GetMessage().ShouldBe(
            "'BookingSnapshot' is both an entity and a domain event: it implements 'IAggregateRoot' and 'IDomainEvent'. "
            + "A type is either an entity, which has an identity and changes through its methods, or a domain event, an immutable fact an entity records. "
            + "Fix: keep 'BookingSnapshot' as the entity and declare the event as a separate record that it records. Skill: fix-architecture-violation. Doc: 'docs/rules/HS901.md'.");
    }

    [Fact]
    public async Task Reports_HS901_on_a_request_that_is_both_a_command_and_a_query_or_an_entity()
    {
        var domain = CompileDomain();
        var application = CompileApplication(
            domain.ToMetadataReference(),
            """
            namespace MyApp.Features.Rooms.BookRoom;

            public sealed record BookOrRead(Guid RoomId) : ICommand<bool>, IQuery<bool>;

            public sealed record BookOrReadAny<T>(T Value) : ICommand<T>, IQuery<T>;

            public sealed class RoomRequest : IEntity, IQuery<bool>;

            public abstract record CommandBase<T> : ICommand<T>;

            public sealed record InheritedBoth(Guid RoomId) : CommandBase<bool>, IQuery<bool>;
            """);

        // HS004 would report the shape of the slice BookRoom, which holds these requests only.
        var diagnostics = await AnalyzeAllAsync(WithSeverities(application, ("HS004", ReportDiagnostic.Suppress)), Configuration);

        Located(diagnostics).ShouldBe(
            ["HS901 BookOrRead", "HS901 BookOrReadAny", "HS901 InheritedBoth", "HS901 RoomRequest"],
            ignoreOrder: true);
        diagnostics.Single(diagnostic => diagnostic.GetMessage().StartsWith("'BookOrRead' ")).GetMessage().ShouldBe(
            "'BookOrRead' is both a command and a query: it implements 'ICommand<TResponse>' and 'IQuery<TResponse>'. "
            + "A request either changes state, as a command, or only reads, as a query. "
            + "Fix: split it into a command that changes state and a query that reads. Skill: fix-architecture-violation. Doc: 'docs/rules/HS901.md'.");
        diagnostics.Single(diagnostic => diagnostic.GetMessage().StartsWith("'RoomRequest' ")).GetMessage().ShouldBe(
            "'RoomRequest' is both an entity and a query: it implements 'IEntity' and 'IQuery<TResponse>'. "
            + "A request is a message sent through the mediator, never a domain entity. "
            + "Fix: declare the request as its own record in its slice, carrying the values 'RoomRequest' needs. Skill: fix-architecture-violation. Doc: 'docs/rules/HS901.md'.");
    }

    [Fact]
    public async Task Reports_HS900_when_hardslice_json_is_missing()
    {
        var diagnostic = (await AnalyzeAllAsync(CompileDomain(), configuration: null)).ShouldHaveSingleItem();

        diagnostic.Id.ShouldBe(ClassificationAnalyzer.ConfigurationId);
        diagnostic.Location.ShouldBe(Location.None);
        diagnostic.GetMessage().ShouldBe(
            "hardslice.json was not found in '/solution/src/MyApp' or above it. "
            + "The contracts of hardslice.json classify the types checked by HS004, HS005, HS006, HS007, HS008, HS009, HS010, HS020, HS901 and HS902. "
            + "Fix: restore hardslice.json at the solution root from version control. Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.");
    }

    [Theory]
    [InlineData("{ \"style\": \"slices\", ", "hardslice.json is not valid JSON at line 1, column 22: expected a property name in double quotes")]
    [InlineData("{ \"style\": \"slices\" } }", "hardslice.json is not valid JSON at line 1, column 23: unexpected '}' after the root value")]
    [InlineData("{ 'style': 'slices' }", "hardslice.json is not valid JSON at line 1, column 3: expected a property name in double quotes")]
    [InlineData("[]", "the root of hardslice.json must be a JSON object")]
    [InlineData("{ \"version\": 1, \"styles\": \"slices\" }", "hardslice.json has an unknown key 'styles'")]
    [InlineData("{ \"version\": 1, \"route\": { \"prefix\": \"/api\" } }", "hardslice.json has an unknown key 'route'")]
    [InlineData("{ \"version\": 1, \"cis\": { \"pathsIgnore\": [] } }", "hardslice.json has an unknown key 'cis'")]
    [InlineData("{ \"version\": 1, \"endOfTurns\": { \"maxSeconds\": 60 } }", "hardslice.json has an unknown key 'endOfTurns'")]
    [InlineData("{ \"version\": 1, \"contracts\": [] }", "'contracts' in hardslice.json must be a JSON object")]
    [InlineData("{ \"version\": 1, \"externalEffects\": {} }", "'externalEffects' in hardslice.json must be a JSON array")]
    [InlineData("{ \"version\": 1, \"contracts\": { \"entities\": \"MyApp.Domain.IEntity, MyApp.Domain\" } }", "hardslice.json has an unknown key 'contracts.entities'")]
    [InlineData("{ \"version\": 1, \"contracts\": { \"entity\": \"MyApp.Domain.IEntity, MyApp.Domain\", \"entity\": \"MyApp.Domain.IEntity, MyApp.Domain\" } }", "hardslice.json declares 'contracts.entity' twice")]
    [InlineData("{ \"version\": 1, \"version\": 1 }", "hardslice.json declares 'version' twice")]
    [InlineData("{ \"style\": \"slices\" }", "hardslice.json has no 'version'")]
    [InlineData("{ \"version\": \"1\" }", "'version' in hardslice.json must be a whole number")]
    [InlineData("{ \"version\": 1.5 }", "'version' in hardslice.json must be a whole number")]
    [InlineData("{ \"version\": -1 }", "'version' in hardslice.json must be a whole number")]
    public async Task Reports_HS900_when_hardslice_json_is_not_in_the_expected_format(string configuration, string expected)
    {
        var diagnostic = (await AnalyzeAllAsync(CompileDomain(), configuration)).ShouldHaveSingleItem();

        diagnostic.Id.ShouldBe(ClassificationAnalyzer.ConfigurationId);
        diagnostic.GetMessage().ShouldStartWith(expected + ". ");
        diagnostic.Location.GetLineSpan().Path.ShouldBe(ConfigurationPath);
    }

    // A version these analyzers do not read is reported before its keys, which a later format may extend, with the update to make.
    [Theory]
    [InlineData("2")]
    [InlineData("0")]
    public async Task Reports_HS900_asking_for_an_update_when_hardslice_json_has_another_version(string version)
    {
        var configuration = Configuration.Replace("\"version\": 1,", $"\"version\": {version},").Replace("\"style\"", "\"baseline\": {}, \"style\"");

        var diagnostic = (await AnalyzeAllAsync(CompileDomain(), configuration)).ShouldHaveSingleItem();

        diagnostic.Id.ShouldBe(ClassificationAnalyzer.ConfigurationId);
        diagnostic.GetMessage().ShouldStartWith(
            $"hardslice.json declares version {version}, which this version of HardSlice.Analyzers does not read: it reads version 1. ");
        diagnostic.GetMessage().ShouldContain(
            "Fix: update HardSlice.Analyzers, and the hardslice.tool local tool with it, to the version that wrote hardslice.json.");
        diagnostic.Location.GetLineSpan().StartLinePosition.Line.ShouldBe(1);
    }

    // Editors read '$schema' to complete the file: it is never a misspelled key.
    [Fact]
    public async Task Accepts_a_schema_in_hardslice_json()
    {
        var configuration = Configuration.Replace("\"version\": 1,", "\"$schema\": \"https://example.invalid/hardslice.schema.json\", \"version\": 1,");

        (await AnalyzeAllAsync(CompileDomain(), configuration)).ShouldBeEmpty();
    }

    // PB-152: the prefix of the routes of the modules, optional. The architecture tests validate it: the analyzers only accept the key,
    // and a file without it, as every file written before it, stays silent.
    [Fact]
    public async Task Accepts_hardslice_json_with_or_without_the_prefix_of_the_routes()
    {
        Configuration.ShouldNotContain("\"routes\"");
        (await AnalyzeAllAsync(CompileDomain(), Configuration)).ShouldBeEmpty();

        var configuration = Configuration.Replace("\"shared\"", "\"routes\": { \"prefix\": \"/api\" }, \"shared\"");
        configuration.ShouldContain("\"routes\"");
        (await AnalyzeAllAsync(CompileDomain(), configuration)).ShouldBeEmpty();
    }

    // PB-159: the paths whose change alone skips the check in CI, optional, validated by the architecture tests.
    [Fact]
    public async Task Accepts_hardslice_json_with_or_without_the_paths_ignored_by_the_ci()
    {
        Configuration.ShouldNotContain("\"ci\"");
        (await AnalyzeAllAsync(CompileDomain(), Configuration)).ShouldBeEmpty();

        var configuration = Configuration.Replace("\"shared\"", "\"ci\": { \"pathsIgnore\": [\"docs/**\"] }, \"shared\"");
        configuration.ShouldContain("\"ci\"");
        (await AnalyzeAllAsync(CompileDomain(), configuration)).ShouldBeEmpty();
    }

    // PB-174, PB-176: the level and the limit of the check at the end of a turn, optional, validated by the architecture tests and the tool.
    [Theory]
    [InlineData("\"maxSeconds\": 60")]
    [InlineData("\"level\": \"light\"")]
    public async Task Accepts_hardslice_json_with_the_level_of_the_end_of_a_turn(string endOfTurn)
    {
        var configuration = Configuration.Replace("\"shared\"", $"\"endOfTurn\": {{ {endOfTurn} }}, \"shared\"");
        configuration.ShouldContain("\"endOfTurn\"");

        (await AnalyzeAllAsync(CompileDomain(), configuration)).ShouldBeEmpty();
    }

    // PB-162: the types of packages that HS020 treats as ports of external effects, optional.
    [Fact]
    public async Task Accepts_hardslice_json_with_or_without_external_effects()
    {
        Configuration.ShouldNotContain("\"externalEffects\"");
        var domain = CompileDomain();
        var application = CompileApplication(domain.ToMetadataReference(), "namespace MyApp.Features.Bookings { public static class BookingsModule; }");

        foreach (var effects in new[] { "[]", "[\"System.Net.Mail.SmtpClient, System.Net.Mail\"]" })
        {
            var configuration = Configuration.Replace("\"shared\"", $"\"externalEffects\": {effects}, \"shared\"");
            configuration.ShouldContain("\"externalEffects\"");
            (await AnalyzeAllAsync(domain, configuration)).ShouldBeEmpty();
            (await AnalyzeAllAsync(application, configuration)).ShouldBeEmpty();
        }
    }

    [Theory]
    [InlineData("[\"Chassis.Email.IEmailTransport\"]", "'externalEffects[0]' in hardslice.json is not '<metadata name>, <assembly>'")]
    [InlineData("[42]", "'externalEffects[0]' in hardslice.json is not '<metadata name>, <assembly>'")]
    [InlineData("[\"Chassis.Email.IEmailTransport, Chassis.Email\"]", "'externalEffects[0]' of hardslice.json, 'Chassis.Email.IEmailTransport', names assembly 'Chassis.Email', which is neither project 'MyApp' nor one of its references")]
    [InlineData("[\"System.Net.Mail.SmtpClient, System.Net.Mail\", \"System.Net.Mail.NoSuchTransport, System.Net.Mail\"]", "'externalEffects[1]' of hardslice.json, 'System.Net.Mail.NoSuchTransport', is not declared by assembly 'System.Net.Mail'")]
    public async Task Reports_HS900_for_HS020_naming_an_external_effect_that_it_cannot_resolve(string effects, string expected)
    {
        var configuration = Configuration.Replace("\"shared\"", $"\"externalEffects\": {effects}, \"shared\"");
        var application = CompileApplication(CompileDomain().ToMetadataReference(), "namespace MyApp.Features.Bookings { public static class BookingsModule; }");

        var diagnostic = (await AnalyzeAllAsync(application, configuration)).ShouldHaveSingleItem();

        diagnostic.Id.ShouldBe(ClassificationAnalyzer.ConfigurationId);
        diagnostic.GetMessage().ShouldStartWith(expected + ". The contracts of hardslice.json classify the types checked by HS020. Fix: ");
    }

    [Theory]
    [InlineData("\"MyApp.Domain.IEntity\"")]
    [InlineData("\"MyApp.Domain.IEntity,MyApp.Domain\"")]
    [InlineData("\"MyApp.Domain.IEntity, MyApp.Domain, Version=1.0.0.0\"")]
    [InlineData("\"MyApp.Domain.IEntity , MyApp.Domain\"")]
    [InlineData("42")]
    [InlineData("null")]
    public async Task Reports_HS900_naming_a_malformed_contract(string entity)
    {
        var configuration = Configuration.Replace("\"MyApp.Domain.IEntity, MyApp.Domain\"", entity);

        var diagnostic = (await AnalyzeAllAsync(CompileDomain(), configuration)).ShouldHaveSingleItem();

        diagnostic.GetMessage().ShouldStartWith(
            "'contracts.entity' in hardslice.json is not '<metadata name>, <assembly>'. "
            + "The contracts of hardslice.json classify the types checked by HS005, HS006, HS007, HS008, HS010, HS901 and HS902. "
            + "Fix: restore hardslice.json from version control; it expects the metadata name of the contract type then its declaring assembly, "
            + "such as \"MyApp.Domain.IEntity, MyApp.Domain\". Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.");
        diagnostic.Location.GetLineSpan().StartLinePosition.Line.ShouldBe(4);
    }

    // The reader stops at 64 levels, before its recursion can exhaust the stack of the compiler.
    [Fact]
    public async Task Reports_HS900_when_hardslice_json_nests_too_deep()
    {
        var configuration = new string('[', 10_000) + new string(']', 10_000);

        var diagnostic = (await AnalyzeAllAsync(CompileDomain(), configuration)).ShouldHaveSingleItem();

        diagnostic.Id.ShouldBe(ClassificationAnalyzer.ConfigurationId);
        diagnostic.GetMessage().ShouldStartWith("hardslice.json is not valid JSON at line 1, column 65: nesting deeper than 64 levels. ");
    }

    [Fact]
    public async Task Accepts_hardslice_json_nested_64_levels_deep()
    {
        var nested = new string('[', 62) + new string(']', 62);
        var configuration = Configuration.Replace("[\"Messaging\", \"Persistence\", \"Behaviors\"]", nested);
        configuration.ShouldContain(nested);

        // The architecture tests validate 'shared': the analyzers only read it as JSON.
        (await AnalyzeAllAsync(CompileDomain(), configuration)).ShouldBeEmpty();
    }

    // The project that holds the slices classifies with every contract: one of an assembly it neither is nor references,
    // such as after a rename, would silence HS004 to HS006 and HS901.
    [Fact]
    public async Task Reports_HS900_in_the_project_of_the_slices_when_a_contract_names_an_assembly_it_does_not_see()
    {
        var configuration = Configuration.Replace("`1, MyApp\"", "`1, MyApp.Web\"").Replace("`2, MyApp\"", "`2, MyApp.Web\"");
        var domain = CompileDomain();
        var application = CompileApplication(domain.ToMetadataReference(), "namespace MyApp.Features.Bookings { public static class BookingsModule; }");

        (await AnalyzeAllAsync(domain, configuration)).ShouldBeEmpty();
        var diagnostics = await AnalyzeAllAsync(application, configuration);

        diagnostics.Select(diagnostic => diagnostic.Id).Distinct().ShouldBe([ClassificationAnalyzer.ConfigurationId]);
        diagnostics.Select(diagnostic => diagnostic.GetMessage().Split(". ")[0]).ShouldBe(
            [
                "contract 'contracts.command' of hardslice.json, 'MyApp.Shared.Messaging.ICommand`1', names assembly 'MyApp.Web', which is neither project 'MyApp' nor one of its references",
                "contract 'contracts.query' of hardslice.json, 'MyApp.Shared.Messaging.IQuery`1', names assembly 'MyApp.Web', which is neither project 'MyApp' nor one of its references",
                "contract 'contracts.requestHandler' of hardslice.json, 'MyApp.Shared.Messaging.IRequestHandler`2', names assembly 'MyApp.Web', which is neither project 'MyApp' nor one of its references",
                "contract 'contracts.domainEventHandler' of hardslice.json, 'MyApp.Shared.Messaging.IDomainEventHandler`1', names assembly 'MyApp.Web', which is neither project 'MyApp' nor one of its references"
            ],
            ignoreOrder: true);
        diagnostics.First().GetMessage().ShouldEndWith(
            "Fix: restore hardslice.json, or the name of the project that declares 'MyApp.Shared.Messaging.ICommand`1', from version control. "
            + "Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.");
    }

    // Without 'MyApp.Features', a project only references some contracts: the others stay invisible, as in the domain.
    [Fact]
    public async Task Does_not_require_an_unseen_assembly_in_a_project_without_slices()
    {
        var configuration = Configuration.Replace("`1, MyApp\"", "`1, MyApp.Web\"").Replace("`2, MyApp\"", "`2, MyApp.Web\"");
        var application = CompileApplication(CompileDomain().ToMetadataReference(), "namespace MyApp.Shared.Clock { public sealed class Clock; }");

        (await AnalyzeAllAsync(application, configuration)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Reports_HS900_when_a_contract_key_is_missing()
    {
        var configuration = Configuration.Replace("\"domainEvent\": \"MyApp.Domain.IDomainEvent, MyApp.Domain\",", "");

        var diagnostic = (await AnalyzeAllAsync(CompileDomain(), configuration)).ShouldHaveSingleItem();

        diagnostic.GetMessage().ShouldStartWith(
            "hardslice.json declares no contract 'contracts.domainEvent'. The contracts of hardslice.json classify the types checked by HS009 and HS901. "
            + "Fix: restore hardslice.json from version control; it declares \"domainEvent\": \"MyApp.Domain.IDomainEvent, MyApp.Domain\".");
    }

    [Fact]
    public async Task Reports_HS900_when_two_keys_designate_the_same_type()
    {
        var configuration = Configuration.Replace("IQuery`1, MyApp", "ICommand`1, MyApp");

        var diagnostic = (await AnalyzeAllAsync(CompileDomain(), configuration)).ShouldHaveSingleItem();

        diagnostic.GetMessage().ShouldStartWith(
            "contracts 'contracts.command' and 'contracts.query' of hardslice.json both designate 'MyApp.Shared.Messaging.ICommand`1, MyApp'. "
            + "The contracts of hardslice.json classify the types checked by HS004, HS005, HS006 and HS901.");
    }

    [Fact]
    public async Task Reports_HS900_when_the_aggregate_root_contract_does_not_derive_from_the_entity_contract()
    {
        var domain = Compile(
            "MyApp.Domain",
            [("Contracts.cs", "namespace MyApp.Domain; public interface IEntity; public interface IAggregateRoot; public interface IDomainEvent;"), ("Usings.cs", ImplicitUsings)]);

        var diagnostic = (await AnalyzeAllAsync(domain, Configuration)).ShouldHaveSingleItem();

        diagnostic.GetMessage().ShouldBe(
            "contract 'contracts.aggregateRoot', 'IAggregateRoot', does not derive from contract 'contracts.entity', 'IEntity'. "
            + "The contracts of hardslice.json classify the types checked by HS005, HS006, HS007, HS008, HS010, HS901 and HS902. "
            + "Fix: declare 'IAggregateRoot' as deriving from 'IEntity': an aggregate root is an entity. Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.");
    }

    // PB-067: the optional contract of the commands that only the application sends is a command contract.
    private const string SystemCommandKey = ",\n    \"systemCommand\": \"MyApp.Shared.Messaging.ISystemCommand`1, MyApp\"";

    [Fact]
    public async Task Accepts_a_system_command_contract_that_derives_from_the_command_contract_and_a_file_without_it()
    {
        var configuration = Configuration.Replace("\"command\": \"MyApp.Shared.Messaging.ICommand`1, MyApp\"", "\"command\": \"MyApp.Shared.Messaging.ICommand`1, MyApp\"" + SystemCommandKey);
        configuration.ShouldContain("\"systemCommand\"");
        var domain = CompileDomain();
        var application = CompileApplication(
            domain.ToMetadataReference(),
            "namespace MyApp.Shared.Messaging; public interface ISystemCommand<TResponse> : ICommand<TResponse>;");

        (await AnalyzeAllAsync(domain, configuration)).ShouldBeEmpty();
        (await AnalyzeAllAsync(application, configuration)).ShouldBeEmpty();
        (await AnalyzeAllAsync(application, Configuration)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Reports_HS900_when_the_system_command_contract_does_not_derive_from_the_command_contract()
    {
        var configuration = Configuration.Replace("\"command\": \"MyApp.Shared.Messaging.ICommand`1, MyApp\"", "\"command\": \"MyApp.Shared.Messaging.ICommand`1, MyApp\"" + SystemCommandKey);
        var application = CompileApplication(
            CompileDomain().ToMetadataReference(),
            "namespace MyApp.Shared.Messaging; public interface ISystemCommand<TResponse> : IRequest<TResponse>;");

        var diagnostic = (await AnalyzeAllAsync(application, configuration)).ShouldHaveSingleItem();

        diagnostic.Id.ShouldBe(ClassificationAnalyzer.ConfigurationId);
        diagnostic.GetMessage().ShouldBe(
            "contract 'contracts.systemCommand', 'ISystemCommand', does not derive from contract 'contracts.command', 'ICommand'. "
            + "The contracts of hardslice.json classify the types checked by HS004. "
            + "Fix: declare 'ISystemCommand' as deriving from 'ICommand': a system command is a command, which goes through the same pipeline. "
            + "Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.");
        diagnostic.Location.GetLineSpan().StartLinePosition.Line.ShouldBe(8);
    }

    [Fact]
    public async Task Accepts_comments_in_hardslice_json()
    {
        var configuration = "// HardSlice configuration\n" + Configuration.Replace("\"style\": \"slices\",", "\"style\": \"slices\", /* the only style */");

        (await AnalyzeAllAsync(CompileDomain(), configuration)).ShouldBeEmpty();
    }

    // Only HS004 to HS006 and HS020 need the handler contract: HS900 stays silent while they are off.
    [Fact]
    public async Task Does_not_report_a_contract_no_active_rule_needs()
    {
        var configuration = Configuration.Replace(",\n    \"requestHandler\": \"MyApp.Shared.Messaging.IRequestHandler`2, MyApp\"", "");
        configuration.ShouldNotContain("requestHandler");
        var application = CompileApplication(CompileDomain().ToMetadataReference());

        (await AnalyzeAllAsync(
                WithSeverities(application, ("HS004", ReportDiagnostic.Suppress), ("HS005", ReportDiagnostic.Suppress), ("HS006", ReportDiagnostic.Suppress), ("HS020", ReportDiagnostic.Suppress)),
                configuration))
            .ShouldBeEmpty();
        (await AnalyzeAllAsync(application, configuration)).ShouldHaveSingleItem().GetMessage().ShouldStartWith(
            "hardslice.json declares no contract 'contracts.requestHandler'. The contracts of hardslice.json classify the types checked by HS004, HS005, HS006 and HS020. ");
    }

    // Only HS004, to recognize reaction slices, and HS020, to check their handlers, need the domain event handler contract.
    [Fact]
    public async Task Reports_a_missing_domain_event_handler_contract_while_HS004_is_active()
    {
        var configuration = Configuration.Replace(",\n    \"domainEventHandler\": \"MyApp.Shared.Messaging.IDomainEventHandler`1, MyApp\"", "");
        configuration.ShouldNotContain("domainEventHandler");
        var application = CompileApplication(CompileDomain().ToMetadataReference());

        (await AnalyzeAllAsync(WithSeverities(application, ("HS004", ReportDiagnostic.Suppress), ("HS020", ReportDiagnostic.Suppress)), configuration)).ShouldBeEmpty();
        (await AnalyzeAllAsync(application, configuration)).ShouldHaveSingleItem().GetMessage().ShouldBe(
            "hardslice.json declares no contract 'contracts.domainEventHandler'. The contracts of hardslice.json classify the types checked by HS004 and HS020. "
            + "Fix: restore hardslice.json from version control; it declares \"domainEventHandler\": \"MyApp.Shared.Messaging.IDomainEventHandler`1, MyApp\". "
            + "Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.");
    }

    [Fact]
    public async Task Reports_HS900_only_for_the_rules_that_are_active()
    {
        var domain = CompileDomain();

        (await AnalyzeAllAsync(
                WithSeverities(
                    domain,
                    ("HS004", ReportDiagnostic.Suppress),
                    ("HS005", ReportDiagnostic.Suppress),
                    ("HS006", ReportDiagnostic.Suppress),
                    ("HS007", ReportDiagnostic.Suppress),
                    ("HS008", ReportDiagnostic.Suppress),
                    ("HS009", ReportDiagnostic.Suppress),
                    ("HS010", ReportDiagnostic.Suppress),
                    ("HS020", ReportDiagnostic.Suppress),
                    ("HS901", ReportDiagnostic.Suppress),
                    ("HS902", ReportDiagnostic.Suppress)),
                configuration: null))
            .ShouldBeEmpty();
        (await AnalyzeAllAsync(
                WithSeverities(
                    domain,
                    ("HS004", ReportDiagnostic.Suppress),
                    ("HS005", ReportDiagnostic.Suppress),
                    ("HS006", ReportDiagnostic.Suppress),
                    ("HS007", ReportDiagnostic.Suppress),
                    ("HS008", ReportDiagnostic.Suppress),
                    ("HS009", ReportDiagnostic.Suppress),
                    ("HS010", ReportDiagnostic.Suppress),
                    ("HS020", ReportDiagnostic.Suppress),
                    ("HS902", ReportDiagnostic.Suppress)),
                configuration: null))
            .ShouldHaveSingleItem().GetMessage().ShouldContain("checked by HS901.");
        (await AnalyzeAllAsync(
                WithSeverities(
                    domain,
                    ("HS004", ReportDiagnostic.Suppress),
                    ("HS005", ReportDiagnostic.Suppress),
                    ("HS006", ReportDiagnostic.Suppress),
                    ("HS007", ReportDiagnostic.Suppress),
                    ("HS008", ReportDiagnostic.Suppress),
                    ("HS009", ReportDiagnostic.Suppress),
                    ("HS020", ReportDiagnostic.Suppress),
                    ("HS901", ReportDiagnostic.Suppress),
                    ("HS902", ReportDiagnostic.Suppress)),
                configuration: null))
            .ShouldHaveSingleItem().GetMessage().ShouldContain("checked by HS010.");
        (await AnalyzeAllAsync(
                WithSeverities(
                    domain,
                    ("HS005", ReportDiagnostic.Suppress),
                    ("HS006", ReportDiagnostic.Suppress),
                    ("HS007", ReportDiagnostic.Suppress),
                    ("HS008", ReportDiagnostic.Suppress),
                    ("HS009", ReportDiagnostic.Suppress),
                    ("HS010", ReportDiagnostic.Suppress),
                    ("HS020", ReportDiagnostic.Suppress),
                    ("HS901", ReportDiagnostic.Suppress),
                    ("HS902", ReportDiagnostic.Suppress)),
                configuration: null))
            .ShouldHaveSingleItem().GetMessage().ShouldContain("checked by HS004.");
        (await AnalyzeAllAsync(
                WithSeverities(
                    domain,
                    ("HS004", ReportDiagnostic.Suppress),
                    ("HS006", ReportDiagnostic.Suppress),
                    ("HS007", ReportDiagnostic.Suppress),
                    ("HS008", ReportDiagnostic.Suppress),
                    ("HS009", ReportDiagnostic.Suppress),
                    ("HS010", ReportDiagnostic.Suppress),
                    ("HS020", ReportDiagnostic.Suppress),
                    ("HS901", ReportDiagnostic.Suppress),
                    ("HS902", ReportDiagnostic.Suppress)),
                configuration: null))
            .ShouldHaveSingleItem().GetMessage().ShouldContain("checked by HS005.");
        (await AnalyzeAllAsync(
                WithSeverities(
                    domain,
                    ("HS004", ReportDiagnostic.Suppress),
                    ("HS005", ReportDiagnostic.Suppress),
                    ("HS007", ReportDiagnostic.Suppress),
                    ("HS008", ReportDiagnostic.Suppress),
                    ("HS009", ReportDiagnostic.Suppress),
                    ("HS010", ReportDiagnostic.Suppress),
                    ("HS020", ReportDiagnostic.Suppress),
                    ("HS901", ReportDiagnostic.Suppress),
                    ("HS902", ReportDiagnostic.Suppress)),
                configuration: null))
            .ShouldHaveSingleItem().GetMessage().ShouldContain("checked by HS006.");
        (await AnalyzeAllAsync(
                WithSeverities(
                    domain,
                    ("HS004", ReportDiagnostic.Suppress),
                    ("HS005", ReportDiagnostic.Suppress),
                    ("HS006", ReportDiagnostic.Suppress),
                    ("HS008", ReportDiagnostic.Suppress),
                    ("HS009", ReportDiagnostic.Suppress),
                    ("HS010", ReportDiagnostic.Suppress),
                    ("HS020", ReportDiagnostic.Suppress),
                    ("HS901", ReportDiagnostic.Suppress),
                    ("HS902", ReportDiagnostic.Suppress)),
                configuration: null))
            .ShouldHaveSingleItem().GetMessage().ShouldContain("checked by HS007.");
        (await AnalyzeAllAsync(
                WithSeverities(
                    domain,
                    ("HS004", ReportDiagnostic.Suppress),
                    ("HS005", ReportDiagnostic.Suppress),
                    ("HS006", ReportDiagnostic.Suppress),
                    ("HS007", ReportDiagnostic.Suppress),
                    ("HS009", ReportDiagnostic.Suppress),
                    ("HS010", ReportDiagnostic.Suppress),
                    ("HS020", ReportDiagnostic.Suppress),
                    ("HS901", ReportDiagnostic.Suppress),
                    ("HS902", ReportDiagnostic.Suppress)),
                configuration: null))
            .ShouldHaveSingleItem().GetMessage().ShouldContain("checked by HS008.");
        (await AnalyzeAllAsync(
                WithSeverities(
                    domain,
                    ("HS004", ReportDiagnostic.Suppress),
                    ("HS005", ReportDiagnostic.Suppress),
                    ("HS006", ReportDiagnostic.Suppress),
                    ("HS007", ReportDiagnostic.Suppress),
                    ("HS008", ReportDiagnostic.Suppress),
                    ("HS010", ReportDiagnostic.Suppress),
                    ("HS020", ReportDiagnostic.Suppress),
                    ("HS901", ReportDiagnostic.Suppress),
                    ("HS902", ReportDiagnostic.Suppress)),
                configuration: null))
            .ShouldHaveSingleItem().GetMessage().ShouldContain("checked by HS009.");
        // HS019 is off by default: it needs its contract only where a setting, such as the All mode, turns it on.
        (await AnalyzeAllAsync(
                WithSeverities(
                    domain,
                    ("HS004", ReportDiagnostic.Suppress),
                    ("HS005", ReportDiagnostic.Suppress),
                    ("HS006", ReportDiagnostic.Suppress),
                    ("HS007", ReportDiagnostic.Suppress),
                    ("HS008", ReportDiagnostic.Suppress),
                    ("HS009", ReportDiagnostic.Suppress),
                    ("HS010", ReportDiagnostic.Suppress),
                    ("HS020", ReportDiagnostic.Suppress),
                    ("HS019", ReportDiagnostic.Info),
                    ("HS901", ReportDiagnostic.Suppress),
                    ("HS902", ReportDiagnostic.Suppress)),
                configuration: null))
            .ShouldHaveSingleItem().GetMessage().ShouldContain("checked by HS019.");
    }

    [Fact]
    public async Task Does_not_apply_to_test_projects()
    {
        var domain = CompileDomain("namespace MyApp.Domain.Bookings; public sealed class BookingSnapshot : IAggregateRoot, IDomainEvent;");

        (await AnalyzeAllAsync(domain, configuration: null, isTestProject: true)).ShouldBeEmpty();
        (await AnalyzeAllAsync(domain, Configuration, isTestProject: true)).ShouldBeEmpty();
    }

    private static CSharpCompilation CompileDomain(params string[] sources) =>
        Compile(
            "MyApp.Domain",
            sources.Select((source, index) => ($"Domain{index}.cs", source))
                .Append(("Contracts.cs", DomainContracts))
                .Append(("Usings.cs", ImplicitUsings)));

    private static CSharpCompilation CompileApplication(MetadataReference domain, params string[] sources) =>
        CompileApplication([domain], sources);

    private static CSharpCompilation CompileApplication(MetadataReference[] references, params string[] sources) =>
        Compile(
            "MyApp",
            sources.Select((source, index) => ($"Application{index}.cs", source))
                .Append(("Messaging.cs", Messaging))
                .Append(("Usings.cs", ImplicitUsings))
                .Append(("EntityFrameworkUsings.cs", EntityFrameworkUsings)),
            [.. references, .. PackageReferences("Microsoft.EntityFrameworkCore")]);

    private static Compilation WithSeverities(Compilation compilation, params (string Id, ReportDiagnostic Severity)[] severities) =>
        compilation.WithOptions(compilation.Options.WithSpecificDiagnosticOptions(
            severities.ToImmutableDictionary(severity => severity.Id, severity => severity.Severity)));

    // Each diagnostic as its id and the source text it points at.
    private static string[] Located(IEnumerable<Diagnostic> diagnostics) =>
        diagnostics
            .Select(diagnostic => $"{diagnostic.Id} {diagnostic.Location.SourceTree!.GetText(TestContext.Current.CancellationToken).ToString(diagnostic.Location.SourceSpan)}")
            .ToArray();
}

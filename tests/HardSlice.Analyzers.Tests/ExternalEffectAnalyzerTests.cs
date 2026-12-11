using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using static HardSlice.Analyzers.Tests.AnalyzerHarness;

namespace HardSlice.Analyzers.Tests;

// HS020: a handler inside the transaction of a command, or a query handler, never receives the port of an external effect.
public sealed class ExternalEffectAnalyzerTests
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
            "domainEventHandler": "MyApp.Shared.Messaging.IDomainEventHandler`1, MyApp",
            "afterCommitHandler": "MyApp.Shared.Messaging.IAfterCommitHandler`1, MyApp",
            "externalEffect": "MyApp.Shared.Messaging.IExternalEffect, MyApp"
          },
          "shared": {
            "allowedFolders": ["Messaging", "Persistence", "Behaviors"]
          }
        }
        """;

    // A file generated before the outbox: neither the after-commit handlers nor the ports of the external effects.
    private static readonly string ConfigurationBeforeTheOutbox = Configuration
        .Replace(",\n    \"afterCommitHandler\": \"MyApp.Shared.Messaging.IAfterCommitHandler`1, MyApp\"", "")
        .Replace(",\n    \"externalEffect\": \"MyApp.Shared.Messaging.IExternalEffect, MyApp\"", "");

    private const string Domain =
        """
        namespace MyApp.Domain
        {
            public interface IEntity;

            public interface IAggregateRoot : IEntity;

            public interface IDomainEvent;
        }

        namespace MyApp.Domain.Members.Events
        {
            public sealed record MemberInvited(Guid MemberId, string Email) : IDomainEvent;
        }
        """;

    private const string Messaging =
        """
        using MyApp.Domain;

        namespace MyApp.Shared.Messaging
        {
            public interface IRequest<TResponse>;

            public interface ICommand<TResponse> : IRequest<TResponse>;

            public interface IQuery<TResponse> : IRequest<TResponse>;

            public interface IRequestHandler<in TRequest, TResponse> where TRequest : IRequest<TResponse>;

            public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent;

            public interface IAfterCommitHandler<in TEvent> where TEvent : IDomainEvent;

            public interface IExternalEffect;
        }
        """;

    // The port of the module Members, in its public contract, and its adapter.
    private const string Port =
        """
        using System.Net.Mail;
        using MyApp.Shared.Messaging;

        namespace MyApp.Features.Members
        {
            public interface IEmailSender : IExternalEffect
            {
                Task Send(string to, Guid key, CancellationToken cancellationToken);
            }

            internal sealed class SmtpEmailSender(SmtpClient smtp) : IEmailSender
            {
                public Task Send(string to, Guid key, CancellationToken cancellationToken) => smtp.SendMailAsync("noreply@example.com", to, "Invitation", key.ToString(), cancellationToken);
            }
        }
        """;

    private static CSharpCompilation CompileDomain() =>
        Compile("MyApp.Domain", [("Domain.cs", Domain), ("Usings.cs", ImplicitUsings)]);

    private static Task<ImmutableArray<Diagnostic>> VerifyAsync(params string[] markedSources) =>
        VerifyWithAsync(Configuration, markedSources);

    private static Task<ImmutableArray<Diagnostic>> VerifyWithAsync(string configuration, params string[] markedSources) =>
        AnalyzerHarness.VerifyAsync(
            new ExternalEffectAnalyzer(),
            ExternalEffectAnalyzer.DiagnosticId,
            "MyApp",
            configuration,
            [Reference(CompileDomain(), asMetadata: false)],
            OutputKind.DynamicallyLinkedLibrary,
            [.. markedSources, Messaging, Port]);

    [Fact]
    public async Task Reports_the_port_of_an_effect_in_the_primary_constructor_of_a_command_handler()
    {
        var diagnostic = (await VerifyAsync(
            """
            using MyApp.Features.Members;
            using MyApp.Shared.Messaging;

            namespace MyApp.Features.Members.InviteMember;

            public sealed record InviteMemberCommand(string Email) : ICommand<Guid>;

            internal sealed class InviteMemberHandler(IEmailSender [|sender|]) : IRequestHandler<InviteMemberCommand, Guid>;
            """)).ShouldHaveSingleItem();

        diagnostic.GetMessage().ShouldBe(
            "command handler 'InviteMemberHandler' of 'InviteMemberCommand' receives 'IEmailSender', the port of an external effect, in its constructor. "
            + "An external effect produced inside the transaction of a command happens even when the command rolls back, and a query never produces one: "
            + "only an after-commit handler, called once the command has committed, receives the port of an external effect. "
            + "Fix: remove 'sender' from 'InviteMemberHandler', have the aggregate raise a domain event that records the fact, "
            + "and produce the effect in an after-commit handler of that event that receives 'IEmailSender', "
            + "generated by 'dotnet new hardslice-event --reaction <Module>/<Slice> --after-commit'. "
            + "Skill: add-domain-event. Doc: 'docs/rules/HS020.md'.");
    }

    [Fact]
    public async Task Reports_the_port_of_an_effect_in_a_constructor_of_a_query_handler_and_of_a_domain_event_handler()
    {
        var diagnostics = await VerifyAsync(
            """
            using MyApp.Features.Members;
            using MyApp.Shared.Messaging;

            namespace MyApp.Features.Members.GetMember;

            public sealed record GetMemberQuery(Guid Id) : IQuery<string>;

            internal sealed class GetMemberHandler : IRequestHandler<GetMemberQuery, string>
            {
                private readonly IEmailSender _sender;

                public GetMemberHandler(IEmailSender [|sender|]) => _sender = sender;
            }
            """,
            """
            using MyApp.Domain.Members.Events;
            using MyApp.Features.Members;
            using MyApp.Shared.Messaging;

            namespace MyApp.Features.Members.NotifyOnMemberInvited;

            internal sealed class NotifyOnMemberInvitedHandler(IEmailSender [|sender|]) : IDomainEventHandler<MemberInvited>;
            """);

        diagnostics.Select(diagnostic => diagnostic.GetMessage().Split(" in its constructor.")[0]).ShouldBe(
        [
            "query handler 'GetMemberHandler' of 'GetMemberQuery' receives 'IEmailSender', the port of an external effect,",
            "domain event handler 'NotifyOnMemberInvitedHandler' of 'MemberInvited' receives 'IEmailSender', the port of an external effect,"
        ]);
    }

    [Fact]
    public async Task Reports_an_SMTP_client_and_a_port_held_by_a_generic_type_or_an_array()
    {
        var diagnostics = await VerifyAsync(
            """
            using System.Net.Mail;
            using MyApp.Features.Members;
            using MyApp.Shared.Messaging;

            namespace MyApp.Features.Members.InviteMember;

            public sealed record InviteMemberCommand(string Email) : ICommand<Guid>;

            internal sealed class InviteMemberHandler(SmtpClient [|smtp|], IEnumerable<IEmailSender> [|senders|], Lazy<IEmailSender>[] [|lazySenders|], HttpClient http)
                : IRequestHandler<InviteMemberCommand, Guid>;
            """);

        diagnostics.Select(diagnostic => diagnostic.GetMessage().Split(" in its constructor.")[0]).ShouldBe(
        [
            "command handler 'InviteMemberHandler' of 'InviteMemberCommand' receives 'SmtpClient', an SMTP client that sends e-mails,",
            "command handler 'InviteMemberHandler' of 'InviteMemberCommand' receives 'IEnumerable<IEmailSender>', which holds 'IEmailSender', the port of an external effect,",
            "command handler 'InviteMemberHandler' of 'InviteMemberCommand' receives 'Lazy<IEmailSender>[]', which holds 'IEmailSender', the port of an external effect,"
        ]);
        diagnostics[0].GetMessage().ShouldContain(
            "that receives the port of the effect, such as 'IEmailSender : IExternalEffect' in the public contract of the module, whose adapter uses 'SmtpClient', ");
    }

    // The after-commit handler is the one that receives the port; an adapter, a service and an HttpClient are not handlers in
    // the transaction, and a command may read from outside.
    [Fact]
    public async Task Accepts_the_port_in_an_after_commit_handler_an_adapter_and_an_HttpClient_in_a_command_handler()
    {
        await VerifyAsync(
            """
            using System.Net.Mail;
            using MyApp.Domain.Members.Events;
            using MyApp.Features.Members;
            using MyApp.Shared.Messaging;

            namespace MyApp.Features.Members.SendInvitation;

            internal sealed class SendInvitationHandler(IEmailSender sender, SmtpClient smtp) : IAfterCommitHandler<MemberInvited>;
            """,
            """
            using MyApp.Shared.Messaging;

            namespace MyApp.Features.Members.ImportMembers;

            public sealed record ImportMembersCommand(Uri Source) : ICommand<int>;

            internal sealed class ImportMembersHandler(HttpClient http, IHttpClientFactory clients) : IRequestHandler<ImportMembersCommand, int>;
            """);
    }

    // A command whose type a handler takes as a type parameter is still a command.
    [Fact]
    public async Task Reports_a_handler_generic_over_its_command()
    {
        var diagnostic = (await VerifyAsync(
            """
            using MyApp.Features.Members;
            using MyApp.Shared.Messaging;

            namespace MyApp.Features.Members.InviteMember;

            internal sealed class AuditedHandler<TCommand>(IEmailSender [|sender|]) : IRequestHandler<TCommand, bool> where TCommand : ICommand<bool>;
            """)).ShouldHaveSingleItem();

        diagnostic.GetMessage().ShouldStartWith("command handler 'AuditedHandler<TCommand>' of 'TCommand' receives 'IEmailSender'");
    }

    // Without the contract externalEffect, a solution generated before the outbox: its ports are unknown, SmtpClient is not.
    [Fact]
    public async Task Reports_SmtpClient_alone_without_the_contract_of_the_ports()
    {
        await VerifyWithAsync(
            ConfigurationBeforeTheOutbox,
            """
            using System.Net.Mail;
            using MyApp.Features.Members;
            using MyApp.Shared.Messaging;

            namespace MyApp.Features.Members.InviteMember;

            public sealed record InviteMemberCommand(string Email) : ICommand<Guid>;

            internal sealed class InviteMemberHandler(IEmailSender sender, SmtpClient [|smtp|]) : IRequestHandler<InviteMemberCommand, Guid>;
            """);
    }

    // The contract and the port declared by a referenced assembly, compiled as a package.
    [Fact]
    public async Task Reports_a_port_of_a_referenced_assembly()
    {
        var contracts = Compile(
            "MyApp.Contracts",
            [("Messaging.cs", Messaging), ("Port.cs", "namespace MyApp.Contracts; public interface ISmsSender : MyApp.Shared.Messaging.IExternalEffect;"), ("Usings.cs", ImplicitUsings)],
            [Reference(CompileDomain(), asMetadata: true)]);
        var configuration = Configuration.Replace(", MyApp\"", ", MyApp.Contracts\"");

        var diagnostic = (await AnalyzerHarness.VerifyAsync(
            new ExternalEffectAnalyzer(),
            ExternalEffectAnalyzer.DiagnosticId,
            "MyApp",
            configuration,
            [Reference(CompileDomain(), asMetadata: true), Reference(contracts, asMetadata: true)],
            OutputKind.DynamicallyLinkedLibrary,
            """
            using MyApp.Contracts;
            using MyApp.Shared.Messaging;

            namespace MyApp.Features.Members.InviteMember;

            public sealed record InviteMemberCommand(string Phone) : ICommand<Guid>;

            internal sealed class InviteMemberHandler(ISmsSender [|sms|]) : IRequestHandler<InviteMemberCommand, Guid>;
            """)).ShouldHaveSingleItem();

        diagnostic.GetMessage().ShouldStartWith("command handler 'InviteMemberHandler' of 'InviteMemberCommand' receives 'ISmsSender', the port of an external effect,");
    }

    // PB-162: the transport of a package that never references the application, and so knows no IExternalEffect, declared in
    // 'externalEffects' of hardslice.json: the type itself, a class that implements it and a type that holds it are reported, an
    // after-commit handler receives them.
    private const string EmailPackage =
        """
        namespace Chassis.Email
        {
            public interface IEmailTransport
            {
                Task Send(string to, string body, CancellationToken cancellationToken);
            }

            public sealed class SmtpTransport : IEmailTransport
            {
                public Task Send(string to, string body, CancellationToken cancellationToken) => Task.CompletedTask;
            }
        }
        """;

    private const string HandlersOfTheTransport =
        """
        using Chassis.Email;
        using MyApp.Domain.Members.Events;
        using MyApp.Shared.Messaging;

        namespace MyApp.Features.Members.InviteMember
        {
            public sealed record InviteMemberCommand(string Email) : ICommand<Guid>;

            internal sealed class InviteMemberHandler(IEmailTransport [|transport|], SmtpTransport [|smtp|], Lazy<IEmailTransport> [|later|])
                : IRequestHandler<InviteMemberCommand, Guid>;
        }

        namespace MyApp.Features.Members.SendInvitation
        {
            internal sealed class SendInvitationHandler(IEmailTransport transport) : IAfterCommitHandler<MemberInvited>;
        }
        """;

    [Fact]
    public async Task Reports_a_type_of_a_package_that_externalEffects_declares_and_what_implements_or_holds_it()
    {
        var package = Compile("Chassis.Email", [("Email.cs", EmailPackage), ("Usings.cs", ImplicitUsings)]);
        var configuration = Configuration.Replace("\"shared\"", "\"externalEffects\": [\"Chassis.Email.IEmailTransport, Chassis.Email\"],\n  \"shared\"");
        configuration.ShouldContain("externalEffects");

        var diagnostics = await AnalyzerHarness.VerifyAsync(
            new ExternalEffectAnalyzer(),
            ExternalEffectAnalyzer.DiagnosticId,
            "MyApp",
            configuration,
            [Reference(CompileDomain(), asMetadata: false), Reference(package, asMetadata: true)],
            OutputKind.DynamicallyLinkedLibrary,
            HandlersOfTheTransport, Messaging, Port);

        diagnostics[0].GetMessage().ShouldStartWith(
            "command handler 'InviteMemberHandler' of 'InviteMemberCommand' receives 'IEmailTransport', the port of an external effect, in its constructor.");
        diagnostics[2].GetMessage().ShouldStartWith(
            "command handler 'InviteMemberHandler' of 'InviteMemberCommand' receives 'Lazy<IEmailTransport>', which holds 'IEmailTransport', the port of an external effect,");
    }

    // Without 'externalEffects', a type of a package that does not implement IExternalEffect escapes the rule, as before PB-162.
    [Fact]
    public async Task Leaves_a_type_of_a_package_alone_without_externalEffects()
    {
        var package = Compile("Chassis.Email", [("Email.cs", EmailPackage), ("Usings.cs", ImplicitUsings)]);

        await AnalyzerHarness.VerifyAsync(
            new ExternalEffectAnalyzer(),
            ExternalEffectAnalyzer.DiagnosticId,
            "MyApp",
            Configuration,
            [Reference(CompileDomain(), asMetadata: false), Reference(package, asMetadata: true)],
            OutputKind.DynamicallyLinkedLibrary,
            HandlersOfTheTransport.Replace("[|", "").Replace("|]", ""), Messaging, Port);
    }

    [Fact]
    public async Task Reports_nothing_in_a_test_project()
    {
        var application = Compile(
            "MyApp.Tests",
            [
                ("InviteMember.cs",
                    """
                    using MyApp.Features.Members;
                    using MyApp.Shared.Messaging;

                    namespace MyApp.Features.Members.InviteMember;

                    public sealed record InviteMemberCommand(string Email) : ICommand<Guid>;

                    internal sealed class InviteMemberHandler(IEmailSender sender) : IRequestHandler<InviteMemberCommand, Guid>;
                    """),
                ("Messaging.cs", Messaging),
                ("Port.cs", Port),
                ("Usings.cs", ImplicitUsings)
            ],
            [Reference(CompileDomain(), asMetadata: false)]);

        (await application
                .WithAnalyzers([new ExternalEffectAnalyzer()], Options(Configuration.Replace(", MyApp\"", ", MyApp.Tests\""), isTestProject: true))
                .GetAnalyzerDiagnosticsAsync(TestContext.Current.CancellationToken))
            .ShouldBeEmpty();
    }
}

using System.Collections.Immutable;
using HardSlice.Analyzers.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace HardSlice.Analyzers;

// HS020: a handler that runs inside the transaction of a command, or a query handler, never receives the port of an external
// effect. A command handler, a query handler or a domain event handler, recognized by the contracts requestHandler and
// domainEventHandler of hardslice.json, command and query naming its kind, reports each parameter of its constructors, the primary constructor included,
// whose type implements the optional contract externalEffect, is or implements a type of the optional 'externalEffects' of
// hardslice.json, such as the transport of a package that knows no IExternalEffect, or is System.Net.Mail.SmtpClient, itself or held by a generic type
// or an array, such as IEnumerable<IEmailSender> or Lazy<IEmailSender>. An after-commit handler, declared by the optional contract
// afterCommitHandler, is the one that receives them. An effect that goes through no marked port, such as a POST by an HttpClient,
// is not detected, and an HttpClient is never reported: a command may read from outside. Generated code is analyzed. Not applied
// to test projects.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ExternalEffectAnalyzer : DiagnosticAnalyzer
{
    public const string DiagnosticId = "HS020";

    private const string SmtpClientName = "System.Net.Mail.SmtpClient";

    private static readonly DiagnosticDescriptor Rule = new(
        DiagnosticId,
        title: "A handler inside the transaction of a command receives the port of an external effect",
        messageFormat: "{0} '{1}' of '{2}' receives '{3}'{4} in its constructor. "
            + "An external effect produced inside the transaction of a command happens even when the command rolls back, and a query never produces one: "
            + "only an after-commit handler, called once the command has committed, receives the port of an external effect. "
            + "Fix: {5}. Skill: add-domain-event. Doc: 'docs/rules/HS020.md'.",
        category: "HardSlice.Architecture",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: RuleSheet.Uri(DiagnosticId));

    private static readonly SymbolDisplayFormat DisplayFormat = new(
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypes,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        miscellaneousOptions: SymbolDisplayMiscellaneousOptions.UseSpecialTypes
            | SymbolDisplayMiscellaneousOptions.IncludeNullableReferenceTypeModifier);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

    public override void Initialize(AnalysisContext context)
    {
        // An auto-generated header must not exempt a handler from the rule.
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            if (RuleActivation.IsTestProject(start.Options))
                return;

            // Without usable contracts, HS900 reports the configuration. The domain sees none of the handler contracts.
            var model = DomainModel.For(start.Compilation, start.Options, start.CancellationToken);
            var requestHandler = model.Contract(ContractKeys.RequestHandler);
            var eventHandler = model.Contract(ContractKeys.DomainEventHandler);
            var externalEffect = model.Contract(ContractKeys.ExternalEffect);
            var smtpClient = start.Compilation.GetTypeByMetadataName(SmtpClientName);
            if ((requestHandler is null && eventHandler is null) || (externalEffect is null && smtpClient is null && model.ExternalEffects.IsEmpty))
                return;

            var effects = new Effects(model, externalEffect, smtpClient);
            start.RegisterSymbolAction(symbolContext => Analyze(symbolContext, model, requestHandler, eventHandler, effects), SymbolKind.NamedType);
        });
    }

    private static void Analyze(
        SymbolAnalysisContext context,
        DomainModel model,
        INamedTypeSymbol? requestHandler,
        INamedTypeSymbol? eventHandler,
        Effects effects)
    {
        var type = (INamedTypeSymbol)context.Symbol;
        if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct) || type.IsAbstract || type.IsStatic
            || Role(type, model, requestHandler, eventHandler) is not { } role)
        {
            return;
        }

        foreach (var constructor in type.InstanceConstructors)
        {
            foreach (var parameter in constructor.Parameters)
            {
                if (effects.Find(parameter.Type) is not { } effect || parameter.Locations.FirstOrDefault(location => location.IsInSource) is not { } location)
                    continue;

                var received = parameter.Type.ToDisplayString(DisplayFormat);
                var port = effect.ToDisplayString(DisplayFormat);
                var isSmtp = effects.IsSmtpClient(effect);
                var what = SymbolEqualityComparer.Default.Equals(parameter.Type, effect)
                    ? isSmtp ? ", an SMTP client that sends e-mails," : ", the port of an external effect,"
                    : isSmtp ? $", which holds '{port}', an SMTP client that sends e-mails," : $", which holds '{port}', the port of an external effect,";
                context.ReportDiagnostic(Diagnostic.Create(
                    Rule,
                    location,
                    role.Kind,
                    type.ToDisplayString(DisplayFormat),
                    role.Handled.ToDisplayString(DisplayFormat),
                    received,
                    what,
                    Fix(type, parameter, port, isSmtp, effects.Contract)));
            }
        }
    }

    // "command handler", "query handler" or "domain event handler", with the request or the event it handles, the first one
    // for a handler of several.
    private static (string Kind, ITypeSymbol Handled)? Role(INamedTypeSymbol type, DomainModel model, INamedTypeSymbol? requestHandler, INamedTypeSymbol? eventHandler)
    {
        if (requestHandler is not null)
        {
            foreach (var implementation in DomainModel.Implementations(type, requestHandler))
            {
                if (implementation.TypeArguments.Length == 0)
                    continue;

                var request = implementation.TypeArguments[0];
                if (IsKind(request, model.IsCommand, model.Contract(ContractKeys.Command)))
                    return ("command handler", request);
                if (IsKind(request, model.IsQuery, model.Contract(ContractKeys.Query)))
                    return ("query handler", request);
            }

            // A request that neither contract classifies, such as one whose command contract HS900 reports, is still a request.
            if (DomainModel.Implementations(type, requestHandler).FirstOrDefault() is { TypeArguments.Length: > 0 } any)
                return ("request handler", any.TypeArguments[0]);
        }

        if (eventHandler is not null && DomainModel.Implementations(type, eventHandler).FirstOrDefault() is { TypeArguments.Length: > 0 } handled)
            return ("domain event handler", handled.TypeArguments[0]);

        return null;
    }

    // A request of the kind, or a type parameter constrained to one: 'Handler<TCommand> where TCommand : ICommand<bool>'.
    private static bool IsKind(ITypeSymbol request, Func<ITypeSymbol?, bool> isKind, INamedTypeSymbol? contract) =>
        request is ITypeParameterSymbol parameter
            ? parameter.ConstraintTypes.Any(constraint => isKind(constraint) || SymbolEqualityComparer.Default.Equals(constraint.OriginalDefinition, contract))
            : isKind(request);

    private static string Fix(INamedTypeSymbol handler, IParameterSymbol parameter, string port, bool isSmtp, INamedTypeSymbol? contract)
    {
        var marker = contract?.ToDisplayString(DisplayFormat) ?? "IExternalEffect";
        var receives = isSmtp
            ? $"the port of the effect, such as 'IEmailSender : {marker}' in the public contract of the module, whose adapter uses '{port}'"
            : $"'{port}'";
        return $"remove '{parameter.Name}' from '{handler.ToDisplayString(DisplayFormat)}', have the aggregate raise a domain event that records the fact, "
            + $"and produce the effect in an after-commit handler of that event that receives {receives}, "
            + "generated by 'dotnet new hardslice-event --reaction <Module>/<Slice> --after-commit'";
    }

    // The ports of external effects that a parameter type holds: the type itself, a type argument or an array element, at any depth.
    private sealed class Effects(DomainModel model, INamedTypeSymbol? contract, INamedTypeSymbol? smtpClient)
    {
        public INamedTypeSymbol? Contract { get; } = contract;

        public ITypeSymbol? Find(ITypeSymbol type) => Find(type, depth: 0);

        public bool IsSmtpClient(ITypeSymbol type)
        {
            for (var current = type as INamedTypeSymbol; current is not null && smtpClient is not null; current = current.BaseType)
            {
                if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, smtpClient))
                    return true;
            }

            return false;
        }

        private ITypeSymbol? Find(ITypeSymbol type, int depth)
        {
            // Deep enough for Func<Lazy<IEnumerable<IEmailSender>>>: a deeper type is no port that a handler receives.
            if (depth > 8)
                return null;

            switch (type)
            {
                case IArrayTypeSymbol array:
                    return Find(array.ElementType, depth + 1);
                case INamedTypeSymbol named when named.TypeKind != TypeKind.Error:
                    if (IsSmtpClient(named) || model.IsExternalEffect(named) || (Contract is not null && SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, Contract)))
                        return named;

                    foreach (var argument in named.TypeArguments)
                    {
                        if (Find(argument, depth + 1) is { } held)
                            return held;
                    }

                    return null;
                default:
                    return null;
            }
        }
    }
}

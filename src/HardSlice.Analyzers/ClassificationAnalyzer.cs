using System.Collections.Immutable;
using HardSlice.Analyzers.Configuration;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace HardSlice.Analyzers;

// HS900 and HS902: the classification of types by their contracts is usable and covers every mapped entity.
// Not applied to test projects.
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ClassificationAnalyzer : DiagnosticAnalyzer
{
    public const string ConfigurationId = "HS900";
    public const string UnclassifiedEntityId = "HS902";

    private const string Category = "HardSlice.Configuration";

    // The contracts each rule classifies with. HS900 reports a problem only when an active rule needs one of its contracts.
    // A rule of another analyzer that reads the DomainModel adds its line here.
    private static readonly ImmutableArray<(string RuleId, ImmutableArray<string> Contracts)> ContractsByRule =
    [
        (SliceStructureAnalyzer.DiagnosticId, [ContractKeys.Command, ContractKeys.SystemCommand, ContractKeys.Query, ContractKeys.RequestHandler, ContractKeys.DomainEventHandler, ContractKeys.AfterCommitHandler]),
        (CommandResponseAnalyzer.DiagnosticId, [ContractKeys.Entity, ContractKeys.Command, ContractKeys.RequestHandler]),
        (QueryHandlerTrackingAnalyzer.DiagnosticId, [ContractKeys.Entity, ContractKeys.Query, ContractKeys.RequestHandler]),
        (EntityStateAnalyzer.DiagnosticId, [ContractKeys.Entity]),
        (AggregateReferenceAnalyzer.DiagnosticId, [ContractKeys.Entity, ContractKeys.AggregateRoot]),
        (SystemClockAnalyzer.DiagnosticId, [ContractKeys.Entity]),
        (ExternalEffectAnalyzer.DiagnosticId, [ContractKeys.RequestHandler, ContractKeys.DomainEventHandler, ContractKeys.ExternalEffect, HardSliceConfiguration.ExternalEffectsKey]),
        (UnclassifiedEntityId, [ContractKeys.Entity, ContractKeys.AggregateRoot])
    ];

    private static readonly DiagnosticDescriptor ConfigurationRule = new(
        ConfigurationId,
        title: "The HardSlice configuration is unusable",
        messageFormat: "{0}. The contracts of hardslice.json classify the types checked by {1}. Fix: {2}. Skill: fix-architecture-violation. Doc: 'docs/rules/HS900.md'.",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: RuleSheet.Uri(ConfigurationId),
        customTags: WellKnownDiagnosticTags.CompilationEnd);

    private static readonly DiagnosticDescriptor UnclassifiedEntityRule = new(
        UnclassifiedEntityId,
        title: "A domain type mapped as an EF Core entity implements no entity contract",
        messageFormat: "'{0}' is mapped as an EF Core entity by '{1}' but implements neither '{2}' nor '{3}'. "
            + "HardSlice classifies domain types only through these contracts. "
            + "Fix: implement {3} if '{0}' is the root of its aggregate, {2} otherwise, "
            + "or, if '{0}' is a value object, remove '{4}' or map it with ComplexProperty in its entity. "
            + "Skill: add-aggregate. Doc: 'docs/rules/HS902.md'.",
        Category,
        DiagnosticSeverity.Error,
        isEnabledByDefault: true,
        helpLinkUri: RuleSheet.Uri(UnclassifiedEntityId));

    private static readonly SymbolDisplayFormat DisplayFormat = new(
        typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypes,
        genericsOptions: SymbolDisplayGenericsOptions.IncludeTypeParameters,
        memberOptions: SymbolDisplayMemberOptions.IncludeContainingType);

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
        ImmutableArray.Create(ConfigurationRule, UnclassifiedEntityRule);

    public override void Initialize(AnalysisContext context)
    {
        // Generated code holds mappings too, such as a scaffolded DbContext.
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.Analyze | GeneratedCodeAnalysisFlags.ReportDiagnostics);
        context.EnableConcurrentExecution();
        context.RegisterCompilationStartAction(start =>
        {
            if (RuleActivation.IsTestProject(start.Options))
                return;

            var compilation = start.Compilation;
            var activeRules = ContractsByRule
                .Where(rule => RuleActivation.IsActive(compilation, rule.RuleId, start.CancellationToken))
                .ToImmutableArray();
            if (activeRules.IsEmpty)
                return;

            var model = DomainModel.For(compilation, start.Options, start.CancellationToken);
            // HS900 has no source location: the compiler filters it by the global options only, never by .editorconfig.
            if (RuleActivation.IsActive(compilation, ConfigurationId, start.CancellationToken))
                start.RegisterCompilationEndAction(end => ReportConfigurationProblems(end, model, activeRules));

            if (activeRules.Any(rule => rule.RuleId == UnclassifiedEntityId)
                && EntityFramework.Create(compilation) is { } entityFramework
                && model.Contract(ContractKeys.Entity) is { } entity
                && model.Contract(ContractKeys.AggregateRoot) is { } aggregateRoot)
            {
                var mapping = new EntityMapping(model, entityFramework, entity, aggregateRoot);
                start.RegisterSymbolAction(mapping.AnalyzeConfiguration, SymbolKind.NamedType);
                start.RegisterSymbolAction(mapping.AnalyzeDbSet, SymbolKind.Property);
                start.RegisterOperationAction(mapping.AnalyzeEntityCall, OperationKind.Invocation);
            }
        });
    }

    private static void ReportConfigurationProblems(
        CompilationAnalysisContext context,
        DomainModel model,
        ImmutableArray<(string RuleId, ImmutableArray<string> Contracts)> activeRules)
    {
        foreach (var problem in model.Problems)
        {
            var rules = activeRules
                .Where(rule => rule.Contracts.Any(problem.Keys.Contains))
                .Select(rule => rule.RuleId)
                .ToArray();
            if (rules.Length == 0)
                continue;

            context.ReportDiagnostic(Diagnostic.Create(
                ConfigurationRule,
                problem.Problem.Location,
                problem.Problem.Description,
                rules.Length == 1 ? rules[0] : $"{string.Join(", ", rules.Take(rules.Length - 1))} and {rules[rules.Length - 1]}",
                problem.Problem.Fix));
        }
    }

    // The EF Core types of the three mapping forms HS902 recognizes, when the compilation references EF Core.
    private sealed class EntityFramework(
        INamedTypeSymbol entityTypeConfiguration,
        INamedTypeSymbol dbContext,
        INamedTypeSymbol dbSet,
        INamedTypeSymbol modelBuilder)
    {
        public INamedTypeSymbol EntityTypeConfiguration { get; } = entityTypeConfiguration;

        public INamedTypeSymbol DbContext { get; } = dbContext;

        public INamedTypeSymbol DbSet { get; } = dbSet;

        public INamedTypeSymbol ModelBuilder { get; } = modelBuilder;

        public static EntityFramework? Create(Compilation compilation) =>
            compilation.GetTypeByMetadataName("Microsoft.EntityFrameworkCore.IEntityTypeConfiguration`1") is { } configuration
            && compilation.GetTypeByMetadataName("Microsoft.EntityFrameworkCore.DbContext") is { } dbContext
            && compilation.GetTypeByMetadataName("Microsoft.EntityFrameworkCore.DbSet`1") is { } dbSet
            && compilation.GetTypeByMetadataName("Microsoft.EntityFrameworkCore.ModelBuilder") is { } modelBuilder
                ? new EntityFramework(configuration, dbContext, dbSet, modelBuilder)
                : null;
    }

    // HS902: a type of the assembly that declares the entity contract, mapped as an entity, must implement it.
    // Owned and complex types are not entity mappings: their contract alone says whether they are entities.
    private sealed class EntityMapping(DomainModel model, EntityFramework entityFramework, INamedTypeSymbol entity, INamedTypeSymbol aggregateRoot)
    {
        // 'RoomConfiguration : IEntityTypeConfiguration<Room>', reported on the type that sets Room as the argument,
        // itself or through a generic base class, never again on the types derived from it.
        public void AnalyzeConfiguration(SymbolAnalysisContext context)
        {
            var type = (INamedTypeSymbol)context.Symbol;
            foreach (var mapped in MappedTypes(type).Except(MappedTypes(type.BaseType?.OriginalDefinition), SymbolEqualityComparer.Default))
            {
                var mappedBy = type.ToDisplayString(DisplayFormat);
                Check(context.ReportDiagnostic, (INamedTypeSymbol)mapped!, mappedBy, mappedBy, type.Locations.FirstOrDefault(location => location.IsInSource));
            }
        }

        // 'public DbSet<Room> Rooms { get; }' in a type derived from DbContext.
        public void AnalyzeDbSet(SymbolAnalysisContext context)
        {
            var property = (IPropertySymbol)context.Symbol;
            if (property.Type is INamedTypeSymbol set
                && SymbolEqualityComparer.Default.Equals(set.OriginalDefinition, entityFramework.DbSet)
                && set.TypeArguments[0] is INamedTypeSymbol mapped
                && DerivesFrom(property.ContainingType, entityFramework.DbContext))
            {
                var mappedBy = property.ToDisplayString(DisplayFormat);
                Check(context.ReportDiagnostic, mapped, mappedBy, mappedBy, property.Locations.FirstOrDefault(location => location.IsInSource));
            }
        }

        // 'modelBuilder.Entity<Room>()', with or without its build action.
        public void AnalyzeEntityCall(OperationAnalysisContext context)
        {
            var invocation = (IInvocationOperation)context.Operation;
            var method = invocation.TargetMethod;
            if (method is { Name: "Entity", TypeArguments.Length: 1 }
                && method.TypeArguments[0] is INamedTypeSymbol mapped
                && SymbolEqualityComparer.Default.Equals(method.ContainingType.OriginalDefinition, entityFramework.ModelBuilder))
            {
                var call = invocation.Syntax is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax memberAccess }
                    ? memberAccess.Name
                    : invocation.Syntax;

                // The call is the mapping to remove, never the whole method that holds it, such as OnModelCreating.
                Check(context.ReportDiagnostic, mapped, context.ContainingSymbol.ToDisplayString(DisplayFormat), call.ToString(), call.GetLocation());
            }
        }

        private IEnumerable<ITypeSymbol> MappedTypes(INamedTypeSymbol? type) =>
            type is null
                ? []
                : type.AllInterfaces
                    .Where(@interface => SymbolEqualityComparer.Default.Equals(@interface.OriginalDefinition, entityFramework.EntityTypeConfiguration))
                    .Select(@interface => @interface.TypeArguments[0])
                    .Where(argument => argument is INamedTypeSymbol);

        // <mappedBy> names the type or member that maps the type, <mapping> what a value object removes: the configuration, the DbSet
        // or the call to Entity<T>.
        private void Check(Action<Diagnostic> report, INamedTypeSymbol mapped, string mappedBy, string mapping, Location? location)
        {
            var definition = mapped.OriginalDefinition;
            if (!SymbolEqualityComparer.Default.Equals(definition.ContainingAssembly, entity.ContainingAssembly)
                || definition.TypeKind == TypeKind.Error
                || model.IsEntity(definition))
            {
                return;
            }

            report(Diagnostic.Create(
                UnclassifiedEntityRule,
                location ?? Location.None,
                definition.ToDisplayString(DisplayFormat),
                mappedBy,
                entity.ToDisplayString(DisplayFormat),
                aggregateRoot.ToDisplayString(DisplayFormat),
                mapping));
        }

        private static bool DerivesFrom(INamedTypeSymbol? type, INamedTypeSymbol baseType)
        {
            for (var current = type?.BaseType; current is not null; current = current.BaseType)
            {
                if (SymbolEqualityComparer.Default.Equals(current.OriginalDefinition, baseType))
                    return true;
            }

            return false;
        }
    }
}

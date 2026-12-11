#if (ResultTakesFilters)
using FluentValidation;
#endif
#if ((ResultIsSingle && !ReadsSingleton) || ResultIsSummary)
using Microsoft.AspNetCore.Http.HttpResults;
#endif
#if (!ResultIsComputed)
using Microsoft.EntityFrameworkCore;
// --aggregate names a type of this namespace: an unknown aggregate does not compile here.
using MyApp.Domain.ModuleName;
#endif
#if (RequireIsConstant)
using MyApp.Shared.Http;
#endif
using MyApp.Shared.Messaging;
#if (!ResultIsComputed)
using MyApp.Shared.Persistence;
#endif

namespace MyApp.Features.ModuleName.QueryName;

#if (ReadsSingleton)
// Reads the one AggregateName of the application, a singleton, without identifier: until its first save, the values by default
// of ResultDtoName, never a 404.
public sealed record QueryNameQuery : IQuery<ResultDtoName>;
#elif (ReadsById)
// Reads one AggregateName by its identifier: an unknown one is a null response, answered with 404.
public sealed record QueryNameQuery(Guid Id) : IQuery<ResultDtoName?>;
#elif (ReadsByKey)
// Reads one AggregateName by the keys of its route: an unknown one is a null response, answered with 404.
FilterComments
public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<ResultDtoName?>;
#elif (ResultIsPage && ParametersIsGiven)
// Reads one page of the AggregateName that its filters select, QueryNameHandler.PageSize at most. Add the other filters of the use
// case, each with its rule.
FilterComments
public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<ResultPageName>;
#elif (ResultIsPage)
// Reads one page of every AggregateName, QueryNameHandler.PageSize at most. Add the filters of the use case, each with its rule.
FilterComments
public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<ResultPageName>;
#elif (ResultIsFiltered)
// Reads the AggregateName that its filters select. Add the other filters of the use case, each with its rule.
FilterComments
public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<IReadOnlyList<ResultDtoName>>;
#elif (ResultIsSummary)
// Computes one ResultDtoName on the AggregateName that its filters select: none selected is a null response, answered with 404.
// Add the other filters of the use case, each with its rule.
FilterComments
public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<ResultDtoName?>;
#elif (ResultIsComputedMany && ResultTakesFilters)
// Computes the list of the ResultDtoName from its filters, without stored aggregate. Add the other filters of the use case, each with
// its rule.
FilterComments
public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<IReadOnlyList<ResultDtoName>>;
#elif (ResultIsComputedMany)
// Computes the list of the ResultDtoName, without stored aggregate. Add the parameters of the use case, such as a filter, and their
// validator.
public sealed record QueryNameQuery : IQuery<IReadOnlyList<ResultDtoName>>;
#elif (ResultIsComputed && ResultTakesFilters)
// Computes one ResultDtoName from its filters, without stored aggregate. Add the other filters of the use case, each with its rule.
FilterComments
public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<ResultDtoName>;
#elif (ResultIsComputed)
// Computes one ResultDtoName, without stored aggregate. Add the parameters of the use case, such as a filter, and their validator.
public sealed record QueryNameQuery : IQuery<ResultDtoName>;
#else
// Reads every AggregateName. Add the parameters of the use case, such as a filter, and their validator if any.
public sealed record QueryNameQuery : IQuery<IReadOnlyList<ResultDtoName>>;
#endif

#if (ResultIsSummary)
// Values only: never an entity, not even in a property. Replace Count with the values the use case computes, such as the count of
// each state.
public sealed record ResultDtoName(int Count);
#elif (ResultIsPage)
// One page of the list: Items in a stable order, Total, the count of every AggregateName that the filters select, Page, its number
// from 1, and PageSize, the most items of a page. Values only: never an entity, not even in a property.
public sealed record ResultPageName(IReadOnlyList<ResultDtoName> Items, int Total, int Page, int PageSize);

// One element of the page. Values only: never an entity, not even in a property. Add the values the use case reads.
public sealed record ResultDtoName(Guid Id);
#elif (ResultIsComputedMany)
// One element of the list. Values only: never an entity, not even in a property. Replace Value with the values the use case computes
// for each element, such as the code, the name and the amount of each source.
public sealed record ResultDtoName(decimal Value);
#elif (ResultIsComputed)
// Values only: never an entity, not even in a property. Replace Value with the values the use case computes, such as the amount of
// each line and its total.
public sealed record ResultDtoName(decimal Value);
#elif (ReadsSingleton)
// Values only: never an entity, not even in a property. Saved is false for the values by default, before the first save of
// AggregateName. Add the values the use case reads.
public sealed record ResultDtoName(bool Saved);
#else
// Values only: never an entity, not even in a property. Add the values the use case reads.
public sealed record ResultDtoName(Guid Id);
#endif
#if (ResultTakesFilters)

// Checks the shape of the filters only, before the handler runs: business rules stay in the domain.
internal sealed class QueryNameValidator : AbstractValidator<QueryNameQuery>
{
#if (HasOptionalFilters)
    // An optional filter has no rule of presence: each rule of its value runs only when it is given, under
    // .When(query => query.FirstOptionalFilterName is not null, ApplyConditionTo.CurrentValidator).
#endif
#if (HasFilterRules || ResultIsPage)
    public QueryNameValidator()
    {
#if (HasFilterRules)
        ParameterRules
#endif
#if (ResultIsPage)
        // The first item of a page past int.MaxValue could not be skipped.
        RuleFor(query => query.Page).InclusiveBetween(1, int.MaxValue / QueryNameHandler.PageSize).When(query => query.Page is not null, ApplyConditionTo.CurrentValidator);
#endif
    }
#endif
}
#endif

#if (ResultIsComputedMany)
// Computes the list of the DTOs from the services of module ModuleName that it receives by its constructor, such as a store that the
// module builds when the application starts (AddSingletonBuiltAtStart) or TimeProvider, and from the value objects of the domain: it
// reads no database, never saves, and runs outside any transaction.
internal sealed class QueryNameHandler : IRequestHandler<QueryNameQuery, IReadOnlyList<ResultDtoName>>
{
    public Task<IReadOnlyList<ResultDtoName>> Handle(QueryNameQuery query, CancellationToken cancellationToken) =>
        throw new NotImplementedException(
            "TODO(hardslice): receive by the constructor of QueryNameHandler the services of module ModuleName that the use case reads, "
            + "then compute each ResultDtoName of the list, in the order of the use case, with the value objects and the services of the domain.");
}
#elif (ResultIsComputed)
// Computes the DTO from the services of module ModuleName that it receives by its constructor, such as a store that the module
// builds when the application starts (AddSingletonBuiltAtStart) or TimeProvider, and from the value objects of the domain: it reads
// no database, never saves, and runs outside any transaction.
internal sealed class QueryNameHandler : IRequestHandler<QueryNameQuery, ResultDtoName>
{
    public Task<ResultDtoName> Handle(QueryNameQuery query, CancellationToken cancellationToken) =>
        throw new NotImplementedException(
            "TODO(hardslice): receive by the constructor of QueryNameHandler the services of module ModuleName that the use case reads, "
            + "then compute ResultDtoName with the value objects and the services of the domain.");
}
#else
// Reads a projection without tracking: a query never loads the aggregate, never saves, and runs outside any transaction.
#endif
#if (ResultIsComputed)
#elif (ReadsByKey)
// The keys name one AggregateName at most: a unique index of its mapping holds them, so that SingleOrDefaultAsync never finds two.
internal sealed class QueryNameHandler(AppDbContext db) : IRequestHandler<QueryNameQuery, ResultDtoName?>
{
    public Task<ResultDtoName?> Handle(QueryNameQuery query, CancellationToken cancellationToken) =>
        db.Set<AggregateName>()
            .AsNoTracking()
            // TODO(hardslice): keep the AggregateName that the keys of the query name, such as .Where(aggregate => aggregate.FirstFilterName == query.FirstFilterName), and give its mapping the unique index of those keys.
            .Select(aggregate => new ResultDtoName(aggregate.Id.Value))
            .SingleOrDefaultAsync(cancellationToken);
}
#elif (ReadsSingleton)
// AggregateName has one row, under AggregateName.SingletonId, from its first save on: before, the query answers Default.
internal sealed class QueryNameHandler(AppDbContext db) : IRequestHandler<QueryNameQuery, ResultDtoName>
{
    // The values by default, until the first save of AggregateName: give each value of ResultDtoName its default.
    private static readonly ResultDtoName Default = new(Saved: false);

    public async Task<ResultDtoName> Handle(QueryNameQuery query, CancellationToken cancellationToken) =>
        await db.Set<AggregateName>()
            .AsNoTracking()
            .Where(aggregate => aggregate.Id == AggregateName.SingletonId)
            .Select(aggregate => new ResultDtoName(true))
            .SingleOrDefaultAsync(cancellationToken)
        ?? Default;
}
#elif (ResultIsSingle)
internal sealed class QueryNameHandler(AppDbContext db) : IRequestHandler<QueryNameQuery, ResultDtoName?>
{
    public Task<ResultDtoName?> Handle(QueryNameQuery query, CancellationToken cancellationToken)
    {
        var id = new AggregateNameId(query.Id);
        return db.Set<AggregateName>()
            .AsNoTracking()
            .Where(aggregate => aggregate.Id == id)
            .Select(aggregate => new ResultDtoName(aggregate.Id.Value))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
#elif (ResultIsSummary)
// PostgreSQL computes the values in one query: GroupBy on a constant puts every selected AggregateName in one group, and Select
// projects it, such as group.Count(aggregate => aggregate.State == State.Done) for count(*) FILTER (WHERE ...). No group, so no
// row, when the filters select none: SingleOrDefaultAsync returns null. Never load the rows to count them in memory.
internal sealed class QueryNameHandler(AppDbContext db) : IRequestHandler<QueryNameQuery, ResultDtoName?>
{
    public Task<ResultDtoName?> Handle(QueryNameQuery query, CancellationToken cancellationToken) =>
        db.Set<AggregateName>()
            .AsNoTracking()
            // TODO(hardslice): keep the AggregateName that the filters of the query select, such as .Where(aggregate => aggregate.FirstFilterName == query.FirstFilterName), then compute each value of ResultDtoName on the group in Select.
            .GroupBy(aggregate => 1)
            .Select(group => new ResultDtoName(group.Count()))
            .SingleOrDefaultAsync(cancellationToken);
}
#elif (ResultIsPage)
// Counts every AggregateName that the filters select, then reads the page that the query asks, the first by default. The order ends
// with the identifier, so that each AggregateName is on one page only: order by the use case first, such as
// .OrderByDescending(aggregate => aggregate.CreatedAt).ThenBy(aggregate => aggregate.Id).
internal sealed class QueryNameHandler(AppDbContext db) : IRequestHandler<QueryNameQuery, ResultPageName>
{
    // The most items of a page: a request chooses its page, never its size.
    internal const int PageSize = 20;

    public async Task<ResultPageName> Handle(QueryNameQuery query, CancellationToken cancellationToken)
    {
        var page = query.Page ?? 1;
        var selected = db.Set<AggregateName>()
            .AsNoTracking();
#if (HasRequiredFilters && HasOptionalParameters)
        // TODO(hardslice): keep the AggregateName that the filters of the query select, such as selected = selected.Where(aggregate => aggregate.FirstFilterName == query.FirstFilterName), and apply an optional filter only when it is given, such as if (query.FirstOptionalFilterName is not null) selected = selected.Where(...).
#elif (HasRequiredFilters)
        // TODO(hardslice): keep the AggregateName that the filters of the query select, such as selected = selected.Where(aggregate => aggregate.FirstFilterName == query.FirstFilterName).
#elif (HasOptionalParameters)
        // TODO(hardslice): apply each filter of the query only when it is given, such as if (query.FirstOptionalFilterName is not null) selected = selected.Where(aggregate => aggregate.FirstOptionalFilterName == query.FirstOptionalFilterName).
#endif
        var total = await selected.CountAsync(cancellationToken);
        var items = await selected
            .OrderBy(aggregate => aggregate.Id)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(aggregate => new ResultDtoName(aggregate.Id.Value))
            .ToListAsync(cancellationToken);
        return new ResultPageName(items, total, page, PageSize);
    }
}
#else
internal sealed class QueryNameHandler(AppDbContext db) : IRequestHandler<QueryNameQuery, IReadOnlyList<ResultDtoName>>
{
    public async Task<IReadOnlyList<ResultDtoName>> Handle(QueryNameQuery query, CancellationToken cancellationToken) =>
        await db.Set<AggregateName>()
            .AsNoTracking()
#if (ResultIsFiltered && HasOptionalFilters)
            // TODO(hardslice): keep the AggregateName that the filters of the query select, such as .Where(aggregate => aggregate.FirstFilterName == query.FirstFilterName), an optional filter only when it is given, such as .Where(aggregate => query.FirstOptionalFilterName == null || aggregate.FirstOptionalFilterName == query.FirstOptionalFilterName), and join the other aggregates the use case reads, each with AsNoTracking().
#elif (ResultIsFiltered)
            // TODO(hardslice): keep the AggregateName that the filters of the query select, such as .Where(aggregate => aggregate.FirstFilterName == query.FirstFilterName), and join the other aggregates the use case reads, each with AsNoTracking().
#endif
            .OrderBy(aggregate => aggregate.Id)
            .Select(aggregate => new ResultDtoName(aggregate.Id.Value))
            .ToListAsync(cancellationToken);
}
#endif

internal static class QueryNameEndpoint
{
#if (HasRouteFilters && HasQueryStringFilters)
    // [AsParameters] binds route-filter-bindings of the route,
    // and each other parameter of the query from the query string, such as ?query-string-example.
#elif (HasRouteFilters)
    // [AsParameters] binds route-filter-bindings of the route,
    // and each other parameter of the query from the query string.
#elif (ResultTakesFilters)
    // [AsParameters] binds each parameter of the query from the query string, such as ?query-string-example.
#endif
#if (ResultTakesFilters)
    // QueryNameValidator answers 400 before the handler, through the pipeline: ProducesValidationProblem() declares it in the OpenAPI
    // document, since the delegate never returns it.
#endif
#if (RequireIsGiven)
    // The policy AuthorizationPolicyName answers 401 or 403 before the delegate runs: those responses are not in its signature (HS015),
    // and an integration test asserts the 401.
#endif
    public static void Map(RouteGroupBuilder group) =>
#if (RequireIsGiven && ReadsById)
        group.MapGet("/query-id-route", async Task<Results<Ok<ResultDtoName>, NotFound>> (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new QueryNameQuery(id), cancellationToken) is { } dto ? TypedResults.Ok(dto) : TypedResults.NotFound())
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (RequireIsGiven && (ResultIsSummary || ReadsByKey))
        group.MapGet("/query-route", async Task<Results<Ok<ResultDtoName>, NotFound>> ([AsParameters] QueryNameQuery query, IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(query, cancellationToken) is { } dto ? TypedResults.Ok(dto) : TypedResults.NotFound())
            .ProducesValidationProblem()
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (RequireIsGiven && EndpointTakesQuery)
        group.MapGet("/query-route", async ([AsParameters] QueryNameQuery query, IMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(query, cancellationToken)))
            .ProducesValidationProblem()
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (RequireIsGiven)
        group.MapGet("/query-route", async (IMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(new QueryNameQuery(), cancellationToken)))
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (ReadsById)
        group.MapGet("/query-id-route", async Task<Results<Ok<ResultDtoName>, NotFound>> (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
            await mediator.Send(new QueryNameQuery(id), cancellationToken) is { } dto ? TypedResults.Ok(dto) : TypedResults.NotFound());
#elif (ResultIsSummary || ReadsByKey)
        group.MapGet("/query-route", async Task<Results<Ok<ResultDtoName>, NotFound>> ([AsParameters] QueryNameQuery query, IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(query, cancellationToken) is { } dto ? TypedResults.Ok(dto) : TypedResults.NotFound())
            .ProducesValidationProblem();
#elif (EndpointTakesQuery)
        group.MapGet("/query-route", async ([AsParameters] QueryNameQuery query, IMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(query, cancellationToken)))
            .ProducesValidationProblem();
#else
        group.MapGet("/query-route", async (IMediator mediator, CancellationToken cancellationToken) =>
            TypedResults.Ok(await mediator.Send(new QueryNameQuery(), cancellationToken)));
#endif
}

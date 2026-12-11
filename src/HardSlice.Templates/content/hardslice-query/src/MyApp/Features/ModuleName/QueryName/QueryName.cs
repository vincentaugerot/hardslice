#if (CanIsGiven)
using System.Security.Claims;
#endif
#if (ResultTakesFilters)
using FluentValidation;
#endif
#if (CanIsGiven)
using Microsoft.AspNetCore.Authorization;
#endif
#if ((ResultIsSingle && !ReadsSingleton) || ResultIsSummary || ResultIsFile || ComputedNotFound)
using Microsoft.AspNetCore.Http.HttpResults;
#endif
#if (CanIsGiven)
using Microsoft.AspNetCore.Mvc;
#endif
#if (!ResultIsComputed)
using Microsoft.EntityFrameworkCore;
#endif
#if (ResultIsFile)
using Microsoft.Net.Http.Headers;
#endif
#if (!ResultIsComputed)
// --aggregate names a type of this namespace: an unknown aggregate does not compile here.
using MyApp.Domain.OwnerOfAggregate;
#endif
#if (RequireIsConstant || CanIsConstant)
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
#elif (ResultIsFile)
// Reads the file of one AggregateName by its identifier: an unknown one is a null response, answered with 404.
public sealed record QueryNameQuery(Guid Id) : IQuery<ResultDtoName?>;
#elif (ResultIsStream && ResultTakesFilters)
// Gives the endpoint the writing of the file of the AggregateName that its filters select, which it streams once the response starts.
// Add the other filters of the use case, each with its rule.
FilterComments
public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<FileStreamDto>;
#elif (ResultIsStream)
// Gives the endpoint the writing of the file of every AggregateName, which it streams once the response starts. Add the filters of
// the use case, such as a period, each with its rule.
public sealed record QueryNameQuery : IQuery<FileStreamDto>;
#elif (ReadsBody && ComputedNotFound)
// Computes one ResultDtoName from the parameters of its body, without stored aggregate and without writing anything: a request
// sends it with POST, its parameters being too large for an address, such as a text to preview. A null response, when nothing
// matches them, is answered with 404. Add the other parameters of the use case, each with its rule.
BodyFilterComments
public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<ResultDtoName?>;
#elif (ReadsBody)
// Computes one ResultDtoName from the parameters of its body, without stored aggregate and without writing anything: a request
// sends it with POST, its parameters being too large for an address, such as a text to preview. Add the other parameters of the use
// case, each with its rule.
BodyFilterComments
public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<ResultDtoName>;
#elif (ResultIsComputedMany && ResultTakesFilters)
// Computes the list of the ResultDtoName from its filters, without stored aggregate. Add the other filters of the use case, each with
// its rule.
FilterComments
public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<IReadOnlyList<ResultDtoName>>;
#elif (ResultIsComputedMany)
// Computes the list of the ResultDtoName, without stored aggregate. Add the parameters of the use case, such as a filter, and their
// validator.
public sealed record QueryNameQuery : IQuery<IReadOnlyList<ResultDtoName>>;
#elif (ComputedNotFound && ResultTakesFilters)
// Computes one ResultDtoName from its filters, without stored aggregate: a null response, when nothing matches them, is answered
// with 404. Add the other filters of the use case, each with its rule.
FilterComments
public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<ResultDtoName?>;
#elif (ResultIsComputed && ResultTakesFilters)
// Computes one ResultDtoName from its filters, without stored aggregate. Add the other filters of the use case, each with its rule.
FilterComments
public sealed record QueryNameQuery(ParameterDeclarations) : IQuery<ResultDtoName>;
#elif (ComputedNotFound)
// Computes one ResultDtoName, without stored aggregate: a null response, when there is nothing to compute, is answered with 404. Add
// the parameters of the use case, such as a filter, and their validator.
public sealed record QueryNameQuery : IQuery<ResultDtoName?>;
#elif (ResultIsComputed)
// Computes one ResultDtoName, without stored aggregate. Add the parameters of the use case, such as a filter, and their validator.
public sealed record QueryNameQuery : IQuery<ResultDtoName>;
#else
// Reads every AggregateName. Add the parameters of the use case, such as a filter, and their validator if any.
public sealed record QueryNameQuery : IQuery<IReadOnlyList<ResultDtoName>>;
#endif
#if (!ResultIsStream)

#endif
#if (ResultIsSummary)
// Values only: never an entity, not even in a property. Replace Count with the values the use case computes, such as the count of
// each state.
public sealed record ResultDtoName(int Count)CanDtoMembers
#elif (ResultIsPage)
// One page of the list: Items in a stable order, Total, the count of every AggregateName that the filters select, Page, its number
// from 1, and PageSize, the most items of a page. Values only: never an entity, not even in a property.
public sealed record ResultPageName(IReadOnlyList<ResultDtoName> Items, int Total, int Page, int PageSize)CanPageMembers

// One element of the page. Values only: never an entity, not even in a property. Add the values the use case reads.
public sealed record ResultDtoName(Guid Id);
#elif (ResultIsFile)
// The file of one AggregateName: Tag, which changes whenever its content changes, such as a hash or a version of the content,
// ContentType, such as image/png, and Content, which the endpoint reads as it writes the response, then disposes. Values only: never
// an entity, not even in a property.
public sealed record ResultDtoName(string Tag, string ContentType, Stream Content);
#elif (ResultIsStream)
#elif (ResultIsComputedMany)
// One element of the list. Values only: never an entity, not even in a property. Replace Value with the values the use case computes
// for each element, such as the code, the name and the amount of each source.
public sealed record ResultDtoName(decimal Value);
#elif (ResultIsComputed)
// Values only: never an entity, not even in a property. Replace Value with the values the use case computes, such as the amount of
// each line and its total.
public sealed record ResultDtoName(decimal Value)CanDtoMembers
#elif (ReadsSingleton)
// Values only: never an entity, not even in a property. Saved is false for the values by default, before the first save of
// AggregateName. Add the values the use case reads.
public sealed record ResultDtoName(bool Saved)CanDtoMembers
#else
// Values only: never an entity, not even in a property. Add the values the use case reads.
public sealed record ResultDtoName(Guid Id)CanDtoMembers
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
#elif (ComputedNotFound)
// Computes the DTO from the services of module ModuleName that it receives by its constructor, such as a store that the module
// builds when the application starts (AddSingletonBuiltAtStart) or TimeProvider, and from the value objects of the domain: it reads
// no database, never saves, and runs outside any transaction. It returns null when there is nothing to compute, such as an unknown
// kind of document, which the endpoint answers with 404.
internal sealed class QueryNameHandler : IRequestHandler<QueryNameQuery, ResultDtoName?>
{
    public Task<ResultDtoName?> Handle(QueryNameQuery query, CancellationToken cancellationToken) =>
        throw new NotImplementedException(
            "TODO(hardslice): receive by the constructor of QueryNameHandler the services of module ModuleName that the use case reads, "
            + "then compute ResultDtoName with the value objects and the services of the domain, or return null when there is nothing to compute.");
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
#elif (ResultIsStream)
// Reads nothing itself: it gives the endpoint the function that writes the file, which reads the rows of AggregateName without
// tracking as it writes them, once the response starts, after the pipeline. The rows never sit whole in memory, and the function
// runs in the scope of the request, on the context that the handler received, outside any transaction, as a query reads (HS006).
#else
// Reads a projection without tracking: a query never loads the aggregate, never saves, and runs outside any transaction.
#endif
#if (ResultIsComputed)
#elif (ResultIsFile)
// Reads the tag, the content type and the content of the file in one projection. A file kept outside the database, such as in a
// store of blobs, keeps its key and its tag in the row: the handler opens its stream there, and the endpoint reads it.
internal sealed class QueryNameHandler(AppDbContext db) : IRequestHandler<QueryNameQuery, ResultDtoName?>
{
    public async Task<ResultDtoName?> Handle(QueryNameQuery query, CancellationToken cancellationToken)
    {
        var id = new AggregateNameId(query.Id);
        var file = await db.Set<AggregateName>()
            .AsNoTracking()
            .Where(aggregate => aggregate.Id == id)
            // TODO(hardslice): project the tag, the content type and the content of the file of AggregateName, such as new { Tag = aggregate.ContentHash, aggregate.ContentType, aggregate.Content }.
            .Select(aggregate => new { Tag = aggregate.Id.Value.ToString("N"), ContentType = "application/octet-stream", Content = Array.Empty<byte>() })
            .SingleOrDefaultAsync(cancellationToken);
        return file is null ? null : new ResultDtoName(file.Tag, file.ContentType, new MemoryStream(file.Content, writable: false));
    }
}
#elif (ResultIsStream)
internal sealed class QueryNameHandler(AppDbContext db) : IRequestHandler<QueryNameQuery, FileStreamDto>
{
    public Task<FileStreamDto> Handle(QueryNameQuery query, CancellationToken cancellationToken) =>
        Task.FromResult(new FileStreamDto("query-file-name.csv", "text/csv", async (output, writeCancellation) =>
        {
            await using var writer = new StreamWriter(output, leaveOpen: true);
            var rows = db.Set<AggregateName>()
                .AsNoTracking()
#if (ResultTakesFilters)
                // TODO(hardslice): keep the AggregateName that the filters of the query select, such as .Where(aggregate => aggregate.FirstFilterName == query.FirstFilterName), then project the values of each line of the file instead of its identifier.
#else
                // TODO(hardslice): project the values of each line of the file instead of the identifier of AggregateName, in the order of the use case.
#endif
                .OrderBy(aggregate => aggregate.Id)
                .Select(aggregate => aggregate.Id.Value)
                .AsAsyncEnumerable();
            await foreach (var row in rows.WithCancellation(writeCancellation))
                await writer.WriteLineAsync(row.ToString());
        }));
}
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
#if (ReadsBody)
    // The query is bound from the JSON body of the request, sent with POST: the query writes nothing, and runs outside any
    // transaction as every query does.
#elif (HasRouteFilters && HasQueryStringFilters)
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
#if (ResultIsFile)
    // The tag of the file is its ETag: TypedResults.Stream answers 304, without content, to a request whose If-None-Match holds it,
    // and disposes the content either way. no-cache lets a client keep the file, provided that it asks again with its tag. Produces
    // gives the OpenAPI document the content type of the file, which the delegate does not declare, typed Stream so that the document
    // gives it a content: name each type that the use case serves, such as image/png.
#elif (ResultIsStream)
    // The endpoint writes the file once the response starts, after the pipeline, through the function that the handler returned: the
    // rows are read as they are written, in the scope of the request. Produces gives the OpenAPI document the content type of the file,
    // which the delegate does not declare, typed Stream so that the document gives it a content.
#endif
#if (CanIsGiven)
    // CanPropertyName says whether the client satisfies the policy CanPolicyName, which IAuthorizationService decides here, where the
    // client is known: the handler leaves it false. [FromServices] binds the service, so that an application without authorization
    // fails on this endpoint alone.
#endif
    public static void Map(RouteGroupBuilder group) =>
#if (ResultIsFile && RequireIsGiven)
        group.MapGet("/query-id-route", async Task<Results<FileStreamHttpResult, NotFound>> (Guid id, HttpResponse response, IMediator mediator, CancellationToken cancellationToken) =>
            {
                if (await mediator.Send(new QueryNameQuery(id), cancellationToken) is not { } file)
                    return TypedResults.NotFound();
                response.Headers.CacheControl = "no-cache";
                return TypedResults.Stream(file.Content, file.ContentType, entityTag: new EntityTagHeaderValue($"\"{file.Tag}\""));
            })
            .Produces(StatusCodes.Status200OK, typeof(Stream), "application/octet-stream")
            .Produces(StatusCodes.Status304NotModified)
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (ResultIsFile)
        group.MapGet("/query-id-route", async Task<Results<FileStreamHttpResult, NotFound>> (Guid id, HttpResponse response, IMediator mediator, CancellationToken cancellationToken) =>
            {
                if (await mediator.Send(new QueryNameQuery(id), cancellationToken) is not { } file)
                    return TypedResults.NotFound();
                response.Headers.CacheControl = "no-cache";
                return TypedResults.Stream(file.Content, file.ContentType, entityTag: new EntityTagHeaderValue($"\"{file.Tag}\""));
            })
            .Produces(StatusCodes.Status200OK, typeof(Stream), "application/octet-stream")
            .Produces(StatusCodes.Status304NotModified);
#elif (ResultIsStream && ResultTakesFilters && RequireIsGiven)
        group.MapGet("/query-route", async ([AsParameters] QueryNameQuery query, IMediator mediator, CancellationToken cancellationToken) =>
            {
                var file = await mediator.Send(query, cancellationToken);
                return TypedResults.Stream(output => file.WriteAsync(output, cancellationToken), file.ContentType, file.FileName);
            })
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status200OK, typeof(Stream), "text/csv")
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (ResultIsStream && ResultTakesFilters)
        group.MapGet("/query-route", async ([AsParameters] QueryNameQuery query, IMediator mediator, CancellationToken cancellationToken) =>
            {
                var file = await mediator.Send(query, cancellationToken);
                return TypedResults.Stream(output => file.WriteAsync(output, cancellationToken), file.ContentType, file.FileName);
            })
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status200OK, typeof(Stream), "text/csv");
#elif (ResultIsStream && RequireIsGiven)
        group.MapGet("/query-route", async (IMediator mediator, CancellationToken cancellationToken) =>
            {
                var file = await mediator.Send(new QueryNameQuery(), cancellationToken);
                return TypedResults.Stream(output => file.WriteAsync(output, cancellationToken), file.ContentType, file.FileName);
            })
            .Produces(StatusCodes.Status200OK, typeof(Stream), "text/csv")
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (ResultIsStream)
        group.MapGet("/query-route", async (IMediator mediator, CancellationToken cancellationToken) =>
            {
                var file = await mediator.Send(new QueryNameQuery(), cancellationToken);
                return TypedResults.Stream(output => file.WriteAsync(output, cancellationToken), file.ContentType, file.FileName);
            })
            .Produces(StatusCodes.Status200OK, typeof(Stream), "text/csv");
#elif (ReadsBody && ComputedNotFound && RequireIsGiven)
        group.MapPost("/query-route", async Task<Results<Ok<ResultDtoName>, NotFound>> (QueryNameQuery query, CanParametersIMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(query, cancellationToken) is { } dto ? TypedResults.Ok(dtoCanWith) : TypedResults.NotFound())
            .ProducesValidationProblem()
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (ReadsBody && ComputedNotFound)
        group.MapPost("/query-route", async Task<Results<Ok<ResultDtoName>, NotFound>> (QueryNameQuery query, CanParametersIMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(query, cancellationToken) is { } dto ? TypedResults.Ok(dtoCanWith) : TypedResults.NotFound())
            .ProducesValidationProblem();
#elif (ReadsBody && RequireIsGiven)
        group.MapPost("/query-route", async (QueryNameQuery query, CanParametersIMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(query, cancellationToken)CanWith))
            .ProducesValidationProblem()
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (ReadsBody)
        group.MapPost("/query-route", async (QueryNameQuery query, CanParametersIMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(query, cancellationToken)CanWith))
            .ProducesValidationProblem();
#elif (ComputedNotFound && ResultTakesFilters && RequireIsGiven)
        group.MapGet("/query-route", async Task<Results<Ok<ResultDtoName>, NotFound>> ([AsParameters] QueryNameQuery query, CanParametersIMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(query, cancellationToken) is { } dto ? TypedResults.Ok(dtoCanWith) : TypedResults.NotFound())
            .ProducesValidationProblem()
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (ComputedNotFound && ResultTakesFilters)
        group.MapGet("/query-route", async Task<Results<Ok<ResultDtoName>, NotFound>> ([AsParameters] QueryNameQuery query, CanParametersIMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(query, cancellationToken) is { } dto ? TypedResults.Ok(dtoCanWith) : TypedResults.NotFound())
            .ProducesValidationProblem();
#elif (ComputedNotFound && RequireIsGiven)
        group.MapGet("/query-route", async Task<Results<Ok<ResultDtoName>, NotFound>> (CanParametersIMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new QueryNameQuery(), cancellationToken) is { } dto ? TypedResults.Ok(dtoCanWith) : TypedResults.NotFound())
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (ComputedNotFound)
        group.MapGet("/query-route", async Task<Results<Ok<ResultDtoName>, NotFound>> (CanParametersIMediator mediator, CancellationToken cancellationToken) =>
            await mediator.Send(new QueryNameQuery(), cancellationToken) is { } dto ? TypedResults.Ok(dtoCanWith) : TypedResults.NotFound());
#elif (RequireIsGiven && ReadsById)
        group.MapGet("/query-id-route", async Task<Results<Ok<ResultDtoName>, NotFound>> (Guid id, CanParametersIMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new QueryNameQuery(id), cancellationToken) is { } dto ? TypedResults.Ok(dtoCanWith) : TypedResults.NotFound())
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (RequireIsGiven && (ResultIsSummary || ReadsByKey))
        group.MapGet("/query-route", async Task<Results<Ok<ResultDtoName>, NotFound>> ([AsParameters] QueryNameQuery query, CanParametersIMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(query, cancellationToken) is { } dto ? TypedResults.Ok(dtoCanWith) : TypedResults.NotFound())
            .ProducesValidationProblem()
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (RequireIsGiven && EndpointTakesQuery)
        group.MapGet("/query-route", async ([AsParameters] QueryNameQuery query, CanParametersIMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(query, cancellationToken)CanWith))
            .ProducesValidationProblem()
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (RequireIsGiven)
        group.MapGet("/query-route", async (CanParametersIMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(new QueryNameQuery(), cancellationToken)CanWith))
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (ReadsById)
        group.MapGet("/query-id-route", async Task<Results<Ok<ResultDtoName>, NotFound>> (Guid id, CanParametersIMediator mediator, CancellationToken cancellationToken) =>
            await mediator.Send(new QueryNameQuery(id), cancellationToken) is { } dto ? TypedResults.Ok(dtoCanWith) : TypedResults.NotFound());
#elif (ResultIsSummary || ReadsByKey)
        group.MapGet("/query-route", async Task<Results<Ok<ResultDtoName>, NotFound>> ([AsParameters] QueryNameQuery query, CanParametersIMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(query, cancellationToken) is { } dto ? TypedResults.Ok(dtoCanWith) : TypedResults.NotFound())
            .ProducesValidationProblem();
#elif (EndpointTakesQuery)
        group.MapGet("/query-route", async ([AsParameters] QueryNameQuery query, CanParametersIMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(query, cancellationToken)CanWith))
            .ProducesValidationProblem();
#else
        group.MapGet("/query-route", async (CanParametersIMediator mediator, CancellationToken cancellationToken) =>
            TypedResults.Ok(await mediator.Send(new QueryNameQuery(), cancellationToken)CanWith));
#endif
}

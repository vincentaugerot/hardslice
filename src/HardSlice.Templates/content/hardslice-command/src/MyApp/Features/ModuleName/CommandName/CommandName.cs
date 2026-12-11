#if (ReadsRouteFields && HasBodyFields)
using System.Text.Json.Serialization;
#endif
#if (!ParametersIsNone)
using FluentValidation;
#endif
#if ((ResponseIsBool || DtoOrNotFound) && !EndpointIsNone)
using Microsoft.AspNetCore.Http.HttpResults;
#endif
#if (RequireIsConstant)
using MyApp.Shared.Http;
#endif
using MyApp.Shared.Messaging;

namespace MyApp.Features.ModuleName.CommandName;

#if (DailyAtIsGiven)
// A scheduled system command: AddRecurringCommand, in ModuleNameModule, sends a new one every day at RecurringDailyAt in
// RecurringTimeZone, or at ModuleName:CommandName:DailyAt in ModuleName:CommandName:TimeZone of the configuration, each time in a
// scope of its own. It has no endpoint (HS004), and goes through the pipeline of every command: a failed cycle rolls its
// transaction back and is logged.
#if (RetryIsGiven)
// After a failed cycle, it is sent again at most RecurringCountOfRetries times, RecurringDelayOfRetries apart, then the next day
// after the last one comes.
#endif
#elif (EveryIsGiven)
// A recurring system command: AddRecurringCommand, in ModuleNameModule, sends a new one every RecurringInterval, or every
// ModuleName:CommandName:Interval of the configuration, each time in a scope of its own. It has no endpoint (HS004), and goes
// through the pipeline of every command: a failed cycle rolls its transaction back, is logged, and the next one runs.
#if (RetryIsGiven)
// After a failed cycle, it is sent again at most RecurringCountOfRetries times, RecurringDelayOfRetries apart, then the next interval
// after the last one comes.
#endif
#elif (AtStartOnly)
// A system command sent at start: AddRecurringCommand, in ModuleNameModule, sends a new one once when the application starts, with
// RecurringSchedule.AtStart(), and never again until the next start. Each start sends it again: it creates what the database
// misses, such as the reference data that the module declares in its code, and writes nothing when a previous start created it.
// It has no endpoint (HS004), and goes through the pipeline of every command: a failed cycle rolls its transaction back and is
// logged.
#if (RetryIsGiven)
// After a failed cycle, it is sent again at most RecurringCountOfRetries times, RecurringDelayOfRetries apart, then not until the
// next start.
#endif
#elif (EndpointIsNone)
// A system command: only the application sends it, never an HTTP request. A type of module ModuleName creates it and sends it
// through IMediator in a scope of its own, such as a hosted service of this slice. It has no endpoint (HS004), and goes through
// the pipeline of every command: validation, then the transaction.
#endif
#if (AlsoAtStart)
// It is also sent once when the application starts, before the first instant of its schedule, unless
// ModuleName:CommandName:AtStart of the configuration is false.
#endif
#if (ParametersIsNone)
// No parameter: what the command needs comes from the database, the configuration or a service that its module registers,
// never from the request. It has no validator (HS013), and its tests cover its success or a failure of the domain.
#if (AggregateIsSingleton)
// It changes the one AggregateName of the application, a singleton, without identifier, and creates it at its first save.
#endif
#if (ResponseIsId)
// Returns the identifier of the aggregate it changes or creates.
public sealed record CommandNameCommand : ICommand<Guid>;
#elif (ResponseIsAlwaysAccepted)
// Returns whether it did what it was asked, which only its tests read: the endpoint answers 202 either way, so that the response
// never tells what the command found.
public sealed record CommandNameCommand : ICommand<bool>;
#elif (ResponseIsNone)
// Returns whether it changed AggregateName, which only its tests read: there is no row to miss, so the endpoint answers 204 either way.
public sealed record CommandNameCommand : ICommand<bool>;
#else
public sealed record CommandNameCommand : ICommand<ResponseTypeName>;
#if (!ResponseIsContract)

// Values only: never an entity, not even in a property (HS005). Replace Id with what the command did.
public sealed record ResponseTypeName(Guid Id);
#endif
#endif
#elif (ReadsIdFromRoute)
// A DELETE has no body: its endpoint reads Id, the identifier of the aggregate, from its route.
#if (ResponseIsId)
public sealed record CommandNameCommand(Guid Id) : ICommand<Guid>;
#elif (ResponseIsAlwaysAccepted)
// Returns whether it did what it was asked, which only its tests read: the endpoint answers 202 either way, so that the response
// never tells what the command found.
public sealed record CommandNameCommand(Guid Id) : ICommand<bool>;
#elif (ResponseIsNone)
// Returns false when the aggregate does not exist, answered with 404.
public sealed record CommandNameCommand(Guid Id) : ICommand<bool>;
#elif (DtoOrNotFound)
// Returns null when the aggregate does not exist, answered with 404.
public sealed record CommandNameCommand(Guid Id) : ICommand<ResponseTypeName?>;
#if (!ResponseIsContract)

// Values only: never an entity, not even in a property (HS005).
public sealed record ResponseTypeName(Guid Id);
#endif
#else
public sealed record CommandNameCommand(Guid Id) : ICommand<ResponseTypeName>;
#if (!ResponseIsContract)

// Values only: never an entity, not even in a property (HS005).
public sealed record ResponseTypeName(Guid Id);
#endif
#endif
#elif (FieldsIsList)
#if (HasOptionalFields && HasRequiredFields)
// The fields of the use case, each nullable: the validator refuses a command without one of its required fields, naming it, and
// accepts one without its optional fields.
#elif (HasOptionalFields)
// The fields of the use case, each nullable and optional: the validator accepts a command without them.
#else
// The fields of the use case, each nullable: the validator refuses a command without one of them, naming it.
#endif
#if (ReadsRouteFields)
RouteFieldComments
#if (HasBodyFields)
// JsonIgnore keeps each field of the route out of the body and of its OpenAPI schema: the endpoint sets it from the route.
#endif
#endif
#if (AggregateIsSingleton)
// It changes the one AggregateName of the application, a singleton, without identifier, and creates it at its first save.
#endif
#if (ResponseIsId)
// Returns the identifier of the aggregate it changes or creates.
public sealed record CommandNameCommand(ParameterDeclarations) : ICommand<Guid>;
#elif (ResponseIsAlwaysAccepted)
// Returns whether it did what it was asked, which only its tests read: the endpoint answers 202 either way, so that the response
// never tells what the command found.
public sealed record CommandNameCommand(ParameterDeclarations) : ICommand<bool>;
#elif (ResponseIsNone && AggregateIsSingleton && EndpointIsNone)
// Returns whether it changed AggregateName: there is no row to miss.
public sealed record CommandNameCommand(ParameterDeclarations) : ICommand<bool>;
#elif (ResponseIsNone && AggregateIsSingleton)
// Returns whether it changed AggregateName, which only its tests read: there is no row to miss, so the endpoint answers 204 either way.
public sealed record CommandNameCommand(ParameterDeclarations) : ICommand<bool>;
#elif (ResponseIsNone && EndpointIsNone)
// Returns false when the aggregate it changes does not exist.
public sealed record CommandNameCommand(ParameterDeclarations) : ICommand<bool>;
#elif (ResponseIsNone)
// Returns false when the aggregate it changes does not exist, answered with 404.
public sealed record CommandNameCommand(ParameterDeclarations) : ICommand<bool>;
#elif (DtoOrNotFound)
// Returns null when the aggregate it changes does not exist, answered with 404.
public sealed record CommandNameCommand(ParameterDeclarations) : ICommand<ResponseTypeName?>;
#if (!ResponseIsContract)

// Values only: never an entity, not even in a property (HS005).
public sealed record ResponseTypeName(Guid Id);
#endif
#else
public sealed record CommandNameCommand(ParameterDeclarations) : ICommand<ResponseTypeName>;
#if (!ResponseIsContract)

// Values only: never an entity, not even in a property (HS005).
public sealed record ResponseTypeName(Guid Id);
#endif
#endif
#elif (ResponseIsId)
// Returns the identifier of the aggregate it changes or creates. Replace Id with the fields of the use case.
public sealed record CommandNameCommand(Guid Id) : ICommand<Guid>;
#elif (ResponseIsAlwaysAccepted)
// Returns whether it did what it was asked, which only its tests read: the endpoint answers 202 either way, so that the response
// never tells what the command found. Replace Id with the fields of the use case.
public sealed record CommandNameCommand(Guid Id) : ICommand<bool>;
#elif (ResponseIsNone && EndpointIsNone)
// Returns false when the aggregate it changes does not exist. Replace Id with the fields of the use case.
public sealed record CommandNameCommand(Guid Id) : ICommand<bool>;
#elif (ResponseIsNone)
// Returns false when the aggregate it changes does not exist, answered with 404. Replace Id with the fields of the use case.
public sealed record CommandNameCommand(Guid Id) : ICommand<bool>;
#elif (DtoOrNotFound)
// Returns null when the aggregate it changes does not exist, answered with 404. Replace Id with the fields of the use case.
public sealed record CommandNameCommand(Guid Id) : ICommand<ResponseTypeName?>;
#if (!ResponseIsContract)

// Values only: never an entity, not even in a property (HS005).
public sealed record ResponseTypeName(Guid Id);
#endif
#else
// Replace Id with the fields of the use case.
public sealed record CommandNameCommand(Guid Id) : ICommand<ResponseTypeName>;
#if (!ResponseIsContract)

// Values only: never an entity, not even in a property (HS005).
public sealed record ResponseTypeName(Guid Id);
#endif
#endif
#if (!ParametersIsNone)

// Checks the shape of the input only: business rules stay in the aggregate.
internal sealed class CommandNameValidator : AbstractValidator<CommandNameCommand>
{
#if (ReceivesFile)
    // The most bytes of FileFieldName, which the endpoint reads one byte past at most: raise it to the largest file of the use case.
    internal const int MaxFileBytes = 1024 * 1024;

#endif
#if (FieldsIsList && HasOptionalFields)
    // An optional field has no rule of presence: each rule of its value runs only when it is given, under
    // .When(command => command.FirstOptionalFieldName is not null, ApplyConditionTo.CurrentValidator).
#endif
#if (FieldsIsList && HasFieldRules)
    public CommandNameValidator()
    {
        ParameterRules
    }
#elif (FieldsIsList)
#else
    public CommandNameValidator() =>
        RuleFor(command => command.Id).NotEmpty();
#endif
}
#endif

// Changes the aggregate only: TransactionBehavior saves and commits it, and publishes its domain events before.
#if (ResponseIsId)
internal sealed class CommandNameHandler : IRequestHandler<CommandNameCommand, Guid>
{
    public Task<Guid> Handle(CommandNameCommand command, CancellationToken cancellationToken) =>
#elif (ResponseIsBool)
internal sealed class CommandNameHandler : IRequestHandler<CommandNameCommand, bool>
{
    public Task<bool> Handle(CommandNameCommand command, CancellationToken cancellationToken) =>
#elif (DtoOrNotFound)
internal sealed class CommandNameHandler : IRequestHandler<CommandNameCommand, ResponseTypeName?>
{
    public Task<ResponseTypeName?> Handle(CommandNameCommand command, CancellationToken cancellationToken) =>
#else
internal sealed class CommandNameHandler : IRequestHandler<CommandNameCommand, ResponseTypeName>
{
    public Task<ResponseTypeName> Handle(CommandNameCommand command, CancellationToken cancellationToken) =>
#endif
        throw new NotImplementedException(
#if (AggregateIsSingleton)
            "TODO(hardslice): implement CommandNameHandler through the singleton AggregateName: inject AppDbContext, load it with "
            + "db.Set<AggregateName>().SingleOrDefaultAsync(aggregate => aggregate.Id == AggregateName.SingletonId, cancellationToken), "
            + "create it with AggregateName.Create() and add it to db.Set<AggregateName>() when there is none yet, call the method of the "
            + "aggregate that holds the business rule, and return the response. Never call SaveChangesAsync.");
#else
            "TODO(hardslice): implement CommandNameHandler through the aggregate of module ModuleName: inject AppDbContext, "
            + "load the aggregate with Set<TAggregate>(), call the method of the aggregate that holds the business rule, "
#if (DtoOrNotFound)
            + "and return the response, or null when the aggregate does not exist. Never call SaveChangesAsync.");
#elif (ResponseIsAlwaysAccepted)
            + "and return whether it did what it was asked: the endpoint answers 202 either way. Never call SaveChangesAsync.");
#else
            + "and return the response. Never call SaveChangesAsync.");
#endif
#endif
}
#if (!EndpointIsNone)

internal static class CommandNameEndpoint
{
#if (!ParametersIsNone)
    // CommandNameValidator answers 400 before the handler, through the pipeline: ProducesValidationProblem() declares it in the OpenAPI
    // document, since the delegate never returns it.
#endif
#if (ReadsRouteFields && HasBodyFields)
    // The endpoint reads route-field-bindings of the route, and the other fields of the command from its body.
#elif (ReadsRouteFields)
    // The endpoint reads route-field-bindings of the route: the request has no body.
#endif
#if (RequireIsGiven)
    // The policy AuthorizationPolicyName answers 401 or 403 before the delegate runs: those responses are not in its signature (HS015),
    // and an integration test asserts the 401.
#endif
#if (ReceivesFile)
    // The file comes in a body in multipart/form-data, under the name file-form-name, read up to the limit of the validator.
    // DisableAntiforgery: the API authenticates its clients without a cookie that another site could make a browser send. An
    // application whose session is a cookie checks the token of antiforgery of its form instead.
#endif
#if (ResponseIsAlwaysAccepted)
    // 202 whatever CommandNameHandler returns: the response never tells what the command found, such as whether an account holds an
    // address.
#elif (ResponseIsFixedStatus)
    // 204 whatever CommandNameHandler returns: the singleton AggregateName is never missing.
#endif
#if (ResponseIsContract)
    // TODO(hardslice): turn the ResponseTypeName that the command returns into the HTTP effect of the endpoint, once the pipeline validated
    // and committed the command, such as a cookie of session written with TypedResults.SignIn, and declare each result in the signature of
    // the delegate (HS015), such as Task<Results<SignInHttpResult, UnauthorizedHttpResult>>. Until then, it answers 200 with the
    // ResponseTypeName as JSON, which Handles_a_valid_command expects.
#endif
    public static void Map(RouteGroupBuilder group) =>
#if (ResponseIsFixedStatus && ReadsRouteFields && HasBodyFields)
        group.MapPost("/command-route", async Task<FixedResultType> (RouteFieldParameters CommandNameCommand command, IMediator mediator, CancellationToken cancellationToken) =>
            {
                await mediator.Send(command with { RouteFieldAssignments }, cancellationToken);
                return FixedResultValue;
            })
            .ProducesValidationProblem()RequireAuthorizationChain;
#elif (ResponseIsFixedStatus && ReadsRouteFields)
        group.MapPost("/command-route", async Task<FixedResultType> (RouteFieldParameters IMediator mediator, CancellationToken cancellationToken) =>
            {
                await mediator.Send(new CommandNameCommand(RouteFieldArguments), cancellationToken);
                return FixedResultValue;
            })
            .ProducesValidationProblem()RequireAuthorizationChain;
#elif (ResponseIsFixedStatus && ReadsIdFromRoute)
        group.MapPost("/command-id-route", async Task<FixedResultType> (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
            {
                await mediator.Send(new CommandNameCommand(id), cancellationToken);
                return FixedResultValue;
            })
            .ProducesValidationProblem()RequireAuthorizationChain;
#elif (ResponseIsFixedStatus && ParametersIsNone)
        group.MapPost("/command-route", async Task<FixedResultType> (IMediator mediator, CancellationToken cancellationToken) =>
            {
                await mediator.Send(new CommandNameCommand(), cancellationToken);
                return FixedResultValue;
            })RequireAuthorizationChain;
#elif (ResponseIsFixedStatus)
        group.MapPost("/command-route", async Task<FixedResultType> (CommandBodyParameter, IMediator mediator, CancellationToken cancellationToken) =>
            {
                await mediator.Send(SentCommand, cancellationToken);
                return FixedResultValue;
            })
            .ProducesValidationProblem()FileEndpointChainRequireAuthorizationChain;
#elif (ReadsRouteFields && HasBodyFields && ResponseIsNone)
        group.MapPost("/command-route", async Task<Results<NoContent, NotFound>> (RouteFieldParameters CommandNameCommand command, IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(command with { RouteFieldAssignments }, cancellationToken) ? TypedResults.NoContent() : TypedResults.NotFound())
            .ProducesValidationProblem()RequireAuthorizationChain;
#elif (ReadsRouteFields && HasBodyFields && DtoOrNotFound)
        group.MapPost("/command-route", async Task<Results<Ok<ResponseTypeName>, NotFound>> (RouteFieldParameters CommandNameCommand command, IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(command with { RouteFieldAssignments }, cancellationToken) is { } response ? TypedResults.Ok(response) : TypedResults.NotFound())
            .ProducesValidationProblem()RequireAuthorizationChain;
#elif (ReadsRouteFields && HasBodyFields)
        group.MapPost("/command-route", async (RouteFieldParameters CommandNameCommand command, IMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(command with { RouteFieldAssignments }, cancellationToken)))
            .ProducesValidationProblem()RequireAuthorizationChain;
#elif (ReadsRouteFields && ResponseIsNone)
        group.MapPost("/command-route", async Task<Results<NoContent, NotFound>> (RouteFieldParameters IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new CommandNameCommand(RouteFieldArguments), cancellationToken) ? TypedResults.NoContent() : TypedResults.NotFound())
            .ProducesValidationProblem()RequireAuthorizationChain;
#elif (ReadsRouteFields && DtoOrNotFound)
        group.MapPost("/command-route", async Task<Results<Ok<ResponseTypeName>, NotFound>> (RouteFieldParameters IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new CommandNameCommand(RouteFieldArguments), cancellationToken) is { } response ? TypedResults.Ok(response) : TypedResults.NotFound())
            .ProducesValidationProblem()RequireAuthorizationChain;
#elif (ReadsRouteFields)
        group.MapPost("/command-route", async (RouteFieldParameters IMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(new CommandNameCommand(RouteFieldArguments), cancellationToken)))
            .ProducesValidationProblem()RequireAuthorizationChain;
#elif (RequireIsGiven && ParametersIsNone)
        group.MapPost("/command-route", async (IMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(new CommandNameCommand(), cancellationToken)))
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (RequireIsGiven && ReadsIdFromRoute && ResponseIsNone)
        group.MapPost("/command-id-route", async Task<Results<NoContent, NotFound>> (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new CommandNameCommand(id), cancellationToken) ? TypedResults.NoContent() : TypedResults.NotFound())
            .ProducesValidationProblem()
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (RequireIsGiven && ReadsIdFromRoute && DtoOrNotFound)
        group.MapPost("/command-id-route", async Task<Results<Ok<ResponseTypeName>, NotFound>> (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new CommandNameCommand(id), cancellationToken) is { } response ? TypedResults.Ok(response) : TypedResults.NotFound())
            .ProducesValidationProblem()
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (RequireIsGiven && ReadsIdFromRoute)
        group.MapPost("/command-id-route", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(new CommandNameCommand(id), cancellationToken)))
            .ProducesValidationProblem()
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (RequireIsGiven && ResponseIsNone)
        group.MapPost("/command-route", async Task<Results<NoContent, NotFound>> (CommandBodyParameter, IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(SentCommand, cancellationToken) ? TypedResults.NoContent() : TypedResults.NotFound())
            .ProducesValidationProblem()FileEndpointChain
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (RequireIsGiven && DtoOrNotFound)
        group.MapPost("/command-route", async Task<Results<Ok<ResponseTypeName>, NotFound>> (CommandBodyParameter, IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(SentCommand, cancellationToken) is { } response ? TypedResults.Ok(response) : TypedResults.NotFound())
            .ProducesValidationProblem()FileEndpointChain
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (RequireIsGiven)
        group.MapPost("/command-route", async (CommandBodyParameter, IMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(SentCommand, cancellationToken)))
            .ProducesValidationProblem()FileEndpointChain
            .RequireAuthorization(AuthorizationPolicyArgument);
#elif (ParametersIsNone)
        group.MapPost("/command-route", async (IMediator mediator, CancellationToken cancellationToken) =>
            TypedResults.Ok(await mediator.Send(new CommandNameCommand(), cancellationToken)));
#elif (ReadsIdFromRoute && ResponseIsNone)
        group.MapPost("/command-id-route", async Task<Results<NoContent, NotFound>> (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new CommandNameCommand(id), cancellationToken) ? TypedResults.NoContent() : TypedResults.NotFound())
            .ProducesValidationProblem();
#elif (ReadsIdFromRoute && DtoOrNotFound)
        group.MapPost("/command-id-route", async Task<Results<Ok<ResponseTypeName>, NotFound>> (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(new CommandNameCommand(id), cancellationToken) is { } response ? TypedResults.Ok(response) : TypedResults.NotFound())
            .ProducesValidationProblem();
#elif (ReadsIdFromRoute)
        group.MapPost("/command-id-route", async (Guid id, IMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(new CommandNameCommand(id), cancellationToken)))
            .ProducesValidationProblem();
#elif (ResponseIsNone)
        group.MapPost("/command-route", async Task<Results<NoContent, NotFound>> (CommandBodyParameter, IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(SentCommand, cancellationToken) ? TypedResults.NoContent() : TypedResults.NotFound())
            .ProducesValidationProblem()FileEndpointChain;
#elif (DtoOrNotFound)
        group.MapPost("/command-route", async Task<Results<Ok<ResponseTypeName>, NotFound>> (CommandBodyParameter, IMediator mediator, CancellationToken cancellationToken) =>
                await mediator.Send(SentCommand, cancellationToken) is { } response ? TypedResults.Ok(response) : TypedResults.NotFound())
            .ProducesValidationProblem()FileEndpointChain;
#else
        group.MapPost("/command-route", async (CommandBodyParameter, IMediator mediator, CancellationToken cancellationToken) =>
                TypedResults.Ok(await mediator.Send(SentCommand, cancellationToken)))
            .ProducesValidationProblem()FileEndpointChain;
#endif
#if (ReceivesFile)

    // Reads the file up to one byte past CommandNameValidator.MaxFileBytes, which the validator then refuses: a larger file never sits
    // whole in the command. A request without it sends null, which the validator refuses when the field is required.
    private static async Task<byte[]?> ReadFileAsync(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null)
            return null;
        var content = new byte[Math.Min(file.Length, CommandNameValidator.MaxFileBytes + 1L)];
        await using var stream = file.OpenReadStream();
        await stream.ReadExactlyAsync(content, cancellationToken);
        return content;
    }
#endif
}
#endif

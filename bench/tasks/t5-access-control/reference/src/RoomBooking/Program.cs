using RoomBooking.Features.Bookings;
using RoomBooking.Features.Rooms;
using RoomBooking.Shared.Behaviors;
using RoomBooking.Shared.Http;
using RoomBooking.Shared.Messaging;
using RoomBooking.Shared.Persistence;

// Started by the build to write its OpenAPI document, the application runs in the environment ApiDocument, where it validates no option
// at start and starts no hosted service (Shared/Http, docs/deploying.md).
var builder = WebApplication.CreateBuilder(ApiDocumentEnvironment.Options(args));
builder.LeaveOutWhatTheApiDocumentDoesNotNeed();

builder.Services.AddProblemDetails();
// A date and time without its offset is answered with 400 instead of being read in the time zone of the server.
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new ExplicitOffsetJsonConverter()));
// The clock handlers inject instead of reading DateTime.UtcNow (HS010); the host does not register it.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddExceptionHandler<BadRequestExceptionHandler>();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddExceptionHandler<DomainExceptionHandler>();
// The limit of requests of the API, per signed-in user or per address, and the forwarded headers of the proxies that the configuration
// names, from which the limit reads the address of the client behind a proxy (Shared/Http, docs/rules/HS015.md).
builder.Services.AddRateLimitingOfTheApi();
builder.Services.AddForwardedHeadersOfKnownProxies();
// The OpenAPI document of the API, at /openapi/v1.json, from which a client generates its types (Shared/Http).
builder.Services.AddApiDocument();
// GET /health, which the host of the image calls before it routes traffic to a deployment, and GET /health/outbox, for a monitor
// (docs/deploying.md).
builder.Services.AddHealthCheckOfTheApi();
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddMediator();
builder.Services.AddPipelineBehaviors();
// The outbox: the external effects of the commands, published to their after-commit handlers once the commands have committed.
builder.Services.AddOutbox();
builder.Services.AddBookingsModule(builder.Configuration);
builder.Services.AddRoomsModule();

var app = builder.Build();

// First: the address of the client, before anything reads it.
app.UseForwardedHeadersOfKnownProxies();
app.UseExceptionHandler();
// The default CORS policy of the application, once it has one in Shared/Http, is applied here by app.UseCors(): before the rate limiter,
// so that its 429, like every other response to an allowed origin, carries the CORS headers that a page reads.
// The authentication of the application, once it has a scheme in Shared/Http, is applied here by app.UseAuthentication(): before the
// rate limiter, which counts the requests of a signed-in user in a window of their own.
app.UseRateLimiter();
app.MapApiDocument();
app.MapHealthCheckOfTheApi();
app.MapBookingsModule();
app.MapRoomsModule();

app.Run();

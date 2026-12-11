using System.Net;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using MyApp.Shared.Http;

namespace MyApp.IntegrationTests.Shared.Http;

// The OpenAPI document that the API serves, from which a client generates its types: every endpoint of the modules, its parameters
// named as the query string names them, its numbers typed as numbers, its dates as strings, and its 400 when its request has a validator.
public sealed class ApiDocumentTests(PostgresDatabase database)
{
    // An endpoint added to a module is in the document without a test of its own: every endpoint of the application is there, but the
    // document itself and the health check, which no client of the API calls. The document writes a route without its constraints.
    [Fact]
    public async Task Describes_every_endpoint_of_the_modules()
    {
        await using var app = new AppFactory(database);
        var document = await DocumentAsync(app.CreateClient());

        var endpoints = app.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Select(endpoint => "/" + Regex.Replace(endpoint.RoutePattern.RawText!.Trim('/'), "{([^:}]+):[^}]+}", "{$1}"))
            .Where(route => route != ApiDocumentServiceCollectionExtensions.DocumentPath && route != ApiHealthCheckServiceCollectionExtensions.HealthPath
                && route != ApiHealthCheckServiceCollectionExtensions.OutboxHealthPath)
            .Distinct()
            .Order()
            .ToList();
        document["paths"]!.AsObject().Select(path => path.Key).Order().ShouldBe(endpoints);
    }
#if (!NoSample)

    // ConfirmBookingValidator and CancelBookingValidator answer 400 before their handler: each endpoint declares it with
    // ProducesValidationProblem(), and GetBooking, without a validator, does not.
    [Fact]
    public async Task Declares_the_validation_problem_of_each_endpoint_whose_request_has_a_validator()
    {
        await using var app = new AppFactory(database);
        var document = await DocumentAsync(app.CreateClient());

        ValidationProblem(document["paths"]!["/bookings"]!["post"]!).ShouldBe("#/components/schemas/HttpValidationProblemDetails");
        ValidationProblem(document["paths"]!["/bookings/{id}/cancel"]!["post"]!).ShouldBe("#/components/schemas/HttpValidationProblemDetails");
        document["paths"]!["/bookings/{id}"]!["get"]!["responses"]!.AsObject().Select(response => response.Key).ShouldBe(["200", "404"], ignoreOrder: true);
    }
#endif

    // The request of a query bound by [AsParameters], as hardslice-query generates it, and a response that leaves out a field when it
    // is null: an endpoint of a probe application, registered by AddApiDocument with the JSON options of Program.cs.
    [Fact]
    public async Task Names_each_parameter_of_the_query_string_in_camel_case()
    {
        var operation = (await ProbeDocumentAsync())["paths"]!["/probes"]!["get"]!;

        operation["parameters"]!.AsArray().Select(parameter => parameter!["name"]!.GetValue<string>())
            .ShouldBe(["year", "secondTransitTeleworkDays", "income"]);
        operation["parameters"]!.AsArray().ShouldAllBe(parameter => parameter!["in"]!.GetValue<string>() == "query");
        ValidationProblem(operation).ShouldBe("#/components/schemas/HttpValidationProblemDetails");
    }

    [Fact]
    public async Task Types_each_number_of_a_request_and_of_a_response_as_a_number()
    {
        var document = await ProbeDocumentAsync();

        var parameters = document["paths"]!["/probes"]!["get"]!["parameters"]!.AsArray();
        Types(parameters.Single(parameter => parameter!["name"]!.GetValue<string>() == "year")!["schema"]!).ShouldBe(["integer"]);
        Types(parameters.Single(parameter => parameter!["name"]!.GetValue<string>() == "secondTransitTeleworkDays")!["schema"]!).ShouldBe(["integer"]);
        Types(parameters.Single(parameter => parameter!["name"]!.GetValue<string>() == "income")!["schema"]!).ShouldBe(["number"]);
        var properties = document["components"]!["schemas"]!["ProbeDto"]!["properties"]!;
        Types(properties["year"]!).ShouldBe(["integer"]);
        properties["year"]!["pattern"].ShouldBeNull();
        Types(properties["amount"]!).ShouldBe(["number"]);
        properties["amount"]!["pattern"].ShouldBeNull();
    }

    // ExplicitOffsetJsonConverter, which Program.cs registers, hides the type of a date: a generated client would type it any.
    [Fact]
    public async Task Types_each_date_as_a_string_null_when_it_may_be_null()
    {
        var properties = (await ProbeDocumentAsync())["components"]!["schemas"]!["ProbeDto"]!["properties"]!;

        Types(properties["at"]!).ShouldBe(["string"]);
        properties["at"]!["format"]!.GetValue<string>().ShouldBe("date-time");
        Types(properties["until"]!).ShouldBe(["null", "string"], ignoreOrder: true);
        properties["until"]!["format"]!.GetValue<string>().ShouldBe("date-time");
    }

    [Fact]
    public async Task Leaves_optional_a_field_that_a_response_omits_when_it_is_null()
    {
        var document = await ProbeDocumentAsync();

        document["components"]!["schemas"]!["ProbeDto"]!["required"]!.AsArray().Select(name => name!.GetValue<string>())
            .ShouldBe(["year", "amount", "at", "until"], ignoreOrder: true);
    }

    private static async Task<JsonNode> ProbeDocumentAsync()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = AppFactory.TestEnvironment });
        builder.WebHost.UseTestServer();
        builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.Converters.Add(new ExplicitOffsetJsonConverter()));
        builder.Services.AddApiDocument();
        await using var probe = builder.Build();
        probe.MapGet("/probes", ([AsParameters] ProbeQuery query) => TypedResults.Ok(new ProbeDto(query.Year, query.Income, null, TestInstants.Start, null)))
            .ProducesValidationProblem();
        probe.MapApiDocument();
        await probe.StartAsync(TestContext.Current.CancellationToken);

        return await DocumentAsync(probe.GetTestClient());
    }

    private static async Task<JsonNode> DocumentAsync(HttpClient client)
    {
        var response = await client.GetAsync(ApiDocumentServiceCollectionExtensions.DocumentPath, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("application/json");
        var document = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        document.ShouldNotBeNull();
        document["openapi"]!.GetValue<string>().ShouldStartWith("3.");
        return document;
    }

    // The schema of the 400 that the operation declares, in problem details.
    private static string ValidationProblem(JsonNode operation) =>
        operation["responses"]!["400"]!["content"]!["application/problem+json"]!["schema"]!["$ref"]!.GetValue<string>();

    private static IEnumerable<string> Types(JsonNode schema) =>
        schema["type"] is JsonArray types ? types.Select(type => type!.GetValue<string>()) : [schema["type"]!.GetValue<string>()];

    internal sealed record ProbeQuery(int Year, int? SecondTransitTeleworkDays, decimal Income);

    internal sealed record ProbeDto(
        int Year,
        decimal Amount,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Note,
        DateTimeOffset At,
        DateTimeOffset? Until);
}

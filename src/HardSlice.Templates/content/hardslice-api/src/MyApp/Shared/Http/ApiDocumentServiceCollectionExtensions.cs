using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace MyApp.Shared.Http;

// The OpenAPI document of the API, served at /openapi/v1.json in every environment, from which a client generates its types: every
// endpoint of the modules with its parameters, the responses that its TypedResults declare, and its 400 when the request has a
// validator (ProducesValidationProblem() on the endpoint). The responses of the middleware, such as the 429 of the rate limiter, and
// the health check stay out of it. Four transformers make it say what the API reads and writes, each tested.
public static class ApiDocumentServiceCollectionExtensions
{
    public const string DocumentPath = "/openapi/v1.json";

    public static IServiceCollection AddApiDocument(this IServiceCollection services) =>
        services.AddOpenApi(options =>
        {
            options.AddOperationTransformer((operation, _, _) =>
            {
                NameQueryParametersInCamelCase(operation);
                return Task.CompletedTask;
            });
            options.AddSchemaTransformer((schema, context, _) =>
            {
                TypeNumbersAsNumbers(schema);
                TypeDatesAsStrings(schema, context.JsonTypeInfo);
                LeaveOutOfRequiredWhatJsonOmits(schema, context.JsonTypeInfo);
                return Task.CompletedTask;
            });
        });

    // Limited by address as every request of the API, and refused by a FallbackPolicy as any endpoint that does not allow anonymous
    // callers: an API that hides its description outside Development maps it in an if (app.Environment.IsDevelopment()) of Program.cs.
    public static IEndpointConventionBuilder MapApiDocument(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapOpenApi(DocumentPath);

    // [AsParameters] names each parameter of the query string after the property of its request, such as Year, while the URL of a
    // client and the 400 of the validation write it in camelCase, such as year: the binding reads either, the document writes year.
    internal static void NameQueryParametersInCamelCase(OpenApiOperation operation)
    {
        foreach (var parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
        {
            if (parameter.In == ParameterLocation.Query && parameter.Name is { } name)
                parameter.Name = JsonNamingPolicy.CamelCase.ConvertName(name);
        }
    }

    // The JSON defaults of the web read a number from a string too, so ASP.NET Core types each number ["integer", "string"] with a
    // pattern, and a generated client would type an amount number | string. The API writes every number as a number: the document types
    // it so, and a client sends it so. The option stays, so that no request that the API reads today is refused.
    internal static void TypeNumbersAsNumbers(OpenApiSchema schema)
    {
        if (schema.Type is { } type
            && (type & (JsonSchemaType.Integer | JsonSchemaType.Number)) != 0
            && type.HasFlag(JsonSchemaType.String))
        {
            schema.Type = type & ~JsonSchemaType.String;
            schema.Pattern = null;
        }
    }

    // A date and time goes through ExplicitOffsetJsonConverter, registered in Program.cs, which hides its type from the document: only
    // its format remains, and a generated client, such as one of ng-openapi-gen, would type it any. It is an ISO 8601 string, which may
    // be null when the property may be.
    internal static void TypeDatesAsStrings(OpenApiSchema schema, JsonTypeInfo type)
    {
        if (schema.Type is null && schema.Format == "date-time")
            schema.Type = type.Type == typeof(DateTimeOffset?) ? JsonSchemaType.String | JsonSchemaType.Null : JsonSchemaType.String;
    }

    // A property that a response leaves out when it is null, by [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)], such as
    // an optional field added to a published response, is optional in the document, never required.
    internal static void LeaveOutOfRequiredWhatJsonOmits(OpenApiSchema schema, JsonTypeInfo type)
    {
        if (schema.Required is not { Count: > 0 } required)
            return;

        foreach (var property in type.Properties)
        {
            var ignore = property.AttributeProvider?.GetCustomAttributes(typeof(JsonIgnoreAttribute), inherit: true)
                .OfType<JsonIgnoreAttribute>()
                .FirstOrDefault();
            if (ignore?.Condition is JsonIgnoreCondition.WhenWritingNull or JsonIgnoreCondition.WhenWritingDefault)
                required.Remove(property.Name);
        }
    }
}

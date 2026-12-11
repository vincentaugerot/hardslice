using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.OpenApi;
using MyApp.Shared.Http;

namespace MyApp.Tests.Shared.Http;

// The transformers of the OpenAPI document, on the parts that the integration test of the document does not reach.
public sealed class ApiDocumentServiceCollectionExtensionsTests
{
    [Fact]
    public void Names_each_query_parameter_in_camel_case_and_leaves_the_others_as_they_are()
    {
        var operation = new OpenApiOperation
        {
            Parameters =
            [
                new OpenApiParameter { Name = "SecondTransitTeleworkDays", In = ParameterLocation.Query },
                new OpenApiParameter { Name = "Year", In = ParameterLocation.Query },
                new OpenApiParameter { Name = "RoomId", In = ParameterLocation.Path },
                new OpenApiParameter { Name = "X-Request-Id", In = ParameterLocation.Header }
            ]
        };

        ApiDocumentServiceCollectionExtensions.NameQueryParametersInCamelCase(operation);

        operation.Parameters.Select(parameter => parameter.Name).ShouldBe(["secondTransitTeleworkDays", "year", "RoomId", "X-Request-Id"]);
    }

    [Fact]
    public void Types_a_number_without_string_and_keeps_null_and_the_other_types()
    {
        var nullableAmount = new OpenApiSchema { Type = JsonSchemaType.Number | JsonSchemaType.String | JsonSchemaType.Null, Pattern = "^-?\\d+$" };
        var code = new OpenApiSchema { Type = JsonSchemaType.String, Pattern = "^[A-Z]{3}$" };

        ApiDocumentServiceCollectionExtensions.TypeNumbersAsNumbers(nullableAmount);
        ApiDocumentServiceCollectionExtensions.TypeNumbersAsNumbers(code);

        nullableAmount.Type.ShouldBe(JsonSchemaType.Number | JsonSchemaType.Null);
        nullableAmount.Pattern.ShouldBeNull();
        code.Type.ShouldBe(JsonSchemaType.String);
        code.Pattern.ShouldBe("^[A-Z]{3}$");
    }

    [Fact]
    public void Types_a_date_without_type_as_a_string_null_when_it_may_be_null_and_leaves_a_typed_one_as_it_is()
    {
        var at = new OpenApiSchema { Format = "date-time" };
        var until = new OpenApiSchema { Format = "date-time" };
        var queried = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null, Format = "date-time" };

        ApiDocumentServiceCollectionExtensions.TypeDatesAsStrings(at, JsonSerializerOptions.Web.GetTypeInfo(typeof(DateTimeOffset)));
        ApiDocumentServiceCollectionExtensions.TypeDatesAsStrings(until, JsonSerializerOptions.Web.GetTypeInfo(typeof(DateTimeOffset?)));
        ApiDocumentServiceCollectionExtensions.TypeDatesAsStrings(queried, JsonSerializerOptions.Web.GetTypeInfo(typeof(DateTimeOffset?)));

        at.Type.ShouldBe(JsonSchemaType.String);
        until.Type.ShouldBe(JsonSchemaType.String | JsonSchemaType.Null);
        queried.Type.ShouldBe(JsonSchemaType.String | JsonSchemaType.Null);
    }

    [Fact]
    public void Leaves_out_of_the_required_properties_those_that_JSON_omits_when_they_are_null_or_default()
    {
        var schema = new OpenApiSchema { Required = new HashSet<string> { "year", "note", "count" } };

        ApiDocumentServiceCollectionExtensions.LeaveOutOfRequiredWhatJsonOmits(schema, JsonSerializerOptions.Web.GetTypeInfo(typeof(Sample)));

        schema.Required.ShouldBe(["year"], ignoreOrder: true);
    }

    private sealed record Sample(
        int Year,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Note,
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] int Count);
}

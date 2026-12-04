using System.Runtime.CompilerServices;
using System.Text.Json;
using FluentValidation;

namespace MyApp.Shared.Http;

// The name that a validation error gives a field is the one the client writes: the parameter of the query string or the property of
// the JSON body that it binds, in camelCase as the JSON defaults of the web write it, the path of an element of a list included.
// FluentValidation would write the property of the request: 'Year' must not be empty. under Year, or Children[1].Age. With these names,
// the 400 answers 'year' must not be empty. under year, and children[1].age.
internal static class ValidationFieldNames
{
    // Runs once, when the assembly of the application loads, before any validator formats a message: the API, its integration tests
    // and the unit tests of its validators all read the same messages. A rule that says WithName("...") keeps its own name.
    [ModuleInitializer]
    internal static void NameFieldsAsTheClientWritesThem() =>
        ValidatorOptions.Global.DisplayNameResolver = (_, member, _) => member is null ? null : JsonNamingPolicy.CamelCase.ConvertName(member.Name);

    // Each member of the path of a failure, such as Children[1].Age, named by the naming policy of the JSON options, its index kept.
    public static string OfPath(string path, JsonNamingPolicy? naming) =>
        naming is null ? path : string.Join('.', path.Split('.').Select(naming.ConvertName));
}

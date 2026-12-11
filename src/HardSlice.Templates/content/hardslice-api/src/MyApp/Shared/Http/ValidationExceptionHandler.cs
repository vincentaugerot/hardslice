using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.Options;
using MyApp.Domain;

namespace MyApp.Shared.Http;

// Answers a failure of the validator, and a FieldException of the domain, a rule that a handler or an aggregate checks on one field,
// with 400 and the errors by field.
internal sealed class ValidationExceptionHandler(IProblemDetailsService problemDetails, IOptions<JsonOptions> json) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        IEnumerable<(string Field, string Message)>? failures = exception switch
        {
            ValidationException validation => validation.Errors.Select(failure => (failure.PropertyName, failure.ErrorMessage)),
            FieldException field => [(field.Field, field.Message)],
            _ => null,
        };
        if (failures is null)
            return false;

        // Fields named as the client writes them, each member of the path of an element of a list too, such as children[1].age.
        var naming = json.Value.SerializerOptions.PropertyNamingPolicy;
        var errors = failures
            .GroupBy(failure => ValidationFieldNames.OfPath(failure.Field, naming))
            .ToDictionary(group => group.Key, group => group.Select(failure => failure.Message).ToArray());

        httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
        // The status is the answer: a client whose Accept header refuses problem details still gets it, without a body.
        await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails = new HttpValidationProblemDetails(errors)
        });
        return true;
    }
}

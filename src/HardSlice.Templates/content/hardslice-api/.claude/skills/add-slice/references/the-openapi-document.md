# The OpenAPI document

The API serves the OpenAPI document of every endpoint at `GET /openapi/v1.json`, from which a client generates its types (`src/MyApp/Shared/Http/ApiDocumentServiceCollectionExtensions.cs`). A new slice is in it without a line of its own, and `tests/MyApp.IntegrationTests/Shared/Http/ApiDocumentTests.cs` fails if an endpoint of a module is missing from it.

- Its parameters, its body and its responses come from the signature of the endpoint, its `TypedResults` and its `.ProducesValidationProblem()`: a response that the delegate does not return, such as a 429, is never declared there (`docs/rules/HS015.md`).
- A parameter bound by `[AsParameters]` is named as the query string and the 400 write it, `year`, and each number is typed as a number.
- A field that a response leaves out when it is null, with `[property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` on the parameter of its DTO, is optional in the document. It is the form of a field added to a published response that some answers do not have: the responses that it was not in stay the same.

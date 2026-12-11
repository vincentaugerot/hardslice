namespace MyApp.Shared.Messaging;

// The response of a query whose file is written as a stream, such as an export in CSV: FileName, which the endpoint gives in
// Content-Disposition, ContentType, such as text/csv, and WriteAsync, which writes the file to the response once it starts, after
// the pipeline, in the scope of the request. The handler returns it without reading anything: the function reads the rows without
// tracking as it writes them, never writes, and runs outside any transaction, as the rest of the handler (HS006). The endpoint passes
// it to TypedResults.Stream, as hardslice-query --result stream generates it.
public sealed record FileStreamDto(string FileName, string ContentType, Func<Stream, CancellationToken, Task> WriteAsync);

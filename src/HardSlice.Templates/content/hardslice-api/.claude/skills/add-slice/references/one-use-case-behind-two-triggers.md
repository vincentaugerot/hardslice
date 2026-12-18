# One use case behind two triggers

Two slices that run the same use case behind two triggers, such as a system command scheduled every 5 minutes and an administration endpoint that runs it for a given day, never share it through a type of one slice (HS016), nor by sending one request from the other handler through `IMediator`. The shared work goes in a service of the public contract of the module:

- an `internal sealed` class directly in `src/MyApp/Features/<Module>/`, named after the use case, such as `ServiceDayReconciler`, never `Helper` nor `Service`;
- registered by the module in `Add<Module>Module`, as a scoped service (`services.AddScoped<ServiceDayReconciler>()`), and injected into the handler of each slice;
- with a comment that names the slices that use it, so that a change of one of them reads the other.

Each handler keeps what is its own: the request, its validation, its response and the trigger. The service only works inside the transaction of the command that calls it, never calls `SaveChangesAsync` and never sends a request. No rule checks the code of such a service as it checks a handler: read with `AsNoTracking()` on each query that loads an entity you do not change, as in a handler (HS006), read the aggregates of another module as `docs/rules/HS012.md` says, and write only the aggregates of the module, through their methods.

A business rule that both slices apply belongs in the aggregate, not in this service: use `extract-to-domain`.

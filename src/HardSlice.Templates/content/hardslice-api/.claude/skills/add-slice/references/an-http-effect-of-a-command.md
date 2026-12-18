# An HTTP effect of a command

A command whose outcome the endpoint turns into an effect of HTTP, such as the cookie of the session that a login opens, never produces the effect in its handler: the transaction of the command can still roll back once the handler returns, and HS005 limits what a handler returns. The command returns the outcome as a type of its module, and its endpoint writes the effect once `IMediator` has returned, after the validation, the handler and the commit.

1. Declare the outcome in the contract of the module, `src/MyApp/Features/<Module>/<Type>.cs`, a record of what the effect needs, such as `public sealed record NewSession(ClaimsPrincipal Principal, bool Persistent);`, shared by the slices that open a session, such as a login and a change of password.
2. Generate the command with `--response <Type>`, `--response NewSession`. Its handler checks the use case through the domain, such as a password that the stored hash refuses, answered by a `FieldException`, and returns the session.
3. At the `TODO(hardslice):` marker of the endpoint, write the effect with `TypedResults` and declare it in the signature of the delegate:

   ```csharp
   group.MapPost("/sessions", async Task<SignInHttpResult> (SignInCommand command, IMediator mediator, CancellationToken cancellationToken) =>
   {
       var session = await mediator.Send(command, cancellationToken);
       return TypedResults.SignIn(session.Principal, new AuthenticationProperties { IsPersistent = session.Persistent });
   })
   .ProducesValidationProblem();
   ```

   A sign-out answers `TypedResults.SignOut()` the same way, after its command.
4. The integration tests read the effect from the response, such as its `Set-Cookie`, then send a request with the client that kept the cookie and assert what the session opens, and a refused request answers without the effect.

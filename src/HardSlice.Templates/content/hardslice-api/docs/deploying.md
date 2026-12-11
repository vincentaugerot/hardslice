# Deploying MyApp

The API ships as a container image, built from the `Dockerfile` at the root of the solution. This sheet says what the image holds, what the host gives the container, how the host checks a deployment, how and when the migrations of production are applied, how to check that a commit whose check fails is never deployed, and how the outbox publishes the external effects of the commands. The application owns this file, the `Dockerfile` and `.dockerignore`: adapt them to its host, and write its choices here.

## The image

```text
docker build --tag myapp .
docker run --rm --env PORT=8080 --publish 127.0.0.1:8080:8080 myapp
curl http://127.0.0.1:8080/health
```

- The build stage publishes `src/MyApp` in Release with the SDK of .NET 10, from the files at the root that its build reads: `global.json`, `nuget.config` when the solution has one, `Directory.Build.props`, `Directory.Build.targets`, `Directory.HardSlice.props`, `Directory.Packages.props`, `hardslice.json` and `.editorconfig`. The analyzers of HardSlice run as in the check: a violation fails the image too. From the same build, the `dotnet-ef` of `.config/dotnet-tools.json` writes `/app/migrate`, the bundle of the migrations: see [The migrations of production](#the-migrations-of-production).
- It copies every file that `.dockerignore` lets through, which keeps out the tests, the documentation, the files of the agents, the build output and `appsettings.Development.json`. A project that the API references, added later under `src/`, needs no change. A file that the application reads at run time, such as reference data, is embedded in its assembly or copied to the output by its project.
- The runtime stage is the image of ASP.NET Core. It holds the time zones that `TimeZoneInfo` reads and ICU, which the cultures need: never turn on `InvariantGlobalization`. It adds `libgssapi-krb5-2`, which Npgsql loads to try the GSS encryption of a connection to PostgreSQL: without it, the logs of the container say at each new connection that `libgssapi_krb5.so.2` cannot be loaded. It runs under the user without privileges of the image, in the environment `Production`: neither `appsettings.Development.json` nor the user secrets are read. It starts the API with a `CMD` and no `ENTRYPOINT`, so that a host that runs another command in the image, such as `/app/migrate`, replaces it whole.

## What the host gives the container

| Variable | Value |
|---|---|
| `PORT` | The port on which the API listens, 8080 without it. |
| `ConnectionStrings__Database` | The connection string of the database of production: a secret of the host, never in the repository. |
| `ForwardedHeaders__KnownProxies__0` or `ForwardedHeaders__KnownNetworks__0` | The proxy in front of the API, or the network of the platform in CIDR, from which the API reads the address of the client in `X-Forwarded-For`. Without one, every client without a session shares the window of the proxy in the limit of requests (`docs/rules/HS015.md`). |
| `RateLimiting__PermitLimit`, `RateLimiting__UserPermitLimit`, `RateLimiting__WindowSeconds`, `RateLimiting__PathPrefix` | The limit of requests of the API, 100 per address without a session and 300 per signed-in user, per 60 seconds, on every request, in `src/MyApp/appsettings.json`. `PathPrefix`, such as `/api`, limits only the requests under it, for an application that serves its pages beside its API. |

## The logs

The container writes its logs to the console, for the host to collect. The levels of the section `Logging` of `src/MyApp/appsettings.json` hold in every environment: `Information` for the application, such as the line that the pipeline writes for each command and query, and `Warning` for `Microsoft.AspNetCore`, which would write several lines per request, and for `Microsoft.EntityFrameworkCore.Database.Command`, which would write the SQL of every command sent to the database, those of a recurring command at each cycle included. A failed SQL command is still logged, as an error. To read the SQL for a while, the host sets `Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command` to `Information`, then removes it. The values of the parameters stay hidden, written `?`.

## The health check

`GET /health` answers 200 and `Healthy` once the application has started. Give it to the host as the health check of a deployment, which routes the traffic to a new version only once it answers. It never reads the database: a database out of reach leaves the API up, instead of a host that restarts it for a fault that a restart does not fix. It is open to every caller, a `FallbackPolicy` included, limited as every request of the API, and left out of the description of the API. A dependency without which the API serves nothing is checked by `AddHealthChecks()` in `src/MyApp/Shared/Http/ApiHealthCheckServiceCollectionExtensions.cs`, with the reason written here. The outbox has a health check of its own, `GET /health/outbox`, which `/health` leaves out: see [The outbox](#the-outbox).

## The migrations of production

The application never migrates its database when it starts. The image holds `/app/migrate`, the bundle of the migrations of EF Core, built with the API from the same commit: run alone, it applies to the database of `ConnectionStrings__Database` each migration that the database has not applied, then exits, with a code other than 0 when one fails. Give it to the host as the command that runs before a deployment, in the image of the new version, with the variables of the API. On Railway, the pre-deploy command of the service:

```text
/app/migrate
```

A failure stops the deployment, and the version that runs keeps running. On a host without such a command, run the image once with the same variables before the deployment, and stop if it fails:

```text
docker run --rm --env ConnectionStrings__Database='<connection string of production>' myapp /app/migrate
```

Read each migration before it reaches production, its SQL included: from a clone of the commit to deploy, `dotnet ef migrations list --project src/MyApp --connection '<connection string of production>'` marks `(Pending)` those that the database has not applied, and `dotnet ef migrations script <last applied migration> --project src/MyApp` writes their SQL, with the `dotnet-ef` of `.config/dotnet-tools.json` after `dotnet tool restore`. Keep the connection string between single quotes: between double quotes, the shell reads a `!` or a `$` of the password.

A deployment runs in this order:

1. Apply the migrations of the commit to deploy, with `/app/migrate` of its image. The version that still runs keeps working on the migrated database: a migration adds what the new version needs, such as a table, a nullable column or a column with a default.
2. Deploy the API. The host routes the traffic to it once its health check answers.
3. A migration that removes or renames what the previous version reads waits for the next deployment: deploy first the version that no longer reads it, then remove it.

## The gate of a deployment

A host that deploys each push of `main`, such as Railway, deploys only a commit whose check passed once it waits for the CI of the commit, `.github/workflows/hardslice.yml`: on Railway, the option `Wait for CI` of the service. Check that gate when the host is set up, and after a change of its settings, without a commit that fails on `main`:

1. Give the host an environment of its own for the check, with the settings of production, the wait for the CI included, its own database and its own variables, that deploys a branch of its own, such as `deploy-gate-check`: on Railway, an environment of the project whose service deploys that branch.
2. Push to that branch a commit that fails a test, such as an assertion inverted in a unit test, and open a draft pull request of the branch, never merged, so that the CI runs on its commits. The check fails, and the host must not deploy the commit: its deployment waits or is skipped, and the version that runs in that environment keeps running.
3. Push a commit that reverts it: the check passes, and the host deploys it. Then close the pull request, and remove the branch and the environment.

The commit that fails is written and pushed by a human, never by an agent, which never commits while the check fails: `AGENTS.md` forbids it, and the pre-commit hook refuses it until it is skipped by hand for that branch alone.

## The outbox

An external effect of a command, such as an e-mail or a call to another system, is produced by an after-commit handler, an `IAfterCommitHandler<TEvent>` that its module registers with `AddAfterCommitHandler<TEvent, THandler>("<stable name>")`. The command writes one message per such handler of each event it raises to the table `outbox_messages`, in its own transaction: a command rolled back writes none. Once it has committed, `OutboxPublisher`, a hosted service of `src/MyApp/Shared/Messaging/`, publishes the message to its handler, at least once, with its id as the idempotency key of the effect, and marks it published with what the handler changed. Each instance of the API publishes: two instances never publish a message at the same time, and an instance that stops leaves its messages to another one once their lease ends. An instance that stops after the effect and before the mark publishes it again, so the handler gives its key to the external service when the service accepts one. No order is kept between messages.

| Setting | Default | What it sets |
|---|---|---|
| `Outbox__PollInterval` | `00:00:05` | How often each instance looks for messages, besides the commit of a command of its own that wrote one. |
| `Outbox__Lease` | `00:05:00` | How long an instance holds the messages it reserved. The handler is cancelled at its end, and another instance may publish them. |
| `Outbox__RetryDelay` | `00:00:10` | The delay before the second attempt of a failed message, doubled at each attempt after it. |
| `Outbox__MaxRetryDelay` | `01:00:00` | The longest delay between two attempts. |
| `Outbox__MaxAttempts` | `10` | The attempts of a message before it fails for good. |
| `Outbox__Retention` | `7.00:00:00` | How long a published message is kept before the purge deletes it, at most once an hour. |
| `Outbox__MaxPendingAge` | `00:15:00` | The age of the oldest pending message past which `GET /health/outbox` answers 503. |

An invalid setting stops the start of the application. Every instant of the outbox comes from the clock of the application, never from the database.

A failed attempt is logged as a `Warning` and attempted again after its delay. After the last attempt, the message fails for good: it is logged as an `Error`, with the exception, the stable names of its event and its handler, its id and its attempts, never its payload, so that an error collector set on `Error`, such as Sentry through `ILogger`, receives it. The handler then records the failure, such as an e-mail marked as failed. A message whose event or handler is no longer registered, or whose payload no longer reads, fails for good at its first attempt.

`GET /health/outbox` answers 200 while every message is published in time, and 503 with its description while a message has failed for good, while the oldest pending message was written longer than `Outbox:MaxPendingAge` ago, or while the database is out of reach. Give it to a monitor that alerts, never to the host as the health check of a deployment: `GET /health` stays the one that the host calls. Its description counts the messages and never shows their content.

The payload of a message, the event in JSON, is cleared when the message is published, so a secret that the event carries for its effect, such as the token of a link sent by e-mail, stays in the database only until then. A message that failed for good keeps its payload. Once the cause is fixed, such as a key of the provider renewed, put it back in the queue with its id, from the log line or this query:

```sql
SELECT id, event_name, handler_name, attempts, failed_at, last_error FROM outbox_messages WHERE failed_at IS NOT NULL ORDER BY id;
UPDATE outbox_messages SET failed_at = NULL, attempts = 0, next_attempt_at = written_at, last_error = NULL WHERE id = '<id of the message>';
```

A failed message is never purged until it is requeued, then published.

### Changing an event that has pending messages

Each message stores the stable name of its event, from its `[DomainEventName("<module>.<event>")]`, and the name of its handler, never the names of their .NET types. Before a deployment that changes an event or its handler, count the messages of that name that wait:

```sql
SELECT handler_name, count(*) FROM outbox_messages WHERE event_name = '<stable name>' AND published_at IS NULL GROUP BY handler_name;
```

- Renaming or moving the type of the event or of its handler changes nothing: their names stay.
- Adding a property to the event requires a default value, which a message written before does not have.
- Removing a property changes nothing: the payload of a message written before is read without it.
- Renaming a property, changing its type, or changing what the event means requires a new event under a new name. Keep the former type and its handler until the query above finds no pending message of the former name, then remove them in a later deployment. Never reuse a name for another meaning.
- Renaming the stable name of a handler, or removing a handler, while messages of it wait fails them for good, as an unknown name.


## The OpenAPI document at build time

The API serves its document at `GET /openapi/v1.json`. A client that generates its types from it, such as a web front in the same repository, may need it written to a file at each build instead. Add `Microsoft.Extensions.ApiDescription.Server`, at the version of `Microsoft.AspNetCore.OpenApi`, to `Directory.Packages.props`, then to `src/MyApp/MyApp.csproj`:

```xml
<PropertyGroup>
  <OpenApiDocumentsDirectory>$(MSBuildProjectDirectory)/../../openapi</OpenApiDocumentsDirectory>
</PropertyGroup>
<ItemGroup>
  <PackageReference Include="Microsoft.Extensions.ApiDescription.Server" PrivateAssets="all" />
</ItemGroup>
```

Each build then starts the application, `Program.cs` up to `app.Run()` with a server that listens to nothing, to write `openapi/MyApp.json`. Two protections of the template keep that start out of the way:

- The build after each edit, `dotnet hardslice check --build`, which the hooks of the agents run, passes the MSBuild property `HardSliceCheck=build`, under which `Directory.Build.targets` turns `OpenApiGenerateDocumentsOnBuild` off: the agent reads the errors of its edit without waiting for the start of the application. The check without argument, the CI and the image write the document. A target of the application that generates a client from the document takes `Condition="'$(HardSliceCheck)' != 'build'"` the same way.
- The application started by the build runs in the environment `ApiDocument` (`src/MyApp/Shared/Http/ApiDocumentEnvironment.cs`), without the configuration or the secrets of a deployment. It validates no option at start and starts no hosted service: the outbox, the recurring commands, the health checks, Data Protection and the singletons built at start never reach for the database or a secret, and no error reaches the build. A service that a module registers, and that reads a secret or the network as soon as it is built, checks `builder.Environment.IsApiDocument()` in its registration.

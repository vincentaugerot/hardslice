# Deploying MyApp

The API ships as a container image, built from the `Dockerfile` at the root of the solution. This sheet says what the image holds, what the host gives the container, how the host checks a deployment, and when the migrations of production are applied. The application owns this file, the `Dockerfile` and `.dockerignore`: adapt them to its host, and write its choices here.

## The image

```text
docker build --tag myapp .
docker run --rm --env PORT=8080 --publish 127.0.0.1:8080:8080 myapp
curl http://127.0.0.1:8080/health
```

- The build stage publishes `src/MyApp` in Release with the SDK of .NET 10, from the files at the root that its build reads: `global.json`, `nuget.config` when the solution has one, `Directory.Build.props`, `Directory.Build.targets`, `Directory.HardSlice.props`, `Directory.Packages.props`, `hardslice.json` and `.editorconfig`. The analyzers of HardSlice run as in the check: a violation fails the image too.
- It copies every file that `.dockerignore` lets through, which keeps out the tests, the documentation, the files of the agents, the build output and `appsettings.Development.json`. A project that the API references, added later under `src/`, needs no change. A file that the application reads at run time, such as reference data, is embedded in its assembly or copied to the output by its project.
- The runtime stage is the image of ASP.NET Core. It holds the time zones that `TimeZoneInfo` reads and ICU, which the cultures need: never turn on `InvariantGlobalization`. It adds `libgssapi-krb5-2`, which Npgsql loads to try the GSS encryption of a connection to PostgreSQL: without it, the logs of the container say at each new connection that `libgssapi_krb5.so.2` cannot be loaded. It runs under the user without privileges of the image, in the environment `Production`: neither `appsettings.Development.json` nor the user secrets are read.

## What the host gives the container

| Variable | Value |
|---|---|
| `PORT` | The port on which the API listens, 8080 without it. |
| `ConnectionStrings__Database` | The connection string of the database of production: a secret of the host, never in the repository. |
| `ForwardedHeaders__KnownProxies__0` or `ForwardedHeaders__KnownNetworks__0` | The proxy in front of the API, or the network of the platform in CIDR, from which the API reads the address of the client in `X-Forwarded-For`. Without one, every client shares the window of the proxy in the limit of requests by address (`docs/rules/HS015.md`). |
| `RateLimiting__PermitLimit`, `RateLimiting__WindowSeconds` | The limit of requests by address, 100 per 60 seconds in `src/MyApp/appsettings.json`. |

## The logs

The container writes its logs to the console, for the host to collect. The levels of the section `Logging` of `src/MyApp/appsettings.json` hold in every environment: `Information` for the application, such as the line that the pipeline writes for each command and query, and `Warning` for `Microsoft.AspNetCore`, which would write several lines per request, and for `Microsoft.EntityFrameworkCore.Database.Command`, which would write the SQL of every command sent to the database, those of a recurring command at each cycle included. A failed SQL command is still logged, as an error. To read the SQL for a while, the host sets `Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command` to `Information`, then removes it. The values of the parameters stay hidden, written `?`.

## The health check

`GET /health` answers 200 and `Healthy` once the application has started. Give it to the host as the health check of a deployment, which routes the traffic to a new version only once it answers. It never reads the database: a database out of reach leaves the API up, instead of a host that restarts it for a fault that a restart does not fix. It is open to every caller, a `FallbackPolicy` included, limited by address as every request, and left out of the description of the API. A dependency without which the API serves nothing is checked by `AddHealthChecks()` in `src/MyApp/Shared/Http/ApiHealthCheckServiceCollectionExtensions.cs`, with the reason written here.

## The migrations of production

The application never migrates its database when it starts. The migrations of production are applied from a clone of the commit to deploy, with the `dotnet-ef` of `.config/dotnet-tools.json`, before the API that needs them is deployed:

```text
dotnet tool restore
dotnet ef migrations list --project src/MyApp --connection '<connection string of production>'
dotnet ef database update --project src/MyApp --connection '<connection string of production>'
```

The first command lists the migrations and marks `(Pending)` those that the database has not applied. Read each one before applying it, its SQL included with `dotnet ef migrations script <last applied migration> --project src/MyApp`. Keep the connection string between single quotes: between double quotes, the shell reads a `!` or a `$` of the password.

A deployment runs in this order:

1. Apply the migrations of the commit to deploy. The version that still runs keeps working on the migrated database: a migration adds what the new version needs, such as a table, a nullable column or a column with a default.
2. Deploy the API. The host routes the traffic to it once its health check answers.
3. A migration that removes or renames what the previous version reads waits for the next deployment: deploy first the version that no longer reads it, then remove it.

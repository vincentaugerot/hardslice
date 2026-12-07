# The image of the API (docs/deploying.md): docker build . from the root of the solution, then a container that listens on the port
# that the host gives in PORT, 8080 without it. The application never migrates its database: apply the migrations of production
# before you deploy the API that needs them.

# The SDK builds the solution in Release, with the analyzers of HardSlice on, as the check builds it: a violation fails the image too.
# It reads global.json, nuget.config when the solution has one, the Directory.* files, hardslice.json and .editorconfig at the root,
# and src/: .dockerignore keeps out the tests, the documentation and the files of the agents.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY . .
# Readable by every user: the user of the runtime does not own the files, whatever the permissions of the checkout.
RUN dotnet publish src/MyApp/MyApp.csproj --configuration Release --output /app \
    && chmod -R a+rX /app

# The runtime of ASP.NET Core, which holds the time zones that TimeZoneInfo reads and ICU, for the cultures: never turn on
# InvariantGlobalization. It runs under the user without privileges of the image.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
# libgssapi-krb5-2: Npgsql loads it to try the GSS encryption of each connection to PostgreSQL, and without it .NET writes
# "Cannot load library libgssapi_krb5.so.2" in the logs of the container. The lists of apt are removed with the install.
RUN apt-get update \
    && apt-get install --yes --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app ./
ENV DOTNET_NOLOGO=true \
    DOTNET_CLI_TELEMETRY_OPTOUT=true
USER $APP_UID
EXPOSE 8080
# The port that the host gives in PORT, 8080 without it. GET /health answers 200 once the application has started.
ENTRYPOINT ["/bin/sh", "-c", "ASPNETCORE_HTTP_PORTS=\"${PORT:-8080}\" exec dotnet MyApp.dll"]

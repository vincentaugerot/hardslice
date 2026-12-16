# The image of the runs: the .NET SDK, Claude Code at a pinned version, and nothing of the machine that builds it.
# Stage "agent" is the common base. Stages "generate" and "config" build the starting application of one configuration.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS agent
RUN apt-get update \
    && apt-get install -y --no-install-recommends git python3 ripgrep procps ca-certificates curl libgssapi-krb5-2 docker.io \
    && rm -rf /var/lib/apt/lists/* \
    && useradd --create-home --uid 1500 --shell /bin/bash dev \
    && mkdir -p /work && chown dev:dev /work
USER dev
ENV HOME=/home/dev \
    PATH=/home/dev/.local/bin:/home/dev/.dotnet/tools:/usr/local/sbin:/usr/local/bin:/usr/sbin:/usr/bin:/sbin:/bin \
    DOTNET_CLI_TELEMETRY_OPTOUT=1 DOTNET_NOLOGO=1 DOTNET_GENERATE_ASPNET_CERTIFICATE=false \
    MSBUILDDISABLENODEREUSE=1 DOTNET_CLI_USE_MSBUILD_SERVER=0 \
    DISABLE_AUTOUPDATER=1 DISABLE_TELEMETRY=1 DISABLE_ERROR_REPORTING=1
ARG CLAUDE_VERSION
RUN curl -fsSL https://claude.ai/install.sh | bash -s "$CLAUDE_VERSION" \
    && claude --version \
    && rm -rf /home/dev/.claude /home/dev/.claude.json /home/dev/.cache
WORKDIR /work

# Configuration C as generated from the published packages.
FROM agent AS generate
ARG HARDSLICE_VERSION
RUN dotnet new install "HardSlice.Templates@$HARDSLICE_VERSION" \
    && dotnet new hardslice-api --name RoomBooking --output /work/RoomBooking

# The starting point of one configuration: its files, then a warm restore and build, so that no run starts with a download.
# TEMPLATES=yes installs the item templates that the skills of B and C run. A gets none.
FROM agent AS config
ARG HARDSLICE_VERSION
ARG TEMPLATES
COPY --chown=dev:dev app/ /work/RoomBooking/
RUN if [ "$TEMPLATES" = yes ]; then dotnet new install "HardSlice.Templates@$HARDSLICE_VERSION"; fi
WORKDIR /work/RoomBooking
RUN dotnet tool restore && dotnet build && dotnet build --configuration Release \
    && git config --global user.name dev && git config --global user.email dev@example.com \
    && git config --global init.defaultBranch main \
    && git init --quiet && git add --all && git commit --quiet --message "Initial commit"

# The detector of duplicated code. It reads a copy of the sources and never runs them.
FROM node:22-alpine AS duplication
ARG JSCPD_VERSION
RUN npm install --global "jscpd@$JSCPD_VERSION"

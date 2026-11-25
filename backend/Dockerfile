# syntax=docker/dockerfile:1

# ===== Stage 1: build =====
# The SDK image contains the full .NET compiler toolchain (~800MB+) — everything needed to
# compile, but nothing you want sitting in a shipped container. It only exists in this
# intermediate "build" stage, which never itself becomes the final image.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy ONLY the .csproj files first, then restore, before copying any actual source code.
# This is a deliberate Docker layer-caching trick: Docker caches the result of each
# instruction as its own image "layer". As long as these .csproj files haven't changed,
# Docker reuses the cached "restore" layer instead of re-running it — meaning editing a
# single .cs file won't force a slow NuGet restore on every single build, only a build that
# actually changes a project's dependencies will.
COPY src/Dialogix.Api/Dialogix.Api.csproj src/Dialogix.Api/
COPY src/Dialogix.Domain/Dialogix.Domain.csproj src/Dialogix.Domain/
COPY src/Dialogix.Infrastructure/Dialogix.Infrastructure.csproj src/Dialogix.Infrastructure/
RUN dotnet restore src/Dialogix.Api/Dialogix.Api.csproj

# Now bring in the actual source and publish a Release build. --no-restore skips redoing the
# restore we already cached above.
COPY src/ src/
RUN dotnet publish src/Dialogix.Api/Dialogix.Api.csproj -c Release -o /app/publish --no-restore

# ===== Stage 2: final (runtime) =====
# aspnet:10.0 is the ASP.NET Core *runtime-only* image — no compilers, no SDK, just what's
# needed to run an already-built app. Much smaller, and a smaller attack surface too (fewer
# tools available to an attacker if this container were ever compromised).
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
# Only this one COPY --from=build line actually brings anything from Stage 1 across — the
# entire SDK and all intermediate build artifacts are left behind and never become part of
# this image.
COPY --from=build /app/publish .

# .NET's official container base images are pre-configured (via an environment variable
# baked into the aspnet:10.0 image itself) to listen on port 8080 by default — this EXPOSE
# line doesn't change that; it's purely documentation for anyone reading the Dockerfile (and
# some tooling) about which port the container's application actually uses internally.
EXPOSE 8080

ENTRYPOINT ["dotnet", "Dialogix.Api.dll"]

# API image. Build from the repository root:
#
#   docker build -f docker/api.Dockerfile -t debateleague-api .
#   docker build -f docker/api.Dockerfile --target migrate -t debateleague-migrate .
#
# Targets:
#   final    (default) the API: ASP.NET Core runtime, non-root user, health check.
#   migrate  a one-shot job that applies the EF Core migrations (an efbundle). Migrations are never
#            applied when the API starts; run this as a deployment step before the new API version.

ARG DOTNET_VERSION=9.0

# --- restore (cached until a project file changes) ---------------------------------------------------
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS restore
WORKDIR /src
COPY Directory.Build.props Directory.Packages.props DebateLeague.sln ./
COPY .config/ .config/
COPY DebateLeague.Domain/DebateLeague.Domain.csproj DebateLeague.Domain/
COPY DebateLeague.Application/DebateLeague.Application.csproj DebateLeague.Application/
COPY DebateLeague.Infrastructure/DebateLeague.Infrastructure.csproj DebateLeague.Infrastructure/
COPY DebateLeague.API/DebateLeague.API.csproj DebateLeague.API/
COPY DebateLeague.Tests/DebateLeague.Tests.csproj DebateLeague.Tests/
RUN dotnet restore DebateLeague.API/DebateLeague.API.csproj

# --- publish -----------------------------------------------------------------------------------------
FROM restore AS publish
COPY . .
RUN dotnet publish DebateLeague.API/DebateLeague.API.csproj \
    --configuration Release --no-restore --output /app/publish -p:UseAppHost=false

# --- migration bundle --------------------------------------------------------------------------------
FROM restore AS bundle
COPY . .
RUN dotnet tool restore \
 && dotnet ef migrations bundle \
      --project DebateLeague.Infrastructure --startup-project DebateLeague.API \
      --configuration Release --self-contained --target-runtime linux-x64 \
      --output /out/efbundle --force

FROM mcr.microsoft.com/dotnet/runtime-deps:${DOTNET_VERSION} AS migrate
WORKDIR /app
COPY --from=bundle /out/efbundle ./efbundle
USER $APP_UID
# ConnectionStrings__Default is read from the environment; the bundle takes it through --connection.
ENTRYPOINT ["/bin/sh", "-c", "exec ./efbundle --connection \"$ConnectionStrings__Default\""]

# --- runtime -----------------------------------------------------------------------------------------
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Non-root (the base image ships the "app" user), listening on an unprivileged port.
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_gcServer=0
EXPOSE 8080

# The runtime image has no curl or wget, so probe with bash's /dev/tcp.
HEALTHCHECK --interval=15s --timeout=5s --start-period=30s --retries=3 \
  CMD ["bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/8080 && printf 'GET /health/live HTTP/1.0\\r\\nHost: localhost\\r\\n\\r\\n' >&3 && head -n1 <&3 | grep -q ' 200 '"]

ENTRYPOINT ["dotnet", "DebateLeague.API.dll"]

# Nirengi API — multi-stage, küçük runtime imajı
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props Nirengi.sln ./
COPY src/Nirengi.Core/Nirengi.Core.csproj src/Nirengi.Core/
COPY src/Nirengi.Infrastructure/Nirengi.Infrastructure.csproj src/Nirengi.Infrastructure/
COPY src/Nirengi.Api/Nirengi.Api.csproj src/Nirengi.Api/

RUN dotnet restore src/Nirengi.Api/Nirengi.Api.csproj

COPY src/Nirengi.Core/ src/Nirengi.Core/
COPY src/Nirengi.Infrastructure/ src/Nirengi.Infrastructure/
COPY src/Nirengi.Api/ src/Nirengi.Api/

RUN dotnet publish src/Nirengi.Api/Nirengi.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

USER root
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/* \
    && adduser --disabled-password --gecos "" appuser \
    && chown -R appuser /app
USER appuser

COPY --from=build /app/publish .

EXPOSE 8080
HEALTHCHECK --interval=15s --timeout=5s --start-period=20s --retries=5 \
  CMD curl -fsS http://127.0.0.1:8080/health/live || exit 1

ENTRYPOINT ["dotnet", "Nirengi.Api.dll"]

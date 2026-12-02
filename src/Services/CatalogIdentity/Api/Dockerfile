# syntax=docker/dockerfile:1
# Build context must be the repository root (see deploy/docker-compose.yml).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props .
COPY src/BuildingBlocks/Contracts/EventBooking.BuildingBlocks.Contracts.csproj src/BuildingBlocks/Contracts/
COPY src/BuildingBlocks/Observability/EventBooking.BuildingBlocks.Observability.csproj src/BuildingBlocks/Observability/
COPY src/Services/CatalogIdentity/Domain/EventBooking.CatalogIdentity.Domain.csproj src/Services/CatalogIdentity/Domain/
COPY src/Services/CatalogIdentity/Application/EventBooking.CatalogIdentity.Application.csproj src/Services/CatalogIdentity/Application/
COPY src/Services/CatalogIdentity/Infrastructure/EventBooking.CatalogIdentity.Infrastructure.csproj src/Services/CatalogIdentity/Infrastructure/
COPY src/Services/CatalogIdentity/Api/EventBooking.CatalogIdentity.Api.csproj src/Services/CatalogIdentity/Api/
RUN dotnet restore src/Services/CatalogIdentity/Api/EventBooking.CatalogIdentity.Api.csproj

COPY src/BuildingBlocks src/BuildingBlocks
COPY src/Services/CatalogIdentity src/Services/CatalogIdentity
RUN dotnet publish src/Services/CatalogIdentity/Api/EventBooking.CatalogIdentity.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
RUN useradd -m appuser
COPY --from=build /app .
USER appuser
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "EventBooking.CatalogIdentity.Api.dll"]

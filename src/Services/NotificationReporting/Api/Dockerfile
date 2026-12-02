# syntax=docker/dockerfile:1
# Build context must be the repository root (see deploy/docker-compose.yml).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props .
COPY src/BuildingBlocks/Contracts/EventBooking.BuildingBlocks.Contracts.csproj src/BuildingBlocks/Contracts/
COPY src/BuildingBlocks/Observability/EventBooking.BuildingBlocks.Observability.csproj src/BuildingBlocks/Observability/
COPY src/Services/NotificationReporting/Domain/EventBooking.NotificationReporting.Domain.csproj src/Services/NotificationReporting/Domain/
COPY src/Services/NotificationReporting/Application/EventBooking.NotificationReporting.Application.csproj src/Services/NotificationReporting/Application/
COPY src/Services/NotificationReporting/Infrastructure/EventBooking.NotificationReporting.Infrastructure.csproj src/Services/NotificationReporting/Infrastructure/
COPY src/Services/NotificationReporting/Api/EventBooking.NotificationReporting.Api.csproj src/Services/NotificationReporting/Api/
RUN dotnet restore src/Services/NotificationReporting/Api/EventBooking.NotificationReporting.Api.csproj

COPY src/BuildingBlocks src/BuildingBlocks
COPY src/Services/NotificationReporting src/Services/NotificationReporting
RUN dotnet publish src/Services/NotificationReporting/Api/EventBooking.NotificationReporting.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
RUN useradd -m appuser
COPY --from=build /app .
USER appuser
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "EventBooking.NotificationReporting.Api.dll"]

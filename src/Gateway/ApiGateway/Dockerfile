# syntax=docker/dockerfile:1
# Build context must be the repository root (see deploy/docker-compose.yml).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props .
COPY src/BuildingBlocks/Observability/EventBooking.BuildingBlocks.Observability.csproj src/BuildingBlocks/Observability/
COPY src/BuildingBlocks/Contracts/EventBooking.BuildingBlocks.Contracts.csproj src/BuildingBlocks/Contracts/
COPY src/Gateway/ApiGateway/EventBooking.Gateway.csproj src/Gateway/ApiGateway/
RUN dotnet restore src/Gateway/ApiGateway/EventBooking.Gateway.csproj

COPY src/BuildingBlocks src/BuildingBlocks
COPY src/Gateway/ApiGateway src/Gateway/ApiGateway
RUN dotnet publish src/Gateway/ApiGateway/EventBooking.Gateway.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
RUN useradd -m appuser
COPY --from=build /app .
USER appuser
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "EventBooking.Gateway.dll"]

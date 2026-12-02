# syntax=docker/dockerfile:1
# Build context must be the repository root (see deploy/docker-compose.yml).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props .
COPY src/BuildingBlocks/Contracts/EventBooking.BuildingBlocks.Contracts.csproj src/BuildingBlocks/Contracts/
COPY src/BuildingBlocks/Observability/EventBooking.BuildingBlocks.Observability.csproj src/BuildingBlocks/Observability/
COPY src/Services/Payment/Domain/EventBooking.Payment.Domain.csproj src/Services/Payment/Domain/
COPY src/Services/Payment/Application/EventBooking.Payment.Application.csproj src/Services/Payment/Application/
COPY src/Services/Payment/Infrastructure/EventBooking.Payment.Infrastructure.csproj src/Services/Payment/Infrastructure/
COPY src/Services/Payment/Api/EventBooking.Payment.Api.csproj src/Services/Payment/Api/
RUN dotnet restore src/Services/Payment/Api/EventBooking.Payment.Api.csproj

COPY src/BuildingBlocks src/BuildingBlocks
COPY src/Services/Payment src/Services/Payment
RUN dotnet publish src/Services/Payment/Api/EventBooking.Payment.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
RUN useradd -m appuser
COPY --from=build /app .
USER appuser
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "EventBooking.Payment.Api.dll"]

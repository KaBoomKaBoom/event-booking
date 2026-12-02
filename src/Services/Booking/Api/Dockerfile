# syntax=docker/dockerfile:1
# Build context must be the repository root (see deploy/docker-compose.yml).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props .
COPY src/BuildingBlocks/Contracts/EventBooking.BuildingBlocks.Contracts.csproj src/BuildingBlocks/Contracts/
COPY src/BuildingBlocks/Observability/EventBooking.BuildingBlocks.Observability.csproj src/BuildingBlocks/Observability/
COPY src/Services/Booking/Domain/EventBooking.Booking.Domain.csproj src/Services/Booking/Domain/
COPY src/Services/Booking/Application/EventBooking.Booking.Application.csproj src/Services/Booking/Application/
COPY src/Services/Booking/Infrastructure/EventBooking.Booking.Infrastructure.csproj src/Services/Booking/Infrastructure/
COPY src/Services/Booking/Api/EventBooking.Booking.Api.csproj src/Services/Booking/Api/
RUN dotnet restore src/Services/Booking/Api/EventBooking.Booking.Api.csproj

COPY src/BuildingBlocks src/BuildingBlocks
COPY src/Services/Booking src/Services/Booking
RUN dotnet publish src/Services/Booking/Api/EventBooking.Booking.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
RUN useradd -m appuser
COPY --from=build /app .
USER appuser
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "EventBooking.Booking.Api.dll"]

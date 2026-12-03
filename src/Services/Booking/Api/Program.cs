using EventBooking.BuildingBlocks.Observability;
using EventBooking.Booking.Api.ExceptionHandling;
using EventBooking.Booking.Application.Abstractions;
using EventBooking.Booking.Application.Bookings;
using EventBooking.Booking.Infrastructure.ExternalClients;
using EventBooking.Booking.Infrastructure.Health;
using EventBooking.Booking.Infrastructure.Notifications;
using EventBooking.Booking.Infrastructure.Persistence;
using EventBooking.Booking.Infrastructure.Qr;
using EventBooking.Booking.Infrastructure.Repositories;
using EventBooking.Booking.Infrastructure.Workers;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddServiceObservabilityLogging();
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddServiceObservability();
builder.Services.AddInternalServiceCredentials(builder.Configuration);

builder.Services
    .AddAuthentication(ForwardedIdentityAuthenticationOptions.SchemeName)
    .AddScheme<ForwardedIdentityAuthenticationOptions, ForwardedIdentityAuthenticationHandler>(ForwardedIdentityAuthenticationOptions.SchemeName, _ => { });
builder.Services.AddAuthorization();

builder.Services.Configure<ReservationOptions>(builder.Configuration.GetSection(ReservationOptions.SectionName));
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));

builder.Services.AddDbContext<BookingDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("BookingDb")));

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddScoped<IBookingRepository, EfBookingRepository>();
builder.Services.AddScoped<IInventoryRepository, EfInventoryRepository>();
builder.Services.AddScoped<INotificationOutboxWriter, EfNotificationOutboxWriter>();
builder.Services.AddSingleton<IQrCodeGenerator, GuidQrCodeGenerator>();
builder.Services.AddSingleton<IReservationConfiguration, ReservationConfiguration>();
builder.Services.AddScoped<BookingFacade>();

builder.Services.AddInternalRestClient<ICatalogEventClient, CatalogEventClient>(builder.Configuration, "ServiceCredentials:CatalogBaseUrl");
builder.Services.AddInternalRestClient<ICatalogUserClient, CatalogUserClient>(builder.Configuration, "ServiceCredentials:CatalogBaseUrl");
builder.Services.AddInternalRestClient<IPaymentClient, PaymentClient>(builder.Configuration, "ServiceCredentials:PaymentBaseUrl");

builder.Services.AddHostedService<RabbitMqNotificationOutboxPublisher>();
builder.Services.AddHostedService<ReservationExpiryWorker>();

builder.Services.AddHealthChecks()
    .AddCheck<PostgresHealthCheck>("postgres", tags: [ServiceObservabilityExtensions.ReadinessTag])
    .AddCheck<RabbitMqHealthCheck>("rabbitmq", tags: [ServiceObservabilityExtensions.ReadinessTag]);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<BookingDbContext>();
    dbContext.Database.Migrate();
}

app.UseServiceObservability();
app.UseBookingExceptionHandling();
app.UseServiceCredentialValidation();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapServiceHealthEndpoints();

app.Run();

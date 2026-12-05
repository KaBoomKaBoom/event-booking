using EventBooking.BuildingBlocks.Observability;
using EventBooking.NotificationReporting.Api.ExceptionHandling;
using EventBooking.NotificationReporting.Application.Abstractions;
using EventBooking.NotificationReporting.Application.Events;
using EventBooking.NotificationReporting.Application.Notifications;
using EventBooking.NotificationReporting.Application.Preferences;
using EventBooking.NotificationReporting.Application.Reporting;
using EventBooking.NotificationReporting.Domain.Notifications;
using EventBooking.NotificationReporting.Infrastructure.ExternalClients;
using EventBooking.NotificationReporting.Infrastructure.Health;
using EventBooking.NotificationReporting.Infrastructure.Notifications;
using EventBooking.NotificationReporting.Infrastructure.Persistence;
using EventBooking.NotificationReporting.Infrastructure.Repositories;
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

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));

builder.Services.AddDbContext<NotificationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("NotificationDb")));

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddScoped<INotificationPreferencesRepository, EfNotificationPreferencesRepository>();
builder.Services.AddScoped<INotificationDeliveryRepository, EfNotificationDeliveryRepository>();
builder.Services.AddScoped<IProcessedMessageStore, EfProcessedMessageStore>();
builder.Services.AddScoped<ISalesProjectionRepository, EfSalesProjectionRepository>();
builder.Services.AddScoped<IAttendanceProjectionRepository, EfAttendanceProjectionRepository>();

builder.Services.AddSingleton<NotificationCreator, EmailNotificationCreator>();
builder.Services.AddSingleton<NotificationCreator, SmsNotificationCreator>();
builder.Services.AddSingleton<NotificationCreator, PushNotificationCreator>();
builder.Services.AddSingleton<NotificationCreator, InAppNotificationCreator>();
builder.Services.AddSingleton<INotificationSender, SimulatedNotificationSender>();

builder.Services.AddInternalRestClient<ICatalogUserClient, CatalogUserClient>(builder.Configuration, "ServiceCredentials:CatalogBaseUrl");
builder.Services.AddInternalRestClient<ICatalogEventClient, CatalogEventClient>(builder.Configuration, "ServiceCredentials:CatalogBaseUrl");
builder.Services.AddInternalRestClient<IBookingLookupClient, BookingLookupClient>(builder.Configuration, "ServiceCredentials:BookingBaseUrl");

builder.Services.AddScoped<INotificationEventSubscriber, NotificationSendingSubscriber>();
builder.Services.AddScoped<INotificationEventSubscriber, ReportingSubscriber>();
builder.Services.AddScoped<INotificationEventSubscriber, AuditSubscriber>();
builder.Services.AddScoped<INotificationEventSubscriber, BookingCascadeSubscriber>();
builder.Services.AddScoped<NotificationEventPublisher>();
builder.Services.AddScoped<NotificationMessageProcessor>();

builder.Services.AddScoped<GetPreferencesHandler>();
builder.Services.AddScoped<UpdatePreferencesHandler>();
builder.Services.AddScoped<GetSalesReportHandler>();
builder.Services.AddScoped<GetAttendanceReportHandler>();
builder.Services.AddScoped<GetMyNotificationsHandler>();
builder.Services.AddScoped<GetUnreadCountHandler>();
builder.Services.AddScoped<MarkNotificationReadHandler>();
builder.Services.AddScoped<MarkAllReadHandler>();

builder.Services.AddHostedService<RabbitMqNotificationConsumer>();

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
    var dbContext = scope.ServiceProvider.GetRequiredService<NotificationDbContext>();
    dbContext.Database.Migrate();
}

app.UseServiceObservability();
app.UseNotificationExceptionHandling();
app.UseServiceCredentialValidation();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapServiceHealthEndpoints();

app.Run();

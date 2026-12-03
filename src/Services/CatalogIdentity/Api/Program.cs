using EventBooking.BuildingBlocks.Observability;
using EventBooking.CatalogIdentity.Api.ExceptionHandling;
using EventBooking.CatalogIdentity.Application.Abstractions;
using EventBooking.CatalogIdentity.Application.Events.Commands;
using EventBooking.CatalogIdentity.Application.Events.Queries;
using EventBooking.CatalogIdentity.Application.Festivals.Commands;
using EventBooking.CatalogIdentity.Application.Festivals.Queries;
using EventBooking.CatalogIdentity.Application.Users.Commands;
using EventBooking.CatalogIdentity.Application.Users.Queries;
using EventBooking.CatalogIdentity.Infrastructure.Auth;
using EventBooking.CatalogIdentity.Infrastructure.Caching;
using EventBooking.CatalogIdentity.Infrastructure.Health;
using EventBooking.CatalogIdentity.Infrastructure.Notifications;
using EventBooking.CatalogIdentity.Infrastructure.Persistence;
using EventBooking.CatalogIdentity.Infrastructure.Repositories;
using EventBooking.CatalogIdentity.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.AddServiceObservabilityLogging();
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddServiceObservability();
builder.Services.AddInternalServiceCredentials(builder.Configuration);

// --- Persistence ---------------------------------------------------------------------------------
builder.Services.AddDbContext<CatalogDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("CatalogDb")));
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();

builder.Services.AddScoped<IUserRepository, EfUserRepository>();
builder.Services.AddScoped<ISessionRepository, EfSessionRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, EfRefreshTokenRepository>();
builder.Services.AddScoped<IFestivalRepository, EfFestivalRepository>();

// Proxy chain (docs/implementation/17-design-patterns.md #3): Ef adapter -> Redis cache-aside proxy ->
// ownership-authorizing protection proxy, the last of which is what every handler actually sees.
builder.Services.AddScoped<IEventRepository>(sp =>
{
    var ef = new EfEventRepository(sp.GetRequiredService<CatalogDbContext>());
    var caching = new CachingEventRepositoryProxy(ef, sp.GetRequiredService<IConnectionMultiplexer>());
    return new AuthorizingEventRepositoryProxy(caching);
});

// --- Redis ----------------------------------------------------------------------------------------
builder.Services.AddSingleton<IConnectionMultiplexer>(_ =>
    ConnectionMultiplexer.Connect(builder.Configuration["Redis:ConnectionString"] ?? "localhost:6379"));

// --- RabbitMQ notification outbox publisher --------------------------------------------------------
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));
builder.Services.Configure<CsrfAllowedOriginsOptions>(builder.Configuration.GetSection("Cors"));
builder.Services.AddScoped<INotificationOutboxWriter, EfNotificationOutboxWriter>();
builder.Services.AddHostedService<RabbitMqNotificationOutboxPublisher>();

// --- Security/auth ----------------------------------------------------------------------------------
builder.Services.AddScoped<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddScoped<IOpaqueTokenGenerator, OpaqueTokenGenerator>();
builder.Services.AddSingleton<IClock, EventBooking.CatalogIdentity.Infrastructure.Security.SystemClock>();

builder.Services
    .AddAuthentication(SessionCookieAuthenticationOptions.SchemeName)
    .AddScheme<SessionCookieAuthenticationOptions, SessionCookieAuthenticationHandler>(SessionCookieAuthenticationOptions.SchemeName, _ => { });
builder.Services.AddAuthorization();

// --- Application handlers --------------------------------------------------------------------------
builder.Services.AddScoped<RegisterUserHandler>();
builder.Services.AddScoped<LoginHandler>();
builder.Services.AddScoped<RefreshSessionHandler>();
builder.Services.AddScoped<LogoutHandler>();
builder.Services.AddScoped<ApproveOrganizerHandler>();
builder.Services.AddScoped<SearchUsersHandler>();
builder.Services.AddScoped<ValidateSessionHandler>();
builder.Services.AddScoped<GetUserSummaryHandler>();

builder.Services.AddScoped<CreateEventHandler>();
builder.Services.AddScoped<UpdateEventDraftHandler>();
builder.Services.AddScoped<PublishEventHandler>();
builder.Services.AddScoped<CancelEventHandler>();
builder.Services.AddScoped<CloneEventHandler>();
builder.Services.AddScoped<BrowseEventsHandler>();
builder.Services.AddScoped<GetEventDetailHandler>();
builder.Services.AddScoped<MyEventsHandler>();

builder.Services.AddScoped<CreateFestivalHandler>();
builder.Services.AddScoped<AddEventToFestivalHandler>();
builder.Services.AddScoped<BrowseFestivalsHandler>();
builder.Services.AddScoped<GetFestivalDetailHandler>();
builder.Services.AddScoped<MyFestivalsHandler>();

builder.Services.AddHealthChecks()
    .AddCheck<PostgresHealthCheck>("postgres", tags: [ServiceObservabilityExtensions.ReadinessTag])
    .AddCheck<RedisHealthCheck>("redis", tags: [ServiceObservabilityExtensions.ReadinessTag])
    .AddCheck<RabbitMqHealthCheck>("rabbitmq", tags: [ServiceObservabilityExtensions.ReadinessTag]);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Applies pending migrations on startup so no manual database step is ever required (CLAUDE.md
// Quality gates #3). Safe to run on every instance: EF Core's migration history table serializes this.
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();
    dbContext.Database.Migrate();
    await CatalogDataSeeder.SeedAsync(dbContext, app.Configuration, scope.ServiceProvider.GetRequiredService<IPasswordHasher>());
}

app.UseServiceObservability();
app.UseServiceCredentialValidation();
app.UseHttpsRedirection();
app.UseCatalogExceptionHandling();
app.UseAuthentication();
app.UseCsrfProtection();
app.UseAuthorization();

app.MapControllers();
app.MapServiceHealthEndpoints();

app.Run();

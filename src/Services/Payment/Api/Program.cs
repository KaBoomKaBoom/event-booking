using EventBooking.BuildingBlocks.Observability;
using EventBooking.Payment.Api.ExceptionHandling;
using EventBooking.Payment.Application.Abstractions;
using EventBooking.Payment.Application.Payments;
using EventBooking.Payment.Application.Promotions;
using EventBooking.Payment.Domain.Providers;
using EventBooking.Payment.Infrastructure.ExternalClients;
using EventBooking.Payment.Infrastructure.Health;
using EventBooking.Payment.Infrastructure.Persistence;
using EventBooking.Payment.Infrastructure.Pricing;
using EventBooking.Payment.Infrastructure.Providers;
using EventBooking.Payment.Infrastructure.Providers.BankTransfer;
using EventBooking.Payment.Infrastructure.Providers.Card;
using EventBooking.Payment.Infrastructure.Providers.PayPal;
using EventBooking.Payment.Infrastructure.Repositories;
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

builder.Services.Configure<PricingOptions>(builder.Configuration.GetSection(PricingOptions.SectionName));
builder.Services.Configure<ProviderSimulationOptions>(builder.Configuration.GetSection(ProviderSimulationOptions.SectionName));

builder.Services.AddDbContext<PaymentDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("PaymentDb")));

builder.Services.AddSingleton<IClock, SystemClock>();
builder.Services.AddScoped<IUnitOfWork, EfUnitOfWork>();
builder.Services.AddScoped<IPromoCodeRepository, EfPromoCodeRepository>();
builder.Services.AddScoped<IPromoUsageRepository, EfPromoUsageRepository>();
builder.Services.AddScoped<IQuoteRepository, EfQuoteRepository>();
builder.Services.AddScoped<IPaymentRepository, EfPaymentRepository>();
builder.Services.AddScoped<IRefundRepository, EfRefundRepository>();
builder.Services.AddScoped<IReceiptRepository, EfReceiptRepository>();
builder.Services.AddSingleton<IPricingConfiguration, PricingConfiguration>();

builder.Services.AddSingleton<SimulatedCardSdkClient>();
builder.Services.AddSingleton<SimulatedPayPalSdkClient>();
builder.Services.AddSingleton<SimulatedBankTransferSdkClient>();
builder.Services.AddSingleton<IPaymentProviderFactory, CardPaymentProviderFactory>();
builder.Services.AddSingleton<IPaymentProviderFactory, PayPalPaymentProviderFactory>();
builder.Services.AddSingleton<IPaymentProviderFactory, BankTransferPaymentProviderFactory>();
builder.Services.AddSingleton<IPaymentProviderFactoryResolver, PaymentProviderFactoryResolver>();

builder.Services.AddScoped<GetQuoteHandler>();
builder.Services.AddScoped<ValidatePromoCodeHandler>();
builder.Services.AddScoped<CreatePaymentHandler>();
builder.Services.AddScoped<RefundPaymentHandler>();
builder.Services.AddScoped<CreatePromoCodeHandler>();
builder.Services.AddScoped<ListPromoCodesHandler>();

builder.Services.AddInternalRestClient<ICatalogEventClient, CatalogEventClient>(builder.Configuration, "ServiceCredentials:CatalogBaseUrl");

builder.Services.AddHealthChecks()
    .AddCheck<PostgresHealthCheck>("postgres", tags: [ServiceObservabilityExtensions.ReadinessTag]);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<PaymentDbContext>();
    dbContext.Database.Migrate();
}

app.UseServiceObservability();
app.UsePaymentExceptionHandling();
app.UseServiceCredentialValidation();
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapServiceHealthEndpoints();

app.Run();

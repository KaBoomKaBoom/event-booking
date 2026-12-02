using EventBooking.BuildingBlocks.Observability;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddServiceObservability();
builder.Services.AddInternalServiceCredentials(builder.Configuration);

// Infrastructure composition (EF Core DbContext, RabbitMQ notification consumer, simulated
// email/SMS/push providers, Catalog/Booking/Payment internal REST clients, report exporters) is added
// here in later implementation phases. See docs/components/notification-reporting-service.md for current status.

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseServiceObservability();
app.UseServiceCredentialValidation();
app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();
app.MapServiceHealthEndpoints();

app.Run();

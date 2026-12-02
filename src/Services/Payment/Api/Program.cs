using EventBooking.BuildingBlocks.Observability;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddServiceObservability();

// Infrastructure composition (EF Core DbContext, payment provider adapter factories, promo-usage
// idempotency records) is added here in later implementation phases. See
// docs/components/payment-service.md for current status.

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseServiceObservability();
app.UseHttpsRedirection();
app.UseAuthorization();

app.MapControllers();
app.MapServiceHealthEndpoints();

app.Run();

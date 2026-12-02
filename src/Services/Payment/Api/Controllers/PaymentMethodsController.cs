using EventBooking.Payment.Api.Contracts;
using EventBooking.Payment.Domain.Providers;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.Payment.Api.Controllers;

/// <summary>
/// Public, anonymous-safe listing of supported provider families (09-payment-service.md
/// "GET /api/payment-methods"). No identity is needed or returned here.
/// </summary>
[ApiController]
[Route("api/payment-methods")]
public sealed class PaymentMethodsController : ControllerBase
{
    [HttpGet]
    public ActionResult<List<PaymentMethodResponse>> List() =>
        Ok(Enum.GetValues<ProviderFamily>().Select(f => new PaymentMethodResponse(f.ToString(), f.ToString())).ToList());
}

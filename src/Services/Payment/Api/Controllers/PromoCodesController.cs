using System.Security.Claims;
using EventBooking.BuildingBlocks.Observability;
using EventBooking.Payment.Api.Contracts;
using EventBooking.Payment.Application.Promotions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBooking.Payment.Api.Controllers;

/// <summary>
/// Organizer-facing promo-code authoring (09-payment-service.md: "Organizers use POST/GET
/// /api/promo-codes within their event ownership scope"). Caller identity comes from the
/// Gateway-forwarded headers (ForwardedIdentityAuthenticationHandler); ownership of the target event
/// is rechecked here against Catalog, not assumed from the role claim alone (CLAUDE.md "Gateway
/// authentication does not replace service-level authorization").
/// </summary>
[ApiController]
[Route("api/promo-codes")]
[Authorize(AuthenticationSchemes = ForwardedIdentityAuthenticationOptions.SchemeName, Roles = "Organizer,Administrator")]
public sealed class PromoCodesController(CreatePromoCodeHandler createHandler, ListPromoCodesHandler listHandler) : ControllerBase
{
    private Guid CallerId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    private string CallerRole => User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

    [HttpPost]
    public async Task<ActionResult<PromoCodeIdResponse>> CreateAsync(CreatePromoCodeRequest request, CancellationToken cancellationToken)
    {
        var result = await createHandler.HandleAsync(
            new CreatePromoCodeCommand(
                CallerId, CallerRole, request.Code, request.DiscountType, request.PercentageValue,
                request.FixedAmountValue, request.FixedAmountCurrency, request.EventId, request.StartsAt,
                request.EndsAt, request.MaxUses),
            cancellationToken);

        return Ok(new PromoCodeIdResponse(result.PromoCodeId));
    }

    [HttpGet]
    public async Task<ActionResult<List<PromoCodeResponse>>> ListAsync([FromQuery] Guid eventId, CancellationToken cancellationToken)
    {
        var results = await listHandler.HandleAsync(new ListPromoCodesQuery(CallerId, CallerRole, eventId), cancellationToken);

        return Ok(results.Select(p => new PromoCodeResponse(
            p.PromoCodeId, p.Code, p.DiscountType, p.PercentageValue, p.FixedAmountValue, p.FixedAmountCurrency,
            p.EventId, p.StartsAt, p.EndsAt, p.Active, p.MaxUses, p.ConsumedUses)).ToList());
    }
}

using EventBooking.BuildingBlocks.Contracts;
using EventBooking.BuildingBlocks.Observability;
using EventBooking.CatalogIdentity.Application.Common;
using EventBooking.CatalogIdentity.Domain.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace EventBooking.CatalogIdentity.Api.ExceptionHandling;

/// <summary>
/// Maps Application/Domain exceptions to the shared <see cref="ProblemResponse"/> shape and the status
/// codes mandated by CLAUDE.md "Security rules" (401/403/404/409 depending on failure kind).
/// </summary>
public sealed class CatalogExceptionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ICorrelationIdAccessor correlationIdAccessor)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            var (status, code) = ex switch
            {
                ValidationFailedException => (StatusCodes.Status400BadRequest, "validation_failed"),
                AuthenticationFailedException or AccountLockedOutException => (StatusCodes.Status401Unauthorized, "unauthorized"),
                ForbiddenException => (StatusCodes.Status403Forbidden, "forbidden"),
                NotFoundException => (StatusCodes.Status404NotFound, "not_found"),
                ConflictException or DomainValidationException or InvalidStateTransitionException => (StatusCodes.Status409Conflict, "conflict"),
                OwnershipViolationException => (StatusCodes.Status403Forbidden, "forbidden"),
                _ => (0, string.Empty),
            };

            if (status == 0)
            {
                throw;
            }

            var problem = new ProblemResponse(
                Type: $"https://httpstatuses.io/{status}",
                Title: ex.Message,
                Status: status,
                Code: code,
                Detail: ex.Message,
                TraceId: context.TraceIdentifier,
                CorrelationId: correlationIdAccessor.CorrelationId);

            context.Response.StatusCode = status;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(problem);
        }
    }
}

public static class CatalogExceptionMiddlewareExtensions
{
    public static IApplicationBuilder UseCatalogExceptionHandling(this IApplicationBuilder app) =>
        app.UseMiddleware<CatalogExceptionMiddleware>();
}

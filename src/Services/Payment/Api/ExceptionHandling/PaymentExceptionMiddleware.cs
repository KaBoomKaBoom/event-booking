using EventBooking.BuildingBlocks.Contracts;
using EventBooking.BuildingBlocks.Observability;
using EventBooking.Payment.Application.Common;
using EventBooking.Payment.Domain.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace EventBooking.Payment.Api.ExceptionHandling;

/// <summary>Maps Application/Domain exceptions to the shared ProblemResponse shape (CLAUDE.md "Security rules").</summary>
public sealed class PaymentExceptionMiddleware(RequestDelegate next)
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
                ValidationFailedException or DomainValidationException => (StatusCodes.Status400BadRequest, "validation_failed"),
                ResourceNotFoundException => (StatusCodes.Status404NotFound, "not_found"),
                ForbiddenException => (StatusCodes.Status403Forbidden, "forbidden"),
                ConflictException or InvalidStateTransitionException => (StatusCodes.Status409Conflict, "conflict"),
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

public static class PaymentExceptionMiddlewareExtensions
{
    public static IApplicationBuilder UsePaymentExceptionHandling(this IApplicationBuilder app) =>
        app.UseMiddleware<PaymentExceptionMiddleware>();
}

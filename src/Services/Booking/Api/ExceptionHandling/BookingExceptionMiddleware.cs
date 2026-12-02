using EventBooking.BuildingBlocks.Contracts;
using EventBooking.BuildingBlocks.Observability;
using EventBooking.Booking.Application.Common;
using EventBooking.Booking.Domain.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace EventBooking.Booking.Api.ExceptionHandling;

/// <summary>Maps Application/Domain exceptions to the shared ProblemResponse shape (CLAUDE.md "Security rules").</summary>
public sealed class BookingExceptionMiddleware(RequestDelegate next, ICorrelationIdAccessor correlationIdAccessor)
{
    public async Task InvokeAsync(HttpContext context)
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
                ForbiddenException => (StatusCodes.Status403Forbidden, "forbidden"),
                ResourceNotFoundException => (StatusCodes.Status404NotFound, "not_found"),
                ConflictException or InvalidStateTransitionException or InventoryConflictException or ConcurrencyConflictException
                    => (StatusCodes.Status409Conflict, "conflict"),
                DependencyUnavailableException => (StatusCodes.Status503ServiceUnavailable, "dependency_unavailable"),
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

public static class BookingExceptionMiddlewareExtensions
{
    public static IApplicationBuilder UseBookingExceptionHandling(this IApplicationBuilder app) =>
        app.UseMiddleware<BookingExceptionMiddleware>();
}

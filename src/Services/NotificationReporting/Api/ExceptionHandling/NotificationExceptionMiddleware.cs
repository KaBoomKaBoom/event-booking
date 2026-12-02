using EventBooking.BuildingBlocks.Contracts;
using EventBooking.BuildingBlocks.Observability;
using EventBooking.NotificationReporting.Application.Common;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace EventBooking.NotificationReporting.Api.ExceptionHandling;

public sealed class NotificationExceptionMiddleware(RequestDelegate next)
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
                ForbiddenException => (StatusCodes.Status403Forbidden, "forbidden"),
                ResourceNotFoundException => (StatusCodes.Status404NotFound, "not_found"),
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

public static class NotificationExceptionMiddlewareExtensions
{
    public static IApplicationBuilder UseNotificationExceptionHandling(this IApplicationBuilder app) =>
        app.UseMiddleware<NotificationExceptionMiddleware>();
}

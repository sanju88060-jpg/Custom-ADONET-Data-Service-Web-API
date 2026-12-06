using System.Net;
using System.Text.Json;
using CustomAdoNetDataService.Exceptions;
using Microsoft.Data.SqlClient;

namespace CustomAdoNetDataService.Middleware;

public sealed class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception while processing request {Path}", context.Request.Path);
            await WriteErrorResponseAsync(context, ex);
        }
    }

    private static async Task WriteErrorResponseAsync(HttpContext context, Exception exception)
    {
        (HttpStatusCode statusCode, string message) = exception switch
        {
            ArgumentException argEx => (HttpStatusCode.BadRequest, argEx.Message),
            NotFoundException notFoundEx => (HttpStatusCode.NotFound, notFoundEx.Message),
            InsufficientStockException stockEx => (HttpStatusCode.BadRequest, stockEx.Message),
            ConflictException conflictEx => (HttpStatusCode.Conflict, conflictEx.Message),
            SqlException sqlEx when sqlEx.Number == 2627 || sqlEx.Number == 2601 =>
                (HttpStatusCode.Conflict, "A duplicate record constraint was violated."),
            SqlException =>
                (HttpStatusCode.InternalServerError, "A database error occurred while processing the request."),
            _ =>
                (HttpStatusCode.InternalServerError, "An unexpected internal error occurred.")
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var payload = JsonSerializer.Serialize(new
        {
            statusCode = (int)statusCode,
            error = statusCode.ToString(),
            message
        });

        await context.Response.WriteAsync(payload);
    }
}

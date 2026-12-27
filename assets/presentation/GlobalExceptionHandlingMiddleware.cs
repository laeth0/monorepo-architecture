using System.Diagnostics;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Presentation.Middleware;

internal sealed class GlobalExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;

    public GlobalExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionHandlingMiddleware> logger)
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
        catch (Exception exception) when (
            context.RequestAborted.IsCancellationRequested &&
            exception is OperationCanceledException or IOException)
        {
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
            }
        }
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
            {
                LogUnexpectedException(context, exception);
                context.Abort();
                return;
            }

            context.Response.Clear();
            var problem = exception switch
            {
                ValidationException validationException => CreateValidationProblem(validationException),
                BadHttpRequestException badRequest => new ProblemDetails { Status = badRequest.StatusCode },
                _ => CreateUnexpectedProblem(context, exception)
            };

            if (context.RequestAborted.IsCancellationRequested)
            {
                context.Response.StatusCode = StatusCodes.Status499ClientClosedRequest;
                return;
            }

            context.Response.Headers.CacheControl = "no-store";
            // MVC's endpoint-specific writer can drop the validation errors during negotiation.
            context.SetEndpoint(null);
            // The built-in result uses IProblemDetailsService. Its JSON fallback skips trace enrichment.
            problem.Extensions["traceId"] = GetTraceId(context);
            await TypedResults.Problem(problem).ExecuteAsync(context);
        }
    }

    private static ValidationProblemDetails CreateValidationProblem(ValidationException exception)
    {
        var errors = exception.Errors
            .GroupBy(error => error.PropertyName, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.ErrorMessage).Distinct().ToArray(),
                StringComparer.Ordinal);

        return new ValidationProblemDetails(errors) { Status = StatusCodes.Status400BadRequest };
    }

    private ProblemDetails CreateUnexpectedProblem(HttpContext context, Exception exception)
    {
        LogUnexpectedException(context, exception);
        return new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Detail = "An unexpected error occurred."
        };
    }

    private void LogUnexpectedException(HttpContext context, Exception exception)
    {
        _logger.LogError(
            "Unhandled {ExceptionType} for request {TraceId}. Response started: {ResponseStarted}. {StackTrace}",
            exception.GetType().FullName, GetTraceId(context), context.Response.HasStarted,
            new StackTrace(exception, fNeedFileInfo: false));
    }

    private static string GetTraceId(HttpContext context) =>
        Activity.Current?.Id ?? context.TraceIdentifier;
}

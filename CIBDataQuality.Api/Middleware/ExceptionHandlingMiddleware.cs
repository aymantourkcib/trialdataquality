using CIBDataQuality.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace CIBDataQuality.Api.Middleware
{
    /// <summary>Turns exceptions into ProblemDetails responses and logs them with the caller's user name.</summary>
    public class ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await next(context);
            }
            catch (NotFoundException ex)
            {
                logger.LogWarning("404 {Method} {Path} by {User}: {Message}",
                    context.Request.Method, context.Request.Path, UserOf(context), ex.Message);
                await WriteProblemAsync(context, StatusCodes.Status404NotFound, "Not found", ex.Message);
            }
            catch (BadRequestException ex)
            {
                logger.LogWarning("400 {Method} {Path} by {User}: {Message}",
                    context.Request.Method, context.Request.Path, UserOf(context), ex.Message);
                await WriteProblemAsync(context, StatusCodes.Status400BadRequest, "Bad request", ex.Message);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                logger.LogInformation("Request {Method} {Path} by {User} was aborted by the client",
                    context.Request.Method, context.Request.Path, UserOf(context));
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "500 {Method} {Path} by {User}",
                    context.Request.Method, context.Request.Path, UserOf(context));
                await WriteProblemAsync(context, StatusCodes.Status500InternalServerError, "Server error",
                    $"An unexpected error occurred. Reference: {context.TraceIdentifier}");
            }
        }

        private static string UserOf(HttpContext context) => context.User.Identity?.Name ?? "anonymous";

        private static Task WriteProblemAsync(HttpContext context, int status, string title, string detail)
        {
            if (context.Response.HasStarted) return Task.CompletedTask;

            context.Response.StatusCode = status;
            var problem = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = detail,
                Instance = context.Request.Path
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;

            return context.Response.WriteAsJsonAsync(problem, options: null, contentType: "application/problem+json");
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Collections.Concurrent;
using System.Diagnostics;
using WeathAPI.Models;

namespace WeathAPI.Middleware
{
    /// <summary>
    /// Middleware that provides request processing resilience patterns
    /// </summary>
    public class ResilienceMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ResilienceMiddleware> _logger;
        private readonly ResilienceSettings _settings;
        private readonly ConcurrentDictionary<string, RateLimitInfo> _rateLimitStore;

        public ResilienceMiddleware(
            RequestDelegate next,
            ILogger<ResilienceMiddleware> logger,
            IOptions<ResilienceSettings> settings)
        {
            _next = next;
            _logger = logger;
            _settings = settings.Value;
            _rateLimitStore = new ConcurrentDictionary<string, RateLimitInfo>();
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Skip resilience patterns for health checks and swagger
            if (ShouldSkipResilience(context.Request.Path))
            {
                await _next(context);
                return;
            }

            // Apply rate limiting if enabled
            if (_settings.EnableRateLimit && !await CheckRateLimit(context))
            {
                return;
            }

            var stopwatch = Stopwatch.StartNew();
            var requestId = context.TraceIdentifier;

            // Apply timeout if enabled
            if (_settings.EnableTimeout)
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(_settings.TimeoutSeconds));
                var combinedToken = CancellationTokenSource.CreateLinkedTokenSource(
                    context.RequestAborted, cts.Token).Token;

                try
                {
                    // Replace the original cancellation token with our timeout token
                    var originalToken = context.RequestAborted;
                    context.RequestAborted = combinedToken;

                    await _next(context);

                    // Restore original token
                    context.RequestAborted = originalToken;

                    if (_settings.EnableLogging)
                    {
                        _logger.LogDebug("Request {RequestId} completed successfully in {ElapsedMs}ms",
                            requestId, stopwatch.ElapsedMilliseconds);
                    }
                }
                catch (OperationCanceledException) when (cts.Token.IsCancellationRequested)
                {
                    _logger.LogWarning("Request {RequestId} timed out after {ElapsedMs}ms",
                        requestId, stopwatch.ElapsedMilliseconds);

                    if (!context.Response.HasStarted)
                    {
                        context.Response.StatusCode = StatusCodes.Status408RequestTimeout;
                        context.Response.ContentType = "application/json";
                        await context.Response.WriteAsJsonAsync(new ProblemDetails
                        {
                            Status = 408,
                            Title = "Request Timeout",
                            Detail = $"The request took longer than {_settings.TimeoutSeconds} seconds to process and was cancelled.",
                            Instance = context.Request.Path
                        });
                    }
                }
                catch (Exception ex)
                {
                    await HandleUnexpectedException(context, ex, requestId, stopwatch);
                }
            }
            else
            {
                try
                {
                    await _next(context);

                    if (_settings.EnableLogging)
                    {
                        _logger.LogDebug("Request {RequestId} completed successfully in {ElapsedMs}ms",
                            requestId, stopwatch.ElapsedMilliseconds);
                    }
                }
                catch (Exception ex)
                {
                    await HandleUnexpectedException(context, ex, requestId, stopwatch);
                }
            }
        }

        private async Task HandleUnexpectedException(HttpContext context, Exception ex, string requestId, Stopwatch stopwatch)
        {
            _logger.LogError(ex, "Unhandled exception in request pipeline for {RequestId} after {ElapsedMs}ms",
                requestId, stopwatch.ElapsedMilliseconds);

            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                context.Response.ContentType = "application/json";

                var problemDetails = new ProblemDetails
                {
                    Status = 500,
                    Title = "Internal Server Error",
                    Detail = "An unexpected error occurred while processing the request.",
                    Instance = context.Request.Path
                };

                // In development, include exception details
                if (context.RequestServices.GetService<IWebHostEnvironment>()?.IsDevelopment() == true)
                {
                    problemDetails.Extensions["exception"] = ex.Message;
                    problemDetails.Extensions["stackTrace"] = ex.StackTrace;
                }

                await context.Response.WriteAsJsonAsync(problemDetails);
            }
        }

        private async Task<bool> CheckRateLimit(HttpContext context)
        {
            var clientId = GetClientIdentifier(context);
            var now = DateTimeOffset.UtcNow;
            var windowStart = now.AddSeconds(-_settings.RateLimitWindowSeconds);

            var rateLimitInfo = _rateLimitStore.AddOrUpdate(clientId,
                new RateLimitInfo { RequestCount = 1, WindowStart = now },
                (key, existing) =>
                {
                    if (existing.WindowStart < windowStart)
                    {
                        // Reset the window
                        return new RateLimitInfo { RequestCount = 1, WindowStart = now };
                    }
                    else
                    {
                        // Increment the counter
                        return existing with { RequestCount = existing.RequestCount + 1 };
                    }
                });

            if (rateLimitInfo.RequestCount > _settings.RateLimitMaxRequests)
            {
                _logger.LogWarning("Rate limit exceeded for client {ClientId}: {RequestCount}/{MaxRequests}",
                    clientId, rateLimitInfo.RequestCount, _settings.RateLimitMaxRequests);

                context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                context.Response.ContentType = "application/json";
                context.Response.Headers.Add("Retry-After", _settings.RateLimitWindowSeconds.ToString());

                await context.Response.WriteAsJsonAsync(new ProblemDetails
                {
                    Status = 429,
                    Title = "Too Many Requests",
                    Detail = $"Rate limit exceeded. Maximum {_settings.RateLimitMaxRequests} requests per {_settings.RateLimitWindowSeconds} seconds allowed.",
                    Instance = context.Request.Path
                });

                return false;
            }

            // Add rate limit headers
            context.Response.Headers.Add("X-RateLimit-Limit", _settings.RateLimitMaxRequests.ToString());
            context.Response.Headers.Add("X-RateLimit-Remaining",
                Math.Max(0, _settings.RateLimitMaxRequests - rateLimitInfo.RequestCount).ToString());
            context.Response.Headers.Add("X-RateLimit-Reset",
                rateLimitInfo.WindowStart.AddSeconds(_settings.RateLimitWindowSeconds).ToUnixTimeSeconds().ToString());

            return true;
        }

        private static string GetClientIdentifier(HttpContext context)
        {
            // Priority order: X-Forwarded-For, X-Real-IP, RemoteIpAddress
            var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
            if (!string.IsNullOrEmpty(forwardedFor))
            {
                // Take the first IP from X-Forwarded-For chain
                var ip = forwardedFor.Split(',')[0].Trim();
                var userId = context.User?.Identity?.Name ?? "anonymous";
                return $"{ip}:{userId}";
            }

            var realIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
            if (!string.IsNullOrEmpty(realIp))
            {
                var userId = context.User?.Identity?.Name ?? "anonymous";
                return $"{realIp}:{userId}";
            }

            // Fallback to connection remote IP
            var remoteIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
            var user = context.User?.Identity?.Name ?? "anonymous";
            return $"{remoteIp}:{user}";
        }

        private static bool ShouldSkipResilience(PathString path)
        {
            var pathValue = path.Value?.ToLowerInvariant();
            return pathValue != null && (
                pathValue.Contains("/health") ||
                pathValue.Contains("/swagger") ||
                pathValue.Contains("/weathapi") ||
                pathValue.Contains("/.well-known") ||
                pathValue.StartsWith("/swagger") ||
                pathValue.StartsWith("/_"));
        }

        private record RateLimitInfo
        {
            public int RequestCount { get; init; }
            public DateTimeOffset WindowStart { get; init; }
        }
    }
}
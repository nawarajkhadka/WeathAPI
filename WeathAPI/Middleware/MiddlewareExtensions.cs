using Polly;
using Polly.Extensions.Http;
using WeathAPI.Core;
using WeathAPI.Models;
using Microsoft.Extensions.Http;

namespace WeathAPI.Middleware
{
    /// <summary>
    /// Extension methods for registering resilience middleware and HTTP clients
    /// </summary>
    public static class MiddlewareExtensions
    {
        /// <summary>
        /// Adds resilience middleware to the HTTP pipeline
        /// </summary>
        /// <param name="app">The application builder</param>
        /// <returns>The application builder for chaining</returns>
        public static IApplicationBuilder UseResilience(this IApplicationBuilder app)
        {
            return app.UseMiddleware<ResilienceMiddleware>();
        }

        /// <summary>
        /// Configures resilience services with Polly policies for HTTP clients
        /// </summary>
        /// <param name="services">The service collection</param>
        /// <param name="configuration">The configuration</param>
        /// <returns>The service collection for chaining</returns>
        public static IServiceCollection AddResilience(this IServiceCollection services, IConfiguration configuration)
        {
            // Configure resilience settings
            services.Configure<ResilienceSettings>(
                configuration.GetSection(ResilienceSettings.ConfigSection));

            // Get resilience settings for HttpClient configuration
            var resilienceSection = configuration.GetSection(ResilienceSettings.ConfigSection);
            var retryCount = resilienceSection.GetValue<int>("RetryCount", 3);
            var baseDelayMs = resilienceSection.GetValue<int>("BaseDelayMs", 1000);
            var maxDelayMs = resilienceSection.GetValue<int>("MaxDelayMs", 10000);
            var circuitBreakerFailureThreshold = resilienceSection.GetValue<int>("CircuitBreakerFailureThreshold", 5);
            var circuitBreakerOpenDurationSeconds = resilienceSection.GetValue<int>("CircuitBreakerOpenDurationSeconds", 30);

            // Configure HttpClient with Polly for external weather service
            // This is the ONLY place where the HttpClient is registered to avoid duplicates
            services.AddHttpClient<IExternalWeatherService, ExternalWeatherService>(client =>
            {
                client.DefaultRequestHeaders.Add("User-Agent", "WeatherAPI/1.0");
                client.Timeout = TimeSpan.FromMinutes(2); // Overall client timeout
            })
            .AddPolicyHandler(HttpPolicyFactory.GetRetryPolicy(retryCount, baseDelayMs, maxDelayMs))
            .AddPolicyHandler(HttpPolicyFactory.GetCircuitBreakerPolicy(circuitBreakerFailureThreshold, circuitBreakerOpenDurationSeconds))
            .AddPolicyHandler(HttpPolicyFactory.GetTimeoutPolicy());

            return services;
        }
    }

    /// <summary>
    /// Factory for creating HTTP resilience policies
    /// </summary>
    internal static class HttpPolicyFactory
    {
        public static IAsyncPolicy<HttpResponseMessage> GetRetryPolicy(int retryCount, int baseDelayMs, int maxDelayMs)
        {
            return HttpPolicyExtensions
                .HandleTransientHttpError() // Handles HttpRequestException, 5xx and 408
                .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                .WaitAndRetryAsync(
                    retryCount: retryCount,
                    sleepDurationProvider: retryAttempt => TimeSpan.FromMilliseconds(
                        Math.Min(baseDelayMs * Math.Pow(2, retryAttempt - 1), maxDelayMs)),
                    onRetry: (outcome, timespan, retryCount, context) =>
                    {
                        var logger = context.GetLogger();
                        if (outcome.Exception != null)
                        {
                            logger?.LogWarning("HTTP Retry {RetryCount} after {Delay}ms due to exception: {Exception}",
                                retryCount, timespan.TotalMilliseconds, outcome.Exception.Message);
                        }
                        else
                        {
                            logger?.LogWarning("HTTP Retry {RetryCount} after {Delay}ms due to status: {StatusCode}",
                                retryCount, timespan.TotalMilliseconds, outcome.Result?.StatusCode);
                        }
                    });
        }

        public static IAsyncPolicy<HttpResponseMessage> GetCircuitBreakerPolicy(int failureThreshold, int openDurationSeconds)
        {
            return HttpPolicyExtensions
                .HandleTransientHttpError()
                .OrResult(msg => msg.StatusCode == System.Net.HttpStatusCode.TooManyRequests)
                .CircuitBreakerAsync(
                    handledEventsAllowedBeforeBreaking: failureThreshold,
                    durationOfBreak: TimeSpan.FromSeconds(openDurationSeconds),
                    onBreak: (result, timespan) =>
                    {
                        Console.WriteLine($"HTTP Circuit breaker opened for {timespan.TotalSeconds}s");
                    },
                    onReset: () =>
                    {
                        Console.WriteLine("HTTP Circuit breaker reset");
                    });
        }

        public static IAsyncPolicy<HttpResponseMessage> GetTimeoutPolicy()
        {
            return Policy.TimeoutAsync<HttpResponseMessage>(30); // 30 second timeout per request
        }
    }

    /// <summary>
    /// Extensions for Polly context
    /// </summary>
    internal static class ContextExtensions
    {
        private const string LoggerKey = "ILogger";

        public static Context WithLogger(this Context context, ILogger logger)
        {
            context[LoggerKey] = logger;
            return context;
        }

        public static ILogger? GetLogger(this Context context)
        {
            return context.TryGetValue(LoggerKey, out var logger) ? logger as ILogger : null;
        }
    }
}
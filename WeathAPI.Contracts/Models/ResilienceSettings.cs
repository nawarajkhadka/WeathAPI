namespace WeathAPI.Models
{
    /// <summary>
    /// Configuration settings for HTTP resilience policies using Polly
    /// </summary>
    public class ResilienceSettings
    {
        public const string ConfigSection = "ResilienceSettings";

        /// <summary>
        /// Number of retry attempts for failed requests
        /// </summary>
        public int RetryCount { get; set; } = 3;

        /// <summary>
        /// Base delay for exponential backoff in milliseconds
        /// </summary>
        public int BaseDelayMs { get; set; } = 1000;

        /// <summary>
        /// Maximum delay between retries in milliseconds
        /// </summary>
        public int MaxDelayMs { get; set; } = 10000;

        /// <summary>
        /// Circuit breaker failure threshold
        /// </summary>
        public int CircuitBreakerFailureThreshold { get; set; } = 5;

        /// <summary>
        /// Circuit breaker open duration in seconds
        /// </summary>
        public int CircuitBreakerOpenDurationSeconds { get; set; } = 30;

        /// <summary>
        /// Timeout for individual requests in seconds
        /// </summary>
        public int TimeoutSeconds { get; set; } = 30;

        /// <summary>
        /// Rate limit: maximum requests per time window
        /// </summary>
        public int RateLimitMaxRequests { get; set; } = 100;

        /// <summary>
        /// Rate limit time window in seconds
        /// </summary>
        public int RateLimitWindowSeconds { get; set; } = 60;

        /// <summary>
        /// Enable request timeout middleware
        /// </summary>
        public bool EnableTimeout { get; set; } = true;

        /// <summary>
        /// Enable rate limiting middleware
        /// </summary>
        public bool EnableRateLimit { get; set; } = true;

        /// <summary>
        /// Enable request logging for resilience events
        /// </summary>
        public bool EnableLogging { get; set; } = true;
    }
}
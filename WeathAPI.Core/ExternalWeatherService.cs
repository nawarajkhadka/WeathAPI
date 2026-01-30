using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using System.Net;
using WeathAPI.Contracts;
using WeathAPI.Models;

namespace WeathAPI.Core
{
    public class ExternalWeatherService : IExternalWeatherService
    {
        private readonly HttpClient _httpClient;
        private readonly OpenWeatherMapSettings _openWeatherSettings;
        private readonly ILogger<ExternalWeatherService> _logger;

        public ExternalWeatherService(
            HttpClient httpClient, 
            IOptions<OpenWeatherMapSettings> openWeatherSettings,
            ILogger<ExternalWeatherService> logger)
        {
            _httpClient = httpClient;
            _openWeatherSettings = openWeatherSettings.Value;
            _logger = logger;
            
            if (string.IsNullOrWhiteSpace(_openWeatherSettings.ApiKey))
            {
                throw new InvalidOperationException("OpenWeatherMap API key is not configured");
            }
        }

        public async Task<WeatherData?> FetchWeatherDataAsync(string cityName)
        {
            try
            {
                // URL encoding for city name to handle special characters
                var encodedCityName = Uri.EscapeDataString(cityName);
                var url = $"{_openWeatherSettings.BaseUrl}?q={encodedCityName}&appid={_openWeatherSettings.ApiKey}&units={_openWeatherSettings.Units}";
                
                _logger.LogDebug("Fetching weather data for city '{CityName}' from: {Url}", cityName, url);

                // Polly policies are automatically applied to this HttpClient call
                // No need for manual CancellationTokenSource - Polly handles timeouts
                var response = await _httpClient.GetAsync(url);

                return await ProcessWeatherResponse(response, cityName);
            }
            catch (HttpRequestException ex)
            {
                // This exception type is handled by Polly retry policy
                _logger.LogWarning(ex, "HTTP request failed for city '{CityName}' - Polly will handle retries", cityName);
                throw; // Let Polly handle the retry logic
            }
            catch (TaskCanceledException ex) when (ex.InnerException is TimeoutException)
            {
                // Timeout handled by Polly
                _logger.LogWarning(ex, "Request timed out for city '{CityName}' - Polly will handle retries", cityName);
                throw; // Let Polly handle the retry logic
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error occurred while fetching weather data for city '{CityName}'", cityName);
                throw; // Re-throw unexpected exceptions
            }
        }

        private async Task<WeatherData?> ProcessWeatherResponse(HttpResponseMessage response, string cityName)
        {
            // Handle specific HTTP status codes
            switch (response.StatusCode)
            {
                case HttpStatusCode.NotFound:
                    _logger.LogInformation("City '{CityName}' not found in weather service", cityName);
                    return null;

                case HttpStatusCode.Unauthorized:
                    _logger.LogError("API key is invalid or expired for weather service");
                    throw new UnauthorizedAccessException("Invalid API key for weather service");

                case HttpStatusCode.TooManyRequests:
                    _logger.LogWarning("Rate limit exceeded for weather API");
                    // This will be caught by Polly and retried with backoff
                    throw new HttpRequestException($"Rate limit exceeded: {response.StatusCode}");

                case var status when ((int)status >= 500):
                    _logger.LogWarning("Server error from weather API: {StatusCode}", status);
                    // Server errors will be retried by Polly
                    throw new HttpRequestException($"Server error: {response.StatusCode}");
            }

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Weather API returned {StatusCode}: {ErrorContent}", response.StatusCode, errorContent);
                throw new HttpRequestException($"Weather API error {response.StatusCode}: {errorContent}");
            }

            try
            {
                var jsonContent = await response.Content.ReadAsStringAsync();
                var openWeatherResponse = JsonSerializer.Deserialize<OpenWeatherResponse>(jsonContent, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (openWeatherResponse == null)
                {
                    _logger.LogWarning("Received null response from weather API for city '{CityName}'", cityName);
                    return null;
                }

                var weatherData = new WeatherData
                {
                    CityName = openWeatherResponse.Name,
                    Country = openWeatherResponse.Sys.Country,
                    Temperature = openWeatherResponse.Main.Temp,
                    FeelsLike = openWeatherResponse.Main.FeelsLike,
                    Description = openWeatherResponse.Weather.FirstOrDefault()?.Description ?? "",
                    MainWeather = openWeatherResponse.Weather.FirstOrDefault()?.Main ?? "",
                    Humidity = openWeatherResponse.Main.Humidity,
                    Pressure = openWeatherResponse.Main.Pressure,
                    WindSpeed = openWeatherResponse.Wind.Speed,
                    WindDirection = openWeatherResponse.Wind.Deg,
                    LastUpdated = DateTimeOffset.FromUnixTimeSeconds(openWeatherResponse.Dt).DateTime,
                    CreatedAt = DateTime.UtcNow
                };

                _logger.LogDebug("Successfully fetched weather data for city '{CityName}'", cityName);
                return weatherData;
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Failed to parse weather API response for city '{CityName}'", cityName);
                throw new HttpRequestException("Invalid response format from weather API", ex);
            }
        }
    }
}
using Microsoft.Extensions.Options;
using System.Text.Json;
using WeathAPI.Contracts;
using WeathAPI.Models;

namespace WeathAPI.Core
{
    public class ExternalWeatherService : IExternalWeatherService
    {
        private readonly HttpClient _httpClient;
        private readonly OpenWeatherMapSettings _openWeatherSettings;

        public ExternalWeatherService(HttpClient httpClient, IOptions<OpenWeatherMapSettings> openWeatherSettings)
        {
            _httpClient = httpClient;
            _openWeatherSettings = openWeatherSettings.Value;
            
            if (string.IsNullOrWhiteSpace(_openWeatherSettings.ApiKey))
            {
                throw new InvalidOperationException("OpenWeatherMap API key is not configured");
            }
        }

        public async Task<WeatherData?> FetchWeatherDataAsync(string cityName)
        {
            try
            {
                var url = $"{_openWeatherSettings.BaseUrl}?q={cityName}&appid={_openWeatherSettings.ApiKey}&units={_openWeatherSettings.Units}";
                url = $"https://api.openweathermap.org/data/3.0/onecall?lat=33.44&lon=-94.04&exclude=hourly,daily&appid={_openWeatherSettings.ApiKey}";
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(_openWeatherSettings.TimeoutSeconds));
                var response = await _httpClient.GetAsync(url, cts.Token);

                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                var jsonContent = await response.Content.ReadAsStringAsync(cts.Token);
                var openWeatherResponse = JsonSerializer.Deserialize<OpenWeatherResponse>(jsonContent);

                if (openWeatherResponse == null) return null;

                return new WeatherData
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
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
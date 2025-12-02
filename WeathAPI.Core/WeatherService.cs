using WeathAPI.Infra;
using WeathAPI.Models;

namespace WeathAPI.Core
{
    public class WeatherService : IWeatherService
    {
        private readonly IWeatherRepository _weatherRepository;
        private readonly IExternalWeatherService _externalWeatherService;
        private readonly TimeSpan _cacheExpiry = TimeSpan.FromMinutes(30);

        public WeatherService(IWeatherRepository weatherRepository, IExternalWeatherService externalWeatherService)
        {
            _weatherRepository = weatherRepository;
            _externalWeatherService = externalWeatherService;
        }

        public async Task<IEnumerable<WeatherData>> SearchWeatherAsync(string searchTerm, string? sortBy = null, bool ascending = true)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return string.IsNullOrWhiteSpace(sortBy)
                    ? await _weatherRepository.GetAllWeatherDataAsync()
                    : await _weatherRepository.GetSortedWeatherDataAsync(sortBy, ascending);
            }

            var results = await _weatherRepository.SearchWeatherDataAsync(searchTerm);

            if (!string.IsNullOrWhiteSpace(sortBy))
            {
                return sortBy.ToLower() switch
                {
                    "temperature" => ascending ? results.OrderBy(w => w.Temperature) : results.OrderByDescending(w => w.Temperature),
                    "cityname" => ascending ? results.OrderBy(w => w.CityName) : results.OrderByDescending(w => w.CityName),
                    "lastupdated" => ascending ? results.OrderBy(w => w.LastUpdated) : results.OrderByDescending(w => w.LastUpdated),
                    _ => results
                };
            }

            return results;
        }

        public async Task<WeatherData?> GetWeatherDetailsAsync(string cityName, bool forceRefresh = false)
        {
            var cachedWeather = await _weatherRepository.GetWeatherByCityAsync(cityName);

            if (!forceRefresh && cachedWeather is not null &&
                DateTime.UtcNow - cachedWeather.CreatedAt < _cacheExpiry)
            {
                return cachedWeather;
            }

            var freshWeatherData = await _externalWeatherService.FetchWeatherDataAsync(cityName);

            if (freshWeatherData == null)
            {
                return cachedWeather; // Return cached data if external API fails
            }

            if (cachedWeather != null)
            {
                freshWeatherData.Id = cachedWeather.Id;
                return await _weatherRepository.UpdateWeatherDataAsync(freshWeatherData);
            }

            return await _weatherRepository.CreateWeatherDataAsync(freshWeatherData);
        }
    }
}
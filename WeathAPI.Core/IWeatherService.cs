using WeathAPI.Models;

namespace WeathAPI.Core
{
    public interface IWeatherService
    {
        Task<IEnumerable<WeatherData>> SearchWeatherAsync(string searchTerm, string? sortBy = null, bool ascending = true);
        Task<WeatherData?> GetWeatherDetailsAsync(string cityName, bool forceRefresh = false);
    }
}
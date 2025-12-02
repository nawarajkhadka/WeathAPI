using WeathAPI.Models;

namespace WeathAPI.Infra
{
    public interface IWeatherRepository
    {
        Task<IEnumerable<WeatherData>> GetAllWeatherDataAsync();
        Task<WeatherData?> GetWeatherByCityAsync(string cityName);
        Task<WeatherData> CreateWeatherDataAsync(WeatherData weatherData);
        Task<WeatherData?> UpdateWeatherDataAsync(WeatherData weatherData);
        Task<IEnumerable<WeatherData>> SearchWeatherDataAsync(string searchTerm);
        Task<IEnumerable<WeatherData>> GetSortedWeatherDataAsync(string sortBy, bool ascending = true);
    }       
}
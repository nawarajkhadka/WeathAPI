using WeathAPI.Models;

namespace WeathAPI.Core
{
    public interface IExternalWeatherService
    {
        Task<WeatherData?> FetchWeatherDataAsync(string cityName);
    }
}
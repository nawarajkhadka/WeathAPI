using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MongoNet.Implementation;
using System.Linq.Expressions;
using WeathAPI.Contracts.Models;
using WeathAPI.Models;

namespace WeathAPI.Infra
{
    public class WeatherRepository : MongoNetRepo<WeatherData>, IWeatherRepository
    {
        private readonly ILogger<WeatherRepository> _logger;
        private const string CollectionName = "weather_data";

        public WeatherRepository(IOptions<MongoDbOptions> options, ILogger<WeatherRepository> logger)
           : base(options.Value.ConnectionString, options.Value.DatabaseName)
        {
            _logger = logger;
            SetCollection(CollectionName);
        }

        public async Task<IEnumerable<WeatherData>> GetAllWeatherDataAsync()
        {
            return await Get();
        }

        public async Task<WeatherData?> GetWeatherByCityAsync(string cityName)
        {
            try
            {
                Expression<Func<WeatherData, bool>> filter = w => w.CityName.ToLower() == cityName.ToLower();
                return await Get(filter);
            }
            catch (InvalidOperationException)
            {                
                Expression<Func<WeatherData, bool>> filter = w => w.CityName.ToLower() == cityName.ToLower();
                var results = await FilterBy(filter);
                return results.FirstOrDefault();
            }
        }

        public async Task<WeatherData> CreateWeatherDataAsync(WeatherData weatherData)
        {
         
            await Create(weatherData);
            
            Expression<Func<WeatherData, bool>> filter = w => w.CityName.ToLower() == weatherData.CityName.ToLower();
            try
            {
                return await Get(filter);
            }
            catch (InvalidOperationException)
            {                
                var results = await FilterBy(filter);
                return results.FirstOrDefault() ?? weatherData;
            }
        }

        public async Task<WeatherData?> UpdateWeatherDataAsync(WeatherData weatherData)
        {
            try
            {                
                Expression<Func<WeatherData, bool>> filter = w => w.CityName.ToLower() == weatherData.CityName.ToLower();
                var existing = await FilterBy(filter);
                var existingDoc = existing.FirstOrDefault();

                if (existingDoc == null)
                    return null;
                weatherData.Id = existingDoc.Id; // Ensure we keep the same ID
                return await Replace(existingDoc.Id.ToString(), weatherData);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating weather data for city: {CityName}", weatherData.CityName);
                return null;
            }
        }

        public async Task<IEnumerable<WeatherData>> SearchWeatherDataAsync(string searchTerm)
        {
            // Use FilterBy with a complex expression for searching multiple fields
            Expression<Func<WeatherData, bool>> filter = w =>
                w.CityName.ToLower().Contains(searchTerm.ToLower()) ||
                w.Country.ToLower().Contains(searchTerm.ToLower()) ||
                w.Description.ToLower().Contains(searchTerm.ToLower());

            return await FilterBy(filter);
        }

        public async Task<IEnumerable<WeatherData>> GetSortedWeatherDataAsync(string sortBy, bool ascending = true)
        {
            var allData = await Get();

            return sortBy.ToLower() switch
            {
                "temperature" => ascending
                    ? allData.OrderBy(w => w.Temperature)
                    : allData.OrderByDescending(w => w.Temperature),

                "cityname" => ascending
                    ? allData.OrderBy(w => w.CityName)
                    : allData.OrderByDescending(w => w.CityName),

                "lastupdated" => ascending
                    ? allData.OrderBy(w => w.LastUpdated)
                    : allData.OrderByDescending(w => w.LastUpdated),

                "country" => ascending
                    ? allData.OrderBy(w => w.Country)
                    : allData.OrderByDescending(w => w.Country),

                _ => allData
            };
        }
    }
}
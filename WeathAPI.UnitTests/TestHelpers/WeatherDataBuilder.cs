using WeathAPI.Models;

namespace WeathAPI.UnitTests.TestHelpers
{
    public class WeatherDataBuilder
    {
        private WeatherData _weatherData;

        public WeatherDataBuilder()
        {
            _weatherData = new WeatherData
            {
                Id = MongoDB.Bson.ObjectId.GenerateNewId(),
                CityName = "London",
                Country = "GB",
                Temperature = 15.5,
                FeelsLike = 14.2,
                Description = "partly cloudy",
                MainWeather = "Clouds",
                Humidity = 65,
                Pressure = 1013.2,
                WindSpeed = 5.5,
                WindDirection = 230,
                LastUpdated = DateTime.UtcNow.AddMinutes(-10),
                CreatedAt = DateTime.UtcNow.AddMinutes(-15)
            };
        }

        public WeatherDataBuilder WithCityName(string cityName)
        {
            _weatherData.CityName = cityName;
            return this;
        }

        public WeatherDataBuilder WithCountry(string country)
        {
            _weatherData.Country = country;
            return this;
        }

        public WeatherDataBuilder WithTemperature(double temperature)
        {
            _weatherData.Temperature = temperature;
            return this;
        }

        public WeatherDataBuilder WithLastUpdated(DateTime lastUpdated)
        {
            _weatherData.LastUpdated = lastUpdated;
            return this;
        }

        public WeatherData Build() => _weatherData;

        public static WeatherData CreateSample(string cityName = "London") =>
            new WeatherDataBuilder().WithCityName(cityName).Build();
    }
}
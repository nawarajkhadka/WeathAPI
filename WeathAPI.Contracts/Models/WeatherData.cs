using MongoNet.Implementation;

namespace WeathAPI.Models
{
    public class WeatherData : DocumentBase
    {        
        public string CityName { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;
        public double Temperature { get; set; }
        public double FeelsLike { get; set; }
        public string Description { get; set; } = string.Empty;
        public string MainWeather { get; set; } = string.Empty;
        public int Humidity { get; set; }
        public double Pressure { get; set; }
        public double WindSpeed { get; set; }
        public int WindDirection { get; set; }
        public DateTime LastUpdated { get; set; }        
    }
}
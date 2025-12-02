namespace WeathAPI.Models
{
    public class OpenWeatherMapSettings
    {
        public const string ConfigSection = "OpenWeatherMap";
        
        public string ApiKey { get; set; } = string.Empty;
        public string BaseUrl { get; set; } = "https://api.openweathermap.org/data/2.5/weather";
        public string Units { get; set; } = "metric";
        public int TimeoutSeconds { get; set; } = 30;
    }
}
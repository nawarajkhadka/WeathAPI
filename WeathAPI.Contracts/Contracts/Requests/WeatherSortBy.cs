using System.Text.Json.Serialization;

namespace WeathAPI.Contracts
{
    /// <summary>
    /// Available sorting options for weather data
    /// </summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum WeatherSortBy
    {
        /// <summary>
        /// Sort by city name alphabetically
        /// </summary>
        CityName = 0,
        
        /// <summary>
        /// Sort by temperature value
        /// </summary>
        Temperature = 1,
        
        /// <summary>
        /// Sort by last updated timestamp
        /// </summary>
        LastUpdated = 2
    }
}
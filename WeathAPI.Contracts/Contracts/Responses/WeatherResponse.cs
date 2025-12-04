using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;

namespace WeathAPI.Contracts
{
    /// <summary>
    /// Weather information response containing comprehensive meteorological data
    /// </summary>
    [SwaggerSchema(Description = "Complete weather information for a specific city")]
    public class WeatherResponse
    {
        /// <summary>
        /// Name of the city
        /// </summary>
        /// <example>London</example>
        [SwaggerSchema(Description = "The name of the city")]
        [Required]
        public string CityName { get; set; } = string.Empty;

        /// <summary>
        /// Country code or name
        /// </summary>
        /// <example>GB</example>
        [SwaggerSchema(Description = "Country code (ISO 3166-1 alpha-2) or country name")]
        [Required]
        public string Country { get; set; } = string.Empty;

        /// <summary>
        /// Current temperature in Celsius
        /// </summary>
        /// <example>18.5</example>
        [SwaggerSchema(Description = "Current temperature in degrees Celsius")]
        [Range(-273.15, 100)]
        public double Temperature { get; set; }

        /// <summary>
        /// Perceived temperature in Celsius (what it feels like)
        /// </summary>
        /// <example>20.1</example>
        [SwaggerSchema(Description = "Perceived temperature in degrees Celsius (heat index/wind chill)")]
        [Range(-273.15, 100)]
        public double FeelsLike { get; set; }

        /// <summary>
        /// Detailed weather description
        /// </summary>
        /// <example>partly cloudy</example>
        [SwaggerSchema(Description = "Detailed description of current weather conditions")]
        public string Description { get; set; } = string.Empty;

        /// <summary>
        /// Main weather category
        /// </summary>
        /// <example>Clouds</example>
        [SwaggerSchema(Description = "Main weather category (e.g., Rain, Snow, Clear, Clouds)")]
        public string MainWeather { get; set; } = string.Empty;

        /// <summary>
        /// Humidity percentage (0-100)
        /// </summary>
        /// <example>65</example>
        [SwaggerSchema(Description = "Relative humidity as a percentage")]
        [Range(0, 100)]
        public int Humidity { get; set; }

        /// <summary>
        /// Atmospheric pressure in hPa (hectopascals)
        /// </summary>
        /// <example>1013.25</example>
        [SwaggerSchema(Description = "Atmospheric pressure in hectopascals (hPa)")]
        [Range(870, 1085)]
        public double Pressure { get; set; }

        /// <summary>
        /// Wind speed in meters per second
        /// </summary>
        /// <example>3.2</example>
        [SwaggerSchema(Description = "Wind speed in meters per second")]
        [Range(0, 200)]
        public double WindSpeed { get; set; }

        /// <summary>
        /// Wind direction in degrees (0-360, where 0° is North)
        /// </summary>
        /// <example>245</example>
        [SwaggerSchema(Description = "Wind direction in degrees (0° = North, 90° = East, 180° = South, 270° = West)")]
        [Range(0, 360)]
        public int WindDirection { get; set; }

        /// <summary>
        /// Timestamp when the weather data was last updated
        /// </summary>
        /// <example>2023-12-04T14:30:00Z</example>
        [SwaggerSchema(Description = "UTC timestamp when the weather data was last updated")]
        public DateTime LastUpdated { get; set; }
    }
}

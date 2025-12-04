using Swashbuckle.AspNetCore.Annotations;
using System.ComponentModel.DataAnnotations;

namespace WeathAPI.Contracts
{
    /// <summary>
    /// Request model for searching weather data with filtering and sorting options
    /// </summary>
    [SwaggerSchema(Description = "Parameters for searching and filtering weather data")]
    public class WeatherSearchRequest
    {
        /// <summary>
        /// Search query to filter cities by name (supports partial matching)
        /// </summary>
        /// <example>London</example>
        [SwaggerSchema(
            Description = "Optional search term to filter cities by name. Supports partial matching. Leave empty to retrieve all cities."
        )]
        [StringLength(100, ErrorMessage = "Search term cannot exceed 100 characters")]
        public string? SearchTerm { get; set; }

        /// <summary>
        /// Field to sort results by
        /// </summary>
        /// <example>Temperature</example>
        [SwaggerSchema(
            Description = "Optional field to sort the results by. Available options: CityName, Temperature, LastUpdated"
        )]
        public WeatherSortBy? SortBy { get; set; }

        /// <summary>
        /// Sort order direction
        /// </summary>
        /// <example>false</example>
        [SwaggerSchema(
            Description = "Sort order direction. True for ascending (A-Z, low-high), false for descending (Z-A, high-low)"
        )]
        public bool Ascending { get; set; } = true;
    }
}
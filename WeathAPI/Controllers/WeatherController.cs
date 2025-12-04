using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WeathAPI.Contracts;
using WeathAPI.Core;
using WeathAPI.Models;

namespace WeathAPI.Controllers
{
    /// <summary>
    /// Weather API controller for retrieving weather information
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class WeatherController : ControllerBase
    {
        private readonly IWeatherService _weatherService;
        private readonly IMapper _mapper;

        public WeatherController(IWeatherService weatherService, IMapper mapper)
        {
            _weatherService = weatherService;
            _mapper = mapper;
        }

        /// <summary>
        /// Search for weather data across multiple cities
        /// </summary>
        /// <param name="q">Search query to filter cities by name</param>
        /// <param name="sortBy">Field to sort results by (e.g., 'cityName', 'temperature', 'lastUpdated')</param>
        /// <param name="ascending">Sort order - true for ascending, false for descending</param>
        /// <returns>A collection of weather data matching the search criteria</returns>
        /// <response code="200">Returns the weather search results</response>
        /// <response code="401">Unauthorized - Bearer token required</response>
        /// <response code="500">Internal server error occurred</response>
        [HttpGet("search")]
        [ProducesResponseType(typeof(IEnumerable<WeatherResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IEnumerable<WeatherResponse>>> SearchWeather(
            [FromQuery] string? q = null,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool ascending = true)
        {
            try
            {
                var results = await _weatherService.SearchWeatherAsync(q ?? string.Empty, sortBy, ascending);
                var response = _mapper.Map<IEnumerable<WeatherResponse>>(results);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        /// <summary>
        /// Get detailed weather information for a specific city
        /// </summary>
        /// <param name="cityName">Name of the city to get weather details for</param>
        /// <param name="forceRefresh">Whether to force refresh data from external API instead of using cached data</param>
        /// <returns>Detailed weather information for the specified city</returns>
        /// <response code="200">Returns the weather details for the city</response>
        /// <response code="400">Bad request - City name is required</response>
        /// <response code="401">Unauthorized - Bearer token required</response>
        /// <response code="404">Weather data not found for the specified city</response>
        /// <response code="500">Internal server error occurred</response>
        [HttpGet("details/{cityName}")]
        [ProducesResponseType(typeof(WeatherResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(string), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<WeatherResponse>> GetWeatherDetails(
            string cityName,
            [FromQuery] bool forceRefresh = false)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(cityName))
                {
                    return BadRequest("City name is required");
                }

                var weatherData = await _weatherService.GetWeatherDetailsAsync(cityName, forceRefresh);
                
                if (weatherData == null)
                {
                    return NotFound($"Weather data not found for city: {cityName}");
                }

                var response = _mapper.Map<WeatherResponse>(weatherData);
                return Ok(response);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
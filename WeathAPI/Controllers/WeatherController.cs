using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WeathAPI.Contracts;
using WeathAPI.Core;
using WeathAPI.Models;
using Swashbuckle.AspNetCore.Annotations;
using System.Net.Mime;

namespace WeathAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [Produces(MediaTypeNames.Application.Json)]
    [SwaggerTag("Operations for retrieving and searching weather data")]
    public class WeatherController : ControllerBase
    {
        private readonly IWeatherService _weatherService;

        public WeatherController(IWeatherService weatherService)
        {
            _weatherService = weatherService;
        }

        private static WeatherResponse MapToWeatherResponse(WeatherData weatherData)
        {
            return new WeatherResponse
            {
                CityName = weatherData.CityName,
                Country = weatherData.Country,
                Temperature = weatherData.Temperature,
                FeelsLike = weatherData.FeelsLike,
                Description = weatherData.Description,
                MainWeather = weatherData.MainWeather,
                Humidity = weatherData.Humidity,
                Pressure = weatherData.Pressure,
                WindSpeed = weatherData.WindSpeed,
                WindDirection = weatherData.WindDirection,
                LastUpdated = weatherData.LastUpdated
            };
        }

        private static IEnumerable<WeatherResponse> MapToWeatherResponseList(IEnumerable<WeatherData> weatherDataList)
        {
            return weatherDataList.Select(MapToWeatherResponse);
        }

        [HttpGet("search")]
        [SwaggerOperation(
            Summary = "Search weather data across cities",
            Description = "Retrieve weather information for multiple cities with optional filtering and sorting capabilities.",
            OperationId = "SearchWeather",
            Tags = new[] { "Weather Search" }
        )]
        [SwaggerResponse(200, "Weather search results retrieved successfully", typeof(IEnumerable<WeatherResponse>))]
        [SwaggerResponse(400, "Bad request - Invalid parameters", typeof(ValidationProblemDetails))]
        [SwaggerResponse(401, "Unauthorized - Authentication required", typeof(ProblemDetails))]
        [SwaggerResponse(403, "Forbidden - Insufficient permissions", typeof(ProblemDetails))]
        [SwaggerResponse(429, "Too Many Requests - Rate limit exceeded", typeof(ProblemDetails))]
        [SwaggerResponse(500, "Internal server error", typeof(ProblemDetails))]
        [ProducesResponseType(typeof(IEnumerable<WeatherResponse>), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        public async Task<ActionResult<IEnumerable<WeatherResponse>>> SearchWeather(
            [FromQuery, SwaggerParameter("Search and sorting parameters for weather data")] WeatherSearchRequest request)
        {
            try
            {
                // Validate the request
                if (request.SortBy.HasValue && !Enum.IsDefined(typeof(WeatherSortBy), request.SortBy.Value))
                {
                    return BadRequest($"Invalid sort option. Valid options are: {string.Join(", ", Enum.GetNames<WeatherSortBy>())}");
                }

                string? sortByString = null;

                if (request.SortBy.HasValue)
                {
                    sortByString = request.SortBy.Value switch
                    {
                        WeatherSortBy.CityName => "cityname",
                        WeatherSortBy.Temperature => "temperature",
                        WeatherSortBy.LastUpdated => "lastupdated",
                        _ => null
                    };
                }

                var results = await _weatherService.SearchWeatherAsync(
                    request.SearchTerm ?? string.Empty,
                    sortByString,
                    request.Ascending);

                // Use custom mapping function instead of AutoMapper
                var response = MapToWeatherResponseList(results);

                // Add response headers for additional metadata
                Response.Headers.Add("X-Total-Count", results.Count().ToString());
                Response.Headers.Add("X-Sort-By", sortByString ?? "none");
                Response.Headers.Add("X-Sort-Order", request.Ascending ? "asc" : "desc");

                return Ok(response);
            }
            catch (ArgumentException argEx)
            {
                return BadRequest($"Invalid argument: {argEx.Message}");
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid("Insufficient permissions to access weather data");
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ProblemDetails
                {
                    Status = 500,
                    Title = "Internal Server Error",
                    Detail = $"An unexpected error occurred while processing your request: {ex.Message}",
                    Instance = HttpContext.Request.Path
                });
            }
        }
        [HttpGet("details/{cityName}")]
        [SwaggerOperation(
            Summary = "Get weather details for a specific city",
            Description = "Retrieve detailed weather information including temperature, humidity, pressure, and wind data for a specific city.",
            OperationId = "GetWeatherDetails",
            Tags = new[] { "Weather Details" }
        )]
        [SwaggerResponse(200, "Weather details retrieved successfully", typeof(WeatherResponse))]
        [SwaggerResponse(400, "Bad request - Invalid city name", typeof(ValidationProblemDetails))]
        [SwaggerResponse(401, "Unauthorized - Authentication required", typeof(ProblemDetails))]
        [SwaggerResponse(403, "Forbidden - Insufficient permissions", typeof(ProblemDetails))]
        [SwaggerResponse(404, "City not found", typeof(ProblemDetails))]
        [SwaggerResponse(429, "Too Many Requests - Rate limit exceeded", typeof(ProblemDetails))]
        [SwaggerResponse(500, "Internal server error", typeof(ProblemDetails))]
        [SwaggerResponse(503, "Service unavailable - External weather service temporarily unavailable", typeof(ProblemDetails))]
        [ProducesResponseType(typeof(WeatherResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status429TooManyRequests)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
        [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status503ServiceUnavailable)]
        public async Task<ActionResult<WeatherResponse>> GetWeatherDetails(
            [FromRoute, SwaggerParameter("Name of the city (e.g., 'London', 'New York', 'Tokyo')", Required = true)]
            string cityName,
            [FromQuery, SwaggerParameter("Force refresh from external API, bypassing cache (default: false)")]
            bool forceRefresh = false)
        {
            try
            {
                // Validate city name
                if (string.IsNullOrWhiteSpace(cityName))
                {
                    return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]>
                    {
                        { nameof(cityName), new[] { "City name is required and cannot be empty or whitespace." } }
                    })
                    {
                        Status = 400,
                        Title = "Invalid Input",
                        Detail = "The city name parameter is required.",
                        Instance = HttpContext.Request.Path
                    });
                }

                // Trim and validate city name length
                cityName = cityName.Trim();
                if (cityName.Length > 100)
                {
                    return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]>
                    {
                        { nameof(cityName), new[] { "City name cannot exceed 100 characters." } }
                    }));
                }

                var weatherData = await _weatherService.GetWeatherDetailsAsync(cityName, forceRefresh);

                if (weatherData == null)
                {
                    return NotFound(new ProblemDetails
                    {
                        Status = 404,
                        Title = "City Not Found",
                        Detail = $"Weather data not found for city: '{cityName}'. Please check the city name and try again.",
                        Instance = HttpContext.Request.Path
                    });
                }

                // Use custom mapping function instead of AutoMapper
                var response = MapToWeatherResponse(weatherData);

                // Add response headers with metadata
                Response.Headers.Add("X-Data-Source", forceRefresh ? "external-api" : "cache");
                Response.Headers.Add("X-City-Name", weatherData.CityName);
                Response.Headers.Add("X-Last-Updated", weatherData.LastUpdated.ToString("O"));

                return Ok(response);
            }
            catch (ArgumentException argEx)
            {
                return BadRequest(new ValidationProblemDetails(new Dictionary<string, string[]>
                {
                    { "cityName", new[] { argEx.Message } }
                }));
            }
            catch (UnauthorizedAccessException)
            {
                return Forbid("Insufficient permissions to access weather data for this city");
            }
            catch (HttpRequestException httpEx)
            {
                return StatusCode(503, new ProblemDetails
                {
                    Status = 503,
                    Title = "Service Unavailable",
                    Detail = $"External weather service is temporarily unavailable: {httpEx.Message}",
                    Instance = HttpContext.Request.Path
                });
            }
            catch (TaskCanceledException)
            {
                return StatusCode(408, new ProblemDetails
                {
                    Status = 408,
                    Title = "Request Timeout",
                    Detail = "The request to fetch weather data timed out. Please try again later.",
                    Instance = HttpContext.Request.Path
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new ProblemDetails
                {
                    Status = 500,
                    Title = "Internal Server Error",
                    Detail = $"An unexpected error occurred while fetching weather data: {ex.Message}",
                    Instance = HttpContext.Request.Path
                });
            }
        }
    }
}
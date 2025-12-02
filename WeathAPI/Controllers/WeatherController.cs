using Microsoft.AspNetCore.Mvc;
using WeathAPI.Core;
using WeathAPI.Models;

namespace WeathAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WeatherController : ControllerBase
    {
        private readonly IWeatherService _weatherService;

        public WeatherController(IWeatherService weatherService)
        {
            _weatherService = weatherService;
        }

        [HttpGet("search")]
        public async Task<ActionResult<IEnumerable<WeatherData>>> SearchWeather(
            [FromQuery] string? q = null,
            [FromQuery] string? sortBy = null,
            [FromQuery] bool ascending = true)
        {
            try
            {
                var results = await _weatherService.SearchWeatherAsync(q ?? string.Empty, sortBy, ascending);
                return Ok(results);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }

        [HttpGet("details/{cityName}")]
        public async Task<ActionResult<WeatherData>> GetWeatherDetails(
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

                return Ok(weatherData);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Internal server error: {ex.Message}");
            }
        }
    }
}
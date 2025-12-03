using AutoMapper;
using Microsoft.AspNetCore.Mvc;
using WeathAPI.Contracts;
using WeathAPI.Core;
using WeathAPI.Models;

namespace WeathAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class WeatherController : ControllerBase
    {
        private readonly IWeatherService _weatherService;
        private readonly IMapper _mapper;

        public WeatherController(IWeatherService weatherService, IMapper mapper)
        {
            _weatherService = weatherService;
            _mapper = mapper;
        }

        [HttpGet("search")]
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

        [HttpGet("details/{cityName}")]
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
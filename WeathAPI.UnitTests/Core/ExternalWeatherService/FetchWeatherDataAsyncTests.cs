using FluentAssertions;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Moq.Protected;
using System.Net;
using System.Text.Json;
using WeathAPI.Contracts;
using WeathAPI.Core;
using WeathAPI.Models;

namespace WeathAPI.UnitTests.Core.ExternalWeatherService
{
    [TestClass, Ignore]
    public class FetchWeatherDataAsyncTests
    {
        private Mock<HttpMessageHandler> _mockHttpMessageHandler;
        private HttpClient _httpClient;
        private Mock<IOptions<OpenWeatherMapSettings>> _mockOptions;
        private WeathAPI.Core.ExternalWeatherService _externalWeatherService;

        [TestInitialize]
        public void Setup()
        {
            _mockHttpMessageHandler = new Mock<HttpMessageHandler>();
            _httpClient = new HttpClient(_mockHttpMessageHandler.Object);
            _mockOptions = new Mock<IOptions<OpenWeatherMapSettings>>();
            
            var settings = new OpenWeatherMapSettings
            {
                ApiKey = "test-api-key",
                BaseUrl = "https://api.openweathermap.org/data/2.5/weather",
                Units = "metric",
                TimeoutSeconds = 30
            };
            
            _mockOptions.Setup(o => o.Value).Returns(settings);
            _externalWeatherService = new WeathAPI.Core.ExternalWeatherService(_httpClient, _mockOptions.Object);
        }

        [TestMethod]
        public async Task FetchWeatherDataAsync_WithValidCityName_ReturnsWeatherData()
        {
            // Arrange
            var cityName = "London";
            var mockResponse = new OpenWeatherResponse
            {
                Name = "London",
                Sys = new SysInfo { Country = "GB" },
                Main = new MainWeatherInfo 
                { 
                    Temp = 15.5, 
                    FeelsLike = 14.2, 
                    Humidity = 65, 
                    Pressure = 1013.2 
                },
                Weather = new[] 
                { 
                    new WeatherInfo { Main = "Clouds", Description = "partly cloudy" } 
                },
                Wind = new WindInfo { Speed = 5.5, Deg = 230 },
                Dt = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
            };

            var jsonResponse = JsonSerializer.Serialize(mockResponse);
            var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(jsonResponse)
            };

            _mockHttpMessageHandler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(httpResponse);

            // Act
            var result = await _externalWeatherService.FetchWeatherDataAsync(cityName);

            // Assert
            result.Should().NotBeNull();
            result!.CityName.Should().Be("London");
            result.Country.Should().Be("GB");
            result.Temperature.Should().Be(15.5);
            result.FeelsLike.Should().Be(14.2);
            result.Humidity.Should().Be(65);
            result.MainWeather.Should().Be("Clouds");
            result.Description.Should().Be("partly cloudy");
        }

        [TestMethod]
        public async Task FetchWeatherDataAsync_WithInvalidCityName_ReturnsNull()
        {
            // Arrange
            var cityName = "InvalidCity";
            var httpResponse = new HttpResponseMessage(HttpStatusCode.NotFound);

            _mockHttpMessageHandler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(httpResponse);

            // Act
            var result = await _externalWeatherService.FetchWeatherDataAsync(cityName);

            // Assert
            result.Should().BeNull();
        }

        [TestMethod]
        public async Task FetchWeatherDataAsync_WithHttpException_ReturnsNull()
        {
            // Arrange
            var cityName = "London";

            _mockHttpMessageHandler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(new HttpRequestException("Network error"));

            // Act
            var result = await _externalWeatherService.FetchWeatherDataAsync(cityName);

            // Assert
            result.Should().BeNull();
        }

        [TestMethod]
        public async Task FetchWeatherDataAsync_WithInvalidJson_ReturnsNull()
        {
            // Arrange
            var cityName = "London";
            var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("invalid json")
            };

            _mockHttpMessageHandler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(httpResponse);

            // Act
            var result = await _externalWeatherService.FetchWeatherDataAsync(cityName);

            // Assert
            result.Should().BeNull();
        }

        [TestCleanup]
        public void Cleanup()
        {
            _httpClient?.Dispose();
        }
    }
}
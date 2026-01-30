using FluentAssertions;
using Microsoft.Extensions.Logging;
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
        private Mock<ILogger<WeathAPI.Core.ExternalWeatherService>> _mockLogger;
        private WeathAPI.Core.ExternalWeatherService _externalWeatherService;
        private OpenWeatherMapSettings _settings;

        [TestInitialize]
        public void Setup()
        {
            _mockHttpMessageHandler = new Mock<HttpMessageHandler>();
            _httpClient = new HttpClient(_mockHttpMessageHandler.Object);
            _mockOptions = new Mock<IOptions<OpenWeatherMapSettings>>();
            _mockLogger = new Mock<ILogger<WeathAPI.Core.ExternalWeatherService>>();

            _settings = new OpenWeatherMapSettings
            {
                ApiKey = "test-api-key",
                BaseUrl = "https://api.openweathermap.org/data/2.5/weather",
                Units = "metric",
                TimeoutSeconds = 30
            };

            _mockOptions.Setup(o => o.Value).Returns(_settings);
            _externalWeatherService = new WeathAPI.Core.ExternalWeatherService(_httpClient, _mockOptions.Object, _mockLogger.Object);
        }

        [TestMethod]
        public async Task FetchWeatherDataAsync_WithValidCityName_ReturnsWeatherData()
        {
            // Arrange
            var cityName = "London";
            var expectedUrl = $"{_settings.BaseUrl}?q=London&appid={_settings.ApiKey}&units={_settings.Units}";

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
                    ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString() == expectedUrl),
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
            result.Pressure.Should().Be(1013.2);
            result.WindSpeed.Should().Be(5.5);
            result.WindDirection.Should().Be(230);
            result.MainWeather.Should().Be("Clouds");
            result.Description.Should().Be("partly cloudy");
            result.LastUpdated.Should().BeCloseTo(DateTimeOffset.FromUnixTimeSeconds(mockResponse.Dt).DateTime, TimeSpan.FromSeconds(1));
            result.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));

            // Verify the correct URL was called
            _mockHttpMessageHandler.Protected().Verify(
                "SendAsync",
                Times.Once(),
                ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString() == expectedUrl),
                ItExpr.IsAny<CancellationToken>()
            );
        }

        [TestMethod]
        public async Task FetchWeatherDataAsync_WithCityNameContainingSpaces_EncodesUrlCorrectly()
        {
            // Arrange
            var cityName = "New York";
            var expectedUrl = $"{_settings.BaseUrl}?q=New%20York&appid={_settings.ApiKey}&units={_settings.Units}";

            var mockResponse = new OpenWeatherResponse
            {
                Name = "New York",
                Sys = new SysInfo { Country = "US" },
                Main = new MainWeatherInfo { Temp = 20.0, FeelsLike = 19.0, Humidity = 70, Pressure = 1015.0 },
                Weather = new[] { new WeatherInfo { Main = "Clear", Description = "clear sky" } },
                Wind = new WindInfo { Speed = 3.0, Deg = 180 },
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
                    ItExpr.Is<HttpRequestMessage>(req => req.RequestUri!.ToString() == expectedUrl),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(httpResponse);

            // Act
            var result = await _externalWeatherService.FetchWeatherDataAsync(cityName);

            // Assert
            result.Should().NotBeNull();
            result!.CityName.Should().Be("New York");
        }

        [TestMethod]
        public async Task FetchWeatherDataAsync_WithNotFoundResponse_ReturnsNull()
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

            // Verify logging
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Information,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("not found")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [TestMethod]
        public async Task FetchWeatherDataAsync_WithUnauthorizedResponse_ThrowsUnauthorizedAccessException()
        {
            // Arrange
            var cityName = "London";
            var httpResponse = new HttpResponseMessage(HttpStatusCode.Unauthorized);

            _mockHttpMessageHandler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(httpResponse);

            // Act & Assert
            var exception = await Assert.ThrowsExceptionAsync<UnauthorizedAccessException>(
                () => _externalWeatherService.FetchWeatherDataAsync(cityName));

            exception.Message.Should().Contain("Invalid API key for weather service");
        }

        [TestMethod]
        public async Task FetchWeatherDataAsync_WithTooManyRequestsResponse_ThrowsHttpRequestException()
        {
            // Arrange
            var cityName = "London";
            var httpResponse = new HttpResponseMessage(HttpStatusCode.TooManyRequests);

            _mockHttpMessageHandler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ReturnsAsync(httpResponse);

            // Act & Assert
            var exception = await Assert.ThrowsExceptionAsync<HttpRequestException>(
                () => _externalWeatherService.FetchWeatherDataAsync(cityName));

            exception.Message.Should().Contain("Rate limit exceeded");
        }      

        [TestMethod]
        public async Task FetchWeatherDataAsync_WithHttpRequestException_ThrowsAndLogsWarning()
        {
            // Arrange
            var cityName = "London";
            var networkException = new HttpRequestException("Network error");

            _mockHttpMessageHandler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(networkException);

            // Act & Assert
            var exception = await Assert.ThrowsExceptionAsync<HttpRequestException>(
                () => _externalWeatherService.FetchWeatherDataAsync(cityName));

            exception.Should().Be(networkException);

            // Verify warning was logged
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("HTTP request failed")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [TestMethod]
        public async Task FetchWeatherDataAsync_WithInvalidJson_ThrowsHttpRequestException()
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

            // Act & Assert
            var exception = await Assert.ThrowsExceptionAsync<HttpRequestException>(
                () => _externalWeatherService.FetchWeatherDataAsync(cityName));

            exception.Message.Should().Contain("Invalid response format from weather API");
            exception.InnerException.Should().BeOfType<JsonException>();
        }

        [TestMethod]
        public async Task FetchWeatherDataAsync_WithNullJsonResponse_ReturnsNull()
        {
            // Arrange
            var cityName = "London";
            var httpResponse = new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("null")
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

            // Verify warning was logged
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Received null response")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [TestMethod]
        public async Task FetchWeatherDataAsync_WithTimeoutException_ThrowsAndLogsWarning()
        {
            // Arrange
            var cityName = "London";
            var timeoutException = new TaskCanceledException("Request timeout", new TimeoutException("Timeout occurred"));

            _mockHttpMessageHandler.Protected()
                .Setup<Task<HttpResponseMessage>>(
                    "SendAsync",
                    ItExpr.IsAny<HttpRequestMessage>(),
                    ItExpr.IsAny<CancellationToken>())
                .ThrowsAsync(timeoutException);

            // Act & Assert
            var exception = await Assert.ThrowsExceptionAsync<TaskCanceledException>(
                () => _externalWeatherService.FetchWeatherDataAsync(cityName));

            exception.Should().Be(timeoutException);

            // Verify warning was logged
            _mockLogger.Verify(
                x => x.Log(
                    LogLevel.Warning,
                    It.IsAny<EventId>(),
                    It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("Request timed out")),
                    It.IsAny<Exception>(),
                    It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
                Times.Once);
        }

        [TestMethod]
        public void Constructor_WithNullApiKey_ThrowsInvalidOperationException()
        {
            // Arrange
            var settingsWithNullKey = new OpenWeatherMapSettings
            {
                ApiKey = null!,
                BaseUrl = "https://api.openweathermap.org/data/2.5/weather",
                Units = "metric",
                TimeoutSeconds = 30
            };

            _mockOptions.Setup(o => o.Value).Returns(settingsWithNullKey);

            // Act & Assert
            var exception = Assert.ThrowsException<InvalidOperationException>(
                () => new WeathAPI.Core.ExternalWeatherService(_httpClient, _mockOptions.Object, _mockLogger.Object));

            exception.Message.Should().Contain("OpenWeatherMap API key is not configured");
        }

        [TestMethod]
        public void Constructor_WithEmptyApiKey_ThrowsInvalidOperationException()
        {
            // Arrange
            var settingsWithEmptyKey = new OpenWeatherMapSettings
            {
                ApiKey = "",
                BaseUrl = "https://api.openweathermap.org/data/2.5/weather",
                Units = "metric",
                TimeoutSeconds = 30
            };

            _mockOptions.Setup(o => o.Value).Returns(settingsWithEmptyKey);

            // Act & Assert
            var exception = Assert.ThrowsException<InvalidOperationException>(
                () => new WeathAPI.Core.ExternalWeatherService(_httpClient, _mockOptions.Object, _mockLogger.Object));

            exception.Message.Should().Contain("OpenWeatherMap API key is not configured");
        }

        [TestCleanup]
        public void Cleanup()
        {
            _httpClient?.Dispose();
        }
    }
}
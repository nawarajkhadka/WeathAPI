using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using WeathAPI.Core;
using WeathAPI.Infra;
using WeathAPI.Models;
using WeathAPI.UnitTests.TestHelpers;

namespace WeathAPI.UnitTests.Core.WeatherService
{
    [TestClass]
    public class GetWeatherDetailsAsyncTests
    {
        private Mock<IWeatherRepository> _mockWeatherRepository;
        private Mock<IExternalWeatherService> _mockExternalWeatherService;
        private WeathAPI.Core.WeatherService _weatherService;

        [TestInitialize]
        public void Setup()
        {
            _mockWeatherRepository = new Mock<IWeatherRepository>();
            _mockExternalWeatherService = new Mock<IExternalWeatherService>();
            _weatherService = new WeathAPI.Core.WeatherService(_mockWeatherRepository.Object, _mockExternalWeatherService.Object);
        }

        [TestMethod]
        public async Task GetWeatherDetailsAsync_WithCachedDataNotExpired_ReturnsCachedData()
        {
            // Arrange
            var cityName = "London";
            var cachedWeather = new WeatherDataBuilder()
                .WithCityName(cityName)
                .WithLastUpdated(DateTime.UtcNow.AddMinutes(-10))
                .Build();
            cachedWeather.CreatedAt = DateTime.UtcNow.AddMinutes(-10); // Recent cache

            _mockWeatherRepository.Setup(r => r.GetWeatherByCityAsync(cityName))
                .ReturnsAsync(cachedWeather);

            // Act
            var result = await _weatherService.GetWeatherDetailsAsync(cityName);

            // Assert
            result.Should().NotBeNull();
            result.Should().BeEquivalentTo(cachedWeather);
            _mockExternalWeatherService.Verify(s => s.FetchWeatherDataAsync(It.IsAny<string>()), Times.Never);
        }

        [TestMethod]
        public async Task GetWeatherDetailsAsync_WithForceRefresh_FetchesFromExternalApi()
        {
            // Arrange
            var cityName = "London";
            var cachedWeather = WeatherDataBuilder.CreateSample(cityName);
            var freshWeather = new WeatherDataBuilder()
                .WithCityName(cityName)
                .WithTemperature(20.0)
                .Build();

            _mockWeatherRepository.Setup(r => r.GetWeatherByCityAsync(cityName))
                .ReturnsAsync(cachedWeather);
            _mockExternalWeatherService.Setup(s => s.FetchWeatherDataAsync(cityName))
                .ReturnsAsync(freshWeather);
            _mockWeatherRepository.Setup(r => r.UpdateWeatherDataAsync(It.IsAny<WeatherData>()))
                .ReturnsAsync(freshWeather);

            // Act
            var result = await _weatherService.GetWeatherDetailsAsync(cityName, forceRefresh: true);

            // Assert
            result.Should().NotBeNull();
            result.Temperature.Should().Be(20.0);
            _mockExternalWeatherService.Verify(s => s.FetchWeatherDataAsync(cityName), Times.Once);
        }

        [TestMethod]
        public async Task GetWeatherDetailsAsync_WithExpiredCache_FetchesFromExternalApi()
        {
            // Arrange
            var cityName = "London";
            var expiredWeather = WeatherDataBuilder.CreateSample(cityName);
            expiredWeather.CreatedAt = DateTime.UtcNow.AddHours(-2); // Expired cache

            var freshWeather = new WeatherDataBuilder()
                .WithCityName(cityName)
                .WithTemperature(18.0)
                .Build();

            _mockWeatherRepository.Setup(r => r.GetWeatherByCityAsync(cityName))
                .ReturnsAsync(expiredWeather);
            _mockExternalWeatherService.Setup(s => s.FetchWeatherDataAsync(cityName))
                .ReturnsAsync(freshWeather);
            _mockWeatherRepository.Setup(r => r.UpdateWeatherDataAsync(It.IsAny<WeatherData>()))
                .ReturnsAsync(freshWeather);

            // Act
            var result = await _weatherService.GetWeatherDetailsAsync(cityName);

            // Assert
            result.Should().NotBeNull();
            result.Temperature.Should().Be(18.0);
            _mockExternalWeatherService.Verify(s => s.FetchWeatherDataAsync(cityName), Times.Once);
        }

        [TestMethod]
        public async Task GetWeatherDetailsAsync_WithNoCachedData_FetchesFromExternalApi()
        {
            // Arrange
            var cityName = "Paris";
            var freshWeather = WeatherDataBuilder.CreateSample(cityName);

            _mockWeatherRepository.Setup(r => r.GetWeatherByCityAsync(cityName))
                .ReturnsAsync((WeatherData?)null);
            _mockExternalWeatherService.Setup(s => s.FetchWeatherDataAsync(cityName))
                .ReturnsAsync(freshWeather);
            _mockWeatherRepository.Setup(r => r.CreateWeatherDataAsync(It.IsAny<WeatherData>()))
                .ReturnsAsync(freshWeather);

            // Act
            var result = await _weatherService.GetWeatherDetailsAsync(cityName);

            // Assert
            result.Should().NotBeNull();
            result.CityName.Should().Be(cityName);
            _mockWeatherRepository.Verify(r => r.CreateWeatherDataAsync(It.IsAny<WeatherData>()), Times.Once);
        }

        [TestMethod]
        public async Task GetWeatherDetailsAsync_WhenExternalApiFails_ReturnsCachedData()
        {
            // Arrange
            var cityName = "London";
            var expiredWeather = WeatherDataBuilder.CreateSample(cityName);
            expiredWeather.CreatedAt = DateTime.UtcNow.AddHours(-2); // Expired cache

            _mockWeatherRepository.Setup(r => r.GetWeatherByCityAsync(cityName))
                .ReturnsAsync(expiredWeather);
            _mockExternalWeatherService.Setup(s => s.FetchWeatherDataAsync(cityName))
                .ReturnsAsync((WeatherData?)null); // External API fails

            // Act
            var result = await _weatherService.GetWeatherDetailsAsync(cityName);

            // Assert
            result.Should().NotBeNull();
            result.Should().BeEquivalentTo(expiredWeather);
        }

        [TestMethod]
        public async Task GetWeatherDetailsAsync_WhenExternalApiFailsAndNoCachedData_ReturnsNull()
        {
            // Arrange
            var cityName = "UnknownCity";

            _mockWeatherRepository.Setup(r => r.GetWeatherByCityAsync(cityName))
                .ReturnsAsync((WeatherData?)null);
            _mockExternalWeatherService.Setup(s => s.FetchWeatherDataAsync(cityName))
                .ReturnsAsync((WeatherData?)null);

            // Act
            var result = await _weatherService.GetWeatherDetailsAsync(cityName);

            // Assert
            result.Should().BeNull();
        }
    }
}
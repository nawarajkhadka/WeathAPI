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
    public class SearchWeatherAsyncTests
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
        public async Task SearchWeatherAsync_WithEmptySearchTerm_ReturnsAllWeatherData()
        {
            // Arrange
            var expectedWeatherData = new List<WeatherData>
            {
                WeatherDataBuilder.CreateSample("London"),
                WeatherDataBuilder.CreateSample("Paris")
            };
            _mockWeatherRepository.Setup(r => r.GetAllWeatherDataAsync())
                .ReturnsAsync(expectedWeatherData);

            // Act
            var result = await _weatherService.SearchWeatherAsync(string.Empty);

            // Assert
            result.Should().NotBeNull();
            result.Should().HaveCount(2);
            result.Should().BeEquivalentTo(expectedWeatherData);
        }

        [TestMethod]
        public async Task SearchWeatherAsync_WithSearchTermAndNoSort_ReturnsFilteredData()
        {
            // Arrange
            var searchTerm = "London";
            var expectedWeatherData = new List<WeatherData>
            {
                WeatherDataBuilder.CreateSample("London")
            };
            _mockWeatherRepository.Setup(r => r.SearchWeatherDataAsync(searchTerm))
                .ReturnsAsync(expectedWeatherData);

            // Act
            var result = await _weatherService.SearchWeatherAsync(searchTerm);

            // Assert
            result.Should().NotBeNull();
            result.Should().HaveCount(1);
            result.First().CityName.Should().Be("London");
        }

        [TestMethod]
        public async Task SearchWeatherAsync_WithSearchTermAndTemperatureSort_ReturnsSortedData()
        {
            // Arrange
            var searchTerm = "test";
            var searchResults = new List<WeatherData>
            {
                new WeatherDataBuilder().WithCityName("CityA").WithTemperature(25.0).Build(),
                new WeatherDataBuilder().WithCityName("CityB").WithTemperature(15.0).Build(),
                new WeatherDataBuilder().WithCityName("CityC").WithTemperature(20.0).Build()
            };

            _mockWeatherRepository.Setup(r => r.SearchWeatherDataAsync(searchTerm))
                .ReturnsAsync(searchResults);

            // Act
            var result = await _weatherService.SearchWeatherAsync(searchTerm, "temperature", true);

            // Assert
            result.Should().NotBeNull();
            var resultList = result.ToList();
            resultList.Should().HaveCount(3);
            resultList[0].Temperature.Should().Be(15.0);
            resultList[1].Temperature.Should().Be(20.0);
            resultList[2].Temperature.Should().Be(25.0);
        }

        [TestMethod]
        public async Task SearchWeatherAsync_WithSearchTermAndTemperatureSortDescending_ReturnsSortedDataDescending()
        {
            // Arrange
            var searchTerm = "test";
            var searchResults = new List<WeatherData>
            {
                new WeatherDataBuilder().WithCityName("CityA").WithTemperature(15.0).Build(),
                new WeatherDataBuilder().WithCityName("CityB").WithTemperature(25.0).Build(),
                new WeatherDataBuilder().WithCityName("CityC").WithTemperature(20.0).Build()
            };

            _mockWeatherRepository.Setup(r => r.SearchWeatherDataAsync(searchTerm))
                .ReturnsAsync(searchResults);

            // Act
            var result = await _weatherService.SearchWeatherAsync(searchTerm, "temperature", false);

            // Assert
            result.Should().NotBeNull();
            var resultList = result.ToList();
            resultList.Should().HaveCount(3);
            resultList[0].Temperature.Should().Be(25.0);
            resultList[1].Temperature.Should().Be(20.0);
            resultList[2].Temperature.Should().Be(15.0);
        }

        [TestMethod]
        public async Task SearchWeatherAsync_WithEmptySearchTermAndSort_ReturnsSortedAllData()
        {
            // Arrange
            var allWeatherData = new List<WeatherData>
            {
                new WeatherDataBuilder().WithCityName("Paris").Build(),
                new WeatherDataBuilder().WithCityName("London").Build(),
                new WeatherDataBuilder().WithCityName("Berlin").Build()
            };

            _mockWeatherRepository.Setup(r => r.GetSortedWeatherDataAsync("cityname", true))
                .ReturnsAsync(allWeatherData.OrderBy(w => w.CityName));

            // Act
            var result = await _weatherService.SearchWeatherAsync(string.Empty, "cityname", true);

            // Assert
            result.Should().NotBeNull();
            var resultList = result.ToList();
            resultList.Should().HaveCount(3);
            resultList[0].CityName.Should().Be("Berlin");
            resultList[1].CityName.Should().Be("London");
            resultList[2].CityName.Should().Be("Paris");
        }
    }
}
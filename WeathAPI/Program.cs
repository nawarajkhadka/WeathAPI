using Microsoft.Extensions.DependencyInjection;
using MongoNet;
using WeathAPI.Contracts.Models;
using WeathAPI.Core;
using WeathAPI.Infra;
using WeathAPI.Mappings;
using WeathAPI.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var configuration = builder.Configuration;

// Configure MongoDB settings using MongoDbOptions
var mongoDbOptions = new MongoDbOptions();
configuration.GetSection(MongoDbOptions.SectionName).Bind(mongoDbOptions);
builder.Services.Configure<MongoDbOptions>(
    configuration.GetSection(MongoDbOptions.SectionName)
);

// Configure OpenWeatherMap settings
var openWeatherMapSettings = new OpenWeatherMapSettings();
configuration.GetSection(OpenWeatherMapSettings.ConfigSection).Bind(openWeatherMapSettings);
builder.Services.Configure<OpenWeatherMapSettings>(
    configuration.GetSection(OpenWeatherMapSettings.ConfigSection)
);

// Add HttpClient for external API calls
builder.Services.AddHttpClient<IExternalWeatherService, ExternalWeatherService>();

// Add repository layer
builder.Services.AddScoped<IWeatherRepository, WeatherRepository>();
// Add core services
builder.Services.AddScoped<IExternalWeatherService, ExternalWeatherService>();
builder.Services.AddScoped<IWeatherService, WeatherService>();

builder.Services.AddAutoMapper(cfg => cfg.AddProfile<WeatherMappingProfile>());
var app = builder.Build();

// Enable Swagger in all environments (for demo/development purposes)
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "WeatherAPI v1");
    c.RoutePrefix = string.Empty; // This makes Swagger UI available at root URL
});

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
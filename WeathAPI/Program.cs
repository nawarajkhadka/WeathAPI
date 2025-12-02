using MongoNet;
using WeathAPI.Contracts.Models;
using WeathAPI.Core;
using WeathAPI.Infra;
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

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

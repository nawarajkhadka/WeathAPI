using WeathAPI.Contracts.Models;
using WeathAPI.Core;
using WeathAPI.Infra;
using WeathAPI.Mappings;
using WeathAPI.Models;
using AutoMapper;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var configuration = builder.Configuration;

builder.Services.Configure<MongoDbOptions>(options =>
{
    options.ConnectionString = Environment.GetEnvironmentVariable("MongoDB__ConnectionString")
                               ?? configuration["MongoDB:ConnectionString"]
                               ?? "mongodb://localhost:27017";

    options.DatabaseName = Environment.GetEnvironmentVariable("MongoDB__DatabaseName")
                          ?? configuration["MongoDB:DatabaseName"]
                          ?? "WeatherAPI";
});

builder.Services.Configure<OpenWeatherMapSettings>(options =>
{
    configuration.GetSection(OpenWeatherMapSettings.ConfigSection).Bind(options);

    var envApiKey = Environment.GetEnvironmentVariable("OpenWeatherMap__ApiKey");
    if (!string.IsNullOrEmpty(envApiKey))
    {
        options.ApiKey = envApiKey;
    }
});

builder.Services.AddHttpClient<IExternalWeatherService, ExternalWeatherService>();
builder.Services.AddScoped<IWeatherRepository, WeatherRepository>();
builder.Services.AddScoped<IExternalWeatherService, ExternalWeatherService>();
builder.Services.AddScoped<IWeatherService, WeatherService>();
builder.Services.AddAutoMapper(cfg => cfg.AddProfile<WeatherMappingProfile>());
builder.Services.AddDatabaseInitializer();


var app = builder.Build();
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "WeatherAPI v1");
    c.RoutePrefix = string.Empty; 
});

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

app.Run();
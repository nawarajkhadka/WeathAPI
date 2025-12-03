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

// Configure MongoDB settings with environment variable override
builder.Services.Configure<MongoDbOptions>(options =>
{
    // First try environment variables, then fall back to configuration
    options.ConnectionString = Environment.GetEnvironmentVariable("MongoDB__ConnectionString")
                               ?? configuration["MongoDB:ConnectionString"]
                               ?? "mongodb://localhost:27017";

    options.DatabaseName = Environment.GetEnvironmentVariable("MongoDB__DatabaseName")
                          ?? configuration["MongoDB:DatabaseName"]
                          ?? "WeatherAPI";
});

// Configure OpenWeatherMap settings with environment variable override  
builder.Services.Configure<OpenWeatherMapSettings>(options =>
{
    configuration.GetSection(OpenWeatherMapSettings.ConfigSection).Bind(options);

    // Override with environment variable if available
    var envApiKey = Environment.GetEnvironmentVariable("OpenWeatherMap__ApiKey");
    if (!string.IsNullOrEmpty(envApiKey))
    {
        options.ApiKey = envApiKey;
    }
});

// Add HttpClient for external API calls
builder.Services.AddHttpClient<IExternalWeatherService, ExternalWeatherService>();

// Add repository layer
builder.Services.AddScoped<IWeatherRepository, WeatherRepository>();

// Add core services
builder.Services.AddScoped<IExternalWeatherService, ExternalWeatherService>();
builder.Services.AddScoped<IWeatherService, WeatherService>();
builder.Services.AddAutoMapper(cfg => cfg.AddProfile<WeatherMappingProfile>());

var app = builder.Build();

// Enable Swagger in all environments
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "WeatherAPI v1");
    c.RoutePrefix = string.Empty; // Makes Swagger available at root URL
});

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Add health check endpoint
app.MapGet("/health", () => Results.Ok(new { status = "healthy", timestamp = DateTime.UtcNow }));

app.Run();
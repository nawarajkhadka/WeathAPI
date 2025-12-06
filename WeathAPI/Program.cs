using WeathAPI.Contracts.Models;
using WeathAPI.Core;
using WeathAPI.Infra;
using WeathAPI.Models;
using WeathAPI.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Identity.Web;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// Add MSAL Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(builder.Configuration.GetSection("AzureAd"));

builder.Services.AddAuthorization();

// Add Resilience with Polly - This handles HttpClient registration with policies
builder.Services.AddResilience(builder.Configuration);

// Simple Swagger Configuration
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Weath API Assignment",
        Version = "v1",
        Description = "Weath API Assignment basic API"
    });

    // Enable annotations for Swagger definitions
    c.EnableAnnotations();

    // Exclude internal models from Swagger documentation
    c.SchemaFilter<ExcludeInternalModelsFilter>();

    // Add JWT Bearer authentication to Swagger
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Enter your JWT token"
    });

    // Add OAuth2 authentication to Swagger for Azure AD
    var azureAdConfig = builder.Configuration.GetSection("AzureAd");
    var tenantId = Environment.GetEnvironmentVariable("AzureAd__TenantId")
                   ?? azureAdConfig["TenantId"];
    var clientId = Environment.GetEnvironmentVariable("AzureAd__ClientId")
                   ?? azureAdConfig["ClientId"];

    c.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.OAuth2,
        Flows = new OpenApiOAuthFlows
        {
            Implicit = new OpenApiOAuthFlow
            {
                AuthorizationUrl = new Uri($"https://login.microsoftonline.com/{tenantId}/oauth2/v2.0/authorize"),
                TokenUrl = new Uri($"https://login.microsoftonline.com/{tenantId}/oauth2/v2.0/token"),
                Scopes = new Dictionary<string, string>
                {
                    { $"api://{clientId}/access_as_user", "Access API as user" }
                }
            }
        }
    });

    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        },
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "oauth2"
                }
            },
            new[] { $"api://{clientId}/access_as_user" }
        }
    });
});

var configuration = builder.Configuration;

// Configure application settings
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

// Register application services
// Note: HttpClient for IExternalWeatherService is registered in AddResilience() with Polly policies
builder.Services.AddScoped<IWeatherRepository, WeatherRepository>();
builder.Services.AddScoped<IExternalWeatherService, ExternalWeatherService>();
builder.Services.AddScoped<IWeatherService, WeatherService>();
builder.Services.AddDatabaseInitializer();

var app = builder.Build();

// Configure HTTP request pipeline

// Enable Swagger for all environments
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "WeatherAPI v1");
    c.RoutePrefix = "weathapi";

    // Configure OAuth2 for Swagger UI
    var azureAdConfig = configuration.GetSection("AzureAd");
    var clientId = Environment.GetEnvironmentVariable("AzureAd__ClientId")
                   ?? azureAdConfig["ClientId"];

    c.OAuthClientId(clientId);
    c.OAuthUsePkce();
    c.OAuthScopeSeparator(" ");
});

// Redirect from default swagger route to our custom route
app.MapGet("/swagger/index.html", () => Results.Redirect("/weathapi")).ExcludeFromDescription();

// Apply middleware in correct order
app.UseHttpsRedirection();

// Apply resilience middleware early in the pipeline (rate limiting, timeouts)
app.UseResilience();

app.UseAuthentication();
app.UseAuthorization();

// Map API controllers
app.MapControllers();

// Health check endpoint
app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    timestamp = DateTime.UtcNow,
    environment = app.Environment.EnvironmentName
})).ExcludeFromDescription();

app.Run();

// Custom filter to exclude internal models from Swagger
public class ExcludeInternalModelsFilter : Swashbuckle.AspNetCore.SwaggerGen.ISchemaFilter
{
    public void Apply(Microsoft.OpenApi.Models.OpenApiSchema schema, Swashbuckle.AspNetCore.SwaggerGen.SchemaFilterContext context)
    {
        // Exclude models from internal namespaces
        if (context.Type.Namespace != null &&
            (context.Type.Namespace.Contains("WeathAPI.Models") ||
             context.Type.Namespace.Contains("WeathAPI.Core") ||
             context.Type.Namespace.Contains("WeathAPI.Infra") ||
             context.Type.Namespace.Contains("Microsoft")))
        {
            // Mark schema as not visible in Swagger
            schema.Properties?.Clear();
            schema.Description = "Internal model - not exposed in API";
        }
    }
}
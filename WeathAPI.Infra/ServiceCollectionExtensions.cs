using Microsoft.Extensions.DependencyInjection;

namespace WeathAPI.Infra
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddDatabaseInitializer(this IServiceCollection services)
        {
            services.AddScoped<IDatabaseInitializer, DatabaseInitializer>();
            return services;
        }
    }
}
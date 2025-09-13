using Microsoft.Extensions.DependencyInjection;
using RentCar.Infrastructure.Storage;

namespace RentCar.Web
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddStorageServices(this IServiceCollection services)
        {
            services.AddScoped<IImageStorage, LocalImageStorage>();
            return services;
        }
    }
}

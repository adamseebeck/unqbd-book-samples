using WarehouseApi.Persistence;
using WarehouseApi.Services;

namespace WarehouseApi.Configuration;

public static class ServiceRegistrationExtensions
{
    public static IServiceCollection AddWarehouseServices(this IServiceCollection services)
    {
        services.AddSingleton<InMemoryWarehouseStore>();

        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IInventoryService, InventoryService>();
        services.AddScoped<IOrderService, OrderService>();

        return services;
    }
}

// PersistenceServiceCollectionExtensions.cs
public static class PersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<WarehouseDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("WarehouseDatabase"),
                sqlOptions => sqlOptions.MigrationsAssembly("WarehouseApi")));

        services.AddScoped<IProductService, EfProductService>();
        services.AddScoped<IWarehouseService, EfWarehouseService>();
        services.AddScoped<IInventoryService, EfInventoryService>();
        services.AddScoped<IOrderService, EfOrderService>();

        return services;
    }
}

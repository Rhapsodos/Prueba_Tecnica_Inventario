using Inventario.Application.Abstractions;
using Inventario.Application.Categories;
using Inventario.Application.Categories.Queries;
using Inventario.Application.Common;
using Inventario.Application.Movements;
using Inventario.Application.Movements.Queries;
using Inventario.Application.Products;
using Inventario.Application.Products.Queries;
using Inventario.Infrastructure.Configuration;
using Inventario.Infrastructure.Persistence;
using Inventario.Infrastructure.ReadSide;
using Inventario.Infrastructure.ReadSide.Categories;
using Inventario.Infrastructure.ReadSide.Movements;
using Inventario.Infrastructure.ReadSide.Products;
using Inventario.Infrastructure.WriteSide;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
namespace Inventario.Infrastructure
{
    public static class InfrastructureServiceCollectionExtensions
    {
        public static IServiceCollection AddInfrastructure(this IServiceCollection services)
        {
            services.AddOptions<DatabaseOptions>()
                .Configure<IConfiguration>((options, configuration) =>
                    options.ConnectionString = configuration[DatabaseOptions.ConnectionVariable] ?? string.Empty)
                .Validate(options => options.IsConfigured, DatabaseOptions.MissingConnectionMessage)
                .ValidateOnStart();
            services.AddDbContext<InventoryReadDbContext>((provider, builder) => builder
                .UseSqlServer(provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString)
                .UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking));
            services.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();
            services.AddScoped<SqlCommandRunner>();
            services.AddScoped<ICategoryWriteRepository, CategoryWriteRepository>();
            services.AddScoped<IProductWriteRepository, ProductWriteRepository>();
            services.AddScoped<IInventoryMovementWriteRepository, InventoryMovementWriteRepository>();

            return services.AddQueryHandlers();
        }
        private static IServiceCollection AddQueryHandlers(this IServiceCollection services)
        {
            services.AddScoped<IQueryHandler<GetCategoriesQuery, IReadOnlyList<CategoryResponse>>, GetCategoriesQueryHandler>();
            services.AddScoped<IQueryHandler<GetCategoryByIdQuery, CategoryResponse>, GetCategoryByIdQueryHandler>();
            services.AddScoped<IQueryHandler<GetProductsQuery, PagedResult<ProductResponse>>, GetProductsQueryHandler>();
            services.AddScoped<IQueryHandler<GetProductByIdQuery, ProductResponse>, GetProductByIdQueryHandler>();
            services.AddScoped<IQueryHandler<GetProductMovementsQuery, IReadOnlyList<InventoryMovementResponse>>, GetProductMovementsQueryHandler>();
            services.AddScoped<IQueryHandler<GetInventoryMovementByIdQuery, InventoryMovementResponse>, GetInventoryMovementByIdQueryHandler>();

            return services;
        }
    }
}

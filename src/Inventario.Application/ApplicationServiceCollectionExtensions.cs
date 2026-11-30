using FluentValidation;
using Inventario.Application.Abstractions;
using Inventario.Application.Categories;
using Inventario.Application.Categories.Commands;
using Inventario.Application.Movements.Commands;
using Inventario.Application.Products;
using Inventario.Application.Products.Commands;
using Inventario.Application.Validation;
using Microsoft.Extensions.DependencyInjection;
namespace Inventario.Application
{
    public static class ApplicationServiceCollectionExtensions
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddValidatorsFromAssemblyContaining<CreateCategoryCommandValidator>(ServiceLifetime.Singleton);
            services.AddScoped<CategoryRules>();
            services.AddScoped<ProductRules>();
            services.AddCommandHandler<CreateCategoryCommand, int, CreateCategoryCommandHandler>();
            services.AddCommandHandler<UpdateCategoryCommand, Unit, UpdateCategoryCommandHandler>();
            services.AddCommandHandler<DeleteCategoryCommand, Unit, DeleteCategoryCommandHandler>();
            services.AddCommandHandler<CreateProductCommand, int, CreateProductCommandHandler>();
            services.AddCommandHandler<UpdateProductCommand, Unit, UpdateProductCommandHandler>();
            services.AddCommandHandler<DeleteProductCommand, Unit, DeleteProductCommandHandler>();
            services.AddCommandHandler<RegisterInventoryMovementCommand, long, RegisterInventoryMovementCommandHandler>();

            return services;
        }
        public static IServiceCollection AddCommandHandler<TCommand, TResult, THandler>(this IServiceCollection services)
            where THandler : class, ICommandHandler<TCommand, TResult>
        {
            services.AddScoped<THandler>();
            services.AddScoped<ICommandHandler<TCommand, TResult>>(provider => new ValidationCommandHandlerDecorator<TCommand, TResult>(
                provider.GetRequiredService<THandler>(),
                provider.GetServices<IValidator<TCommand>>()));

            return services;
        }
    }
}

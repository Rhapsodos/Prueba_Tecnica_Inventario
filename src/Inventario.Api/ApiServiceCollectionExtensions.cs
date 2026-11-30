using System.Text.Json.Serialization;
using Inventario.Api.Errors;
namespace Inventario.Api
{
    public static class ApiServiceCollectionExtensions
    {
        public static IServiceCollection AddInventoryApi(this IServiceCollection services)
        {
            services
                .AddControllers(options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
                .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(null, allowIntegerValues: false)))
                .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = InvalidModelStateResponse.Create);
            services.AddProblemDetails();
            services.AddExceptionHandler<ApiExceptionHandler>();
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen();

            return services;
        }
        public static WebApplication UseInventoryApi(this WebApplication app)
        {
            ArgumentNullException.ThrowIfNull(app);
            app.UseExceptionHandler();
            app.UseSwagger();
            app.UseSwaggerUI();
            app.MapControllers();

            return app;
        }
    }
}

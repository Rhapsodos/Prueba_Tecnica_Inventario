using System.Text.Json.Serialization;
using Inventario.Api.Documentation;
using Inventario.Api.Errors;
using Inventario.Api.Security;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.SwaggerGen;
namespace Inventario.Api
{
    public static class ApiServiceCollectionExtensions
    {
        public const string HealthPath = "/health";
        public static IServiceCollection AddInventoryApi(this IServiceCollection services)
        {
            services
                .AddControllers(options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
                .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter(null, allowIntegerValues: false)))
                .ConfigureApiBehaviorOptions(options => options.InvalidModelStateResponseFactory = InvalidModelStateResponse.Create);
            services.AddProblemDetails(options => options.CustomizeProblemDetails = StatusProblemDetails.Customize);
            services.AddExceptionHandler<ApiExceptionHandler>();
            services.AddOAuthSecurity();
            services.AddHealthChecks();
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen();
            services.AddTransient<IConfigureOptions<SwaggerGenOptions>, SwaggerGenOptionsSetup>();

            return services;
        }
        public static WebApplication UseInventoryApi(this WebApplication app)
        {
            ArgumentNullException.ThrowIfNull(app);
            app.UseExceptionHandler();
            app.UseStatusCodePages();
            app.UseSwagger();
            app.UseSwaggerUI(options => options.EnablePersistAuthorization());
            app.UseAuthentication();
            app.UseAuthorization();
            app.MapControllers();
            app.MapHealthChecks(HealthPath).AllowAnonymous();

            return app;
        }
    }
}

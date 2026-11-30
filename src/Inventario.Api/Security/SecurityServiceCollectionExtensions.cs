using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
namespace Inventario.Api.Security
{
    public static class SecurityServiceCollectionExtensions
    {
        public static IServiceCollection AddOAuthSecurity(this IServiceCollection services)
        {
            services.AddOptions<OAuthOptions>()
                .Configure<IConfiguration>((options, configuration) => options.ReadFrom(configuration))
                .Validate(options => options.IsConfigured, OAuthOptions.MissingSettingsMessage)
                .ValidateOnStart();
            services.AddSingleton<IConfigureOptions<JwtBearerOptions>, JwtBearerOptionsSetup>();
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
            services.AddAuthorization(AddScopePolicies);

            return services;
        }
        private static void AddScopePolicies(AuthorizationOptions options)
        {
            options.AddPolicy(AccessScopes.Read, ScopePolicy(AccessScopes.Read));
            options.AddPolicy(AccessScopes.Write, ScopePolicy(AccessScopes.Write));
            options.FallbackPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build();
        }
        private static AuthorizationPolicy ScopePolicy(string scope) =>
            new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .RequireAssertion(context => AccessScopes.IsGranted(context.User, scope))
                .Build();
    }
}

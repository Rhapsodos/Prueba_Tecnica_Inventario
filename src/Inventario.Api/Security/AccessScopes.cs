using System.Security.Claims;
namespace Inventario.Api.Security
{
    public static class AccessScopes
    {
        public const string ClaimType = "scope";
        public const string Read = "inventario.read";
        public const string Write = "inventario.write";
        public static bool IsGranted(ClaimsPrincipal user, string scope)
        {
            ArgumentNullException.ThrowIfNull(user);

            return user.FindAll(ClaimType)
                .SelectMany(claim => claim.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries))
                .Contains(scope, StringComparer.Ordinal);
        }
    }
}

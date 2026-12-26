using System.Security.Claims;
using HospitalManagement.Business.Interfaces;
using HospitalManagement.Domain.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace HospitalManagement.Web.Infrastructure
{
    /// <summary>Ends a session as soon as the account is closed or its password or roles change.</summary>
    public static class SessionValidator
    {
        private const string StampClaim = "stamp";

        public static async Task SignInAsync(HttpContext http, User user, IEnumerable<string> roles)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, $"{user.FirstName} {user.LastName}"),
                new(StampClaim, Stamp(user, roles)),
            };
            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
            await http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
        }

        public static async Task ValidateAsync(CookieValidatePrincipalContext context)
        {
            var users = context.HttpContext.RequestServices.GetRequiredService<IUserService>();
            if (Guid.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) &&
                await users.GetUserByIdAsync(id) is { IsActive: true } user &&
                context.Principal.FindFirstValue(StampClaim) == Stamp(user, await users.GetUserRolesAsync(id)))
            {
                return;
            }

            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }

        private static string Stamp(User user, IEnumerable<string> roles) =>
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(user.PasswordHash + "|" + string.Join(",", roles.Order()))));
    }
}

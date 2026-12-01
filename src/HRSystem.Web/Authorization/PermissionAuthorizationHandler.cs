using HRSystem.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;

namespace HRSystem.Web.Authorization
{
    public class PermissionAuthorizationHandler
        : AuthorizationHandler<PermissionRequirement>
    {
        private readonly UserManager<ApplicationUser>
            _userManager;

        public PermissionAuthorizationHandler(
            UserManager<ApplicationUser> userManager)
        {
            _userManager = userManager;
        }

        protected override async Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            PermissionRequirement requirement)
        {
            ApplicationUser? user =
                await _userManager.GetUserAsync(
                    context.User);

            if (user == null)
            {
                return;
            }

            IList<string> roles =
                await _userManager.GetRolesAsync(user);

            // SuperAdmin always has every function.
            if (roles.Any(role =>
                role.Equals(
                    "SuperAdmin",
                    StringComparison.OrdinalIgnoreCase)))
            {
                context.Succeed(requirement);
                return;
            }

            IList<System.Security.Claims.Claim> claims =
                await _userManager.GetClaimsAsync(user);

            bool hasPermission =
                claims.Any(claim =>
                    claim.Type ==
                        PermissionClaimTypes.Permission
                    &&
                    claim.Value.Equals(
                        requirement.Permission,
                        StringComparison.OrdinalIgnoreCase));

            if (hasPermission)
            {
                context.Succeed(requirement);
            }
        }
    }
}
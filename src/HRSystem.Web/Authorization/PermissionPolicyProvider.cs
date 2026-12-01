using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace HRSystem.Web.Authorization
{
    public class PermissionPolicyProvider
        : DefaultAuthorizationPolicyProvider
    {
        public PermissionPolicyProvider(
            IOptions<AuthorizationOptions> options)
            : base(options)
        {
        }

        public override async Task<AuthorizationPolicy?>
            GetPolicyAsync(string policyName)
        {
            AuthorizationPolicy? existingPolicy =
                await base.GetPolicyAsync(policyName);

            if (existingPolicy != null)
            {
                return existingPolicy;
            }

            if (!AppPermissions.GetAll()
                .Contains(policyName))
            {
                return null;
            }

            return new AuthorizationPolicyBuilder()
                .AddRequirements(
                    new PermissionRequirement(
                        policyName))
                .Build();
        }
    }
}
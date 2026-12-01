using Microsoft.AspNetCore.Authorization;

namespace HRSystem.Web.Authorization
{
    public class PermissionAuthorizeAttribute
        : AuthorizeAttribute
    {
        public PermissionAuthorizeAttribute(
            string permission)
        {
            Policy = permission;
        }
    }
}
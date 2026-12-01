using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRSystem.Web.ViewModels.Admin
{
    public class PermissionCheckboxViewModel
    {
        public string Name { get; set; } = "";

        public string DisplayName { get; set; } = "";

        public bool IsSelected { get; set; }
    }

    public class UserPermissionsViewModel
    {
        public string UserId { get; set; } = "";

        public string UserName { get; set; } = "";

        public string? Email { get; set; }

        public string? EmployeeCode { get; set; }

        public string? SelectedRole { get; set; }

        public List<SelectListItem> Roles { get; set; }
            = new();

        public List<PermissionCheckboxViewModel>
            Permissions
        { get; set; } = new();
    }
}
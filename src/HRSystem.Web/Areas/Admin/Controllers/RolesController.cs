using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public class RolesController : Controller
    {
        // =========================================================
        // ROLE LIST
        // GET: /Admin/Roles
        // =========================================================

        [HttpGet]
        public IActionResult Index()
        {
            var roles = new List<RoleViewModel>
            {
                new RoleViewModel
                {
                    Name = "SuperAdmin",
                    DisplayName = "Super Administrator",
                    Description = "Full access to the HR system, administration, users, roles and permissions.",
                    AccessLevel = "Full Access",
                    Color = "danger"
                },

                new RoleViewModel
                {
                    Name = "Admin",
                    DisplayName = "HR Administrator",
                    Description = "Manage HR functions, employees and employee requests.",
                    AccessLevel = "Administrative",
                    Color = "success"
                },

                new RoleViewModel
                {
                    Name = "Manager",
                    DisplayName = "Manager",
                    Description = "Review and approve requests submitted by employees.",
                    AccessLevel = "Department",
                    Color = "warning"
                },

                new RoleViewModel
                {
                    Name = "Employee",
                    DisplayName = "Employee",
                    Description = "Access employee self-service functions and submit HR requests.",
                    AccessLevel = "Personal",
                    Color = "secondary"
                }
            };

            return View(roles);
        }


        // =========================================================
        // ROLE DETAILS
        // GET: /Admin/Roles/Details?name=Admin
        // =========================================================

        [HttpGet]
        public IActionResult Details(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return BadRequest();
            }

            var role = GetRole(name);

            if (role == null)
            {
                return NotFound();
            }

            return View(role);
        }


        // =========================================================
        // PRIVATE METHOD
        // =========================================================

        private RoleViewModel? GetRole(string name)
        {
            var roles = new List<RoleViewModel>
            {
                new RoleViewModel
                {
                    Name = "SuperAdmin",
                    DisplayName = "Super Administrator",
                    Description = "Full access to the HR system, administration, users, roles and permissions.",
                    AccessLevel = "Full Access",
                    Color = "danger"
                },

                new RoleViewModel
                {
                    Name = "Admin",
                    DisplayName = "HR Administrator",
                    Description = "Manage HR functions, employees and employee requests.",
                    AccessLevel = "Administrative",
                    Color = "success"
                },

                new RoleViewModel
                {
                    Name = "Manager",
                    DisplayName = "Manager",
                    Description = "Review and approve requests submitted by employees.",
                    AccessLevel = "Department",
                    Color = "warning"
                },

                new RoleViewModel
                {
                    Name = "Employee",
                    DisplayName = "Employee",
                    Description = "Access employee self-service functions and submit HR requests.",
                    AccessLevel = "Personal",
                    Color = "secondary"
                }
            };

            return roles.FirstOrDefault(x =>
                x.Name.Equals(
                    name,
                    StringComparison.OrdinalIgnoreCase));
        }
    }


    // =============================================================
    // ROLE VIEW MODEL
    // =============================================================

    public class RoleViewModel
    {
        public string Name { get; set; } = "";

        public string DisplayName { get; set; } = "";

        public string Description { get; set; } = "";

        public string AccessLevel { get; set; } = "";

        public string Color { get; set; } = "";
    }
}
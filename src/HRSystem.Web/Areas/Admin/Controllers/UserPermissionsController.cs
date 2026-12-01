using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public class UserPermissionsController : Controller
    {
        // =========================================================
        // SYSTEM FUNCTIONS
        // =========================================================

        private static readonly List<SystemFunctionViewModel> SystemFunctions =
            new()
            {
                // -------------------------------------------------
                // EMPLOYEES
                // -------------------------------------------------

                new SystemFunctionViewModel
                {
                    Key = "Employees.View",
                    Module = "Employees",
                    Name = "View Employees",
                    Description = "View employee records.",
                    Icon = "bi-people"
                },

                new SystemFunctionViewModel
                {
                    Key = "Employees.Manage",
                    Module = "Employees",
                    Name = "Manage Employees",
                    Description = "Create and update employee records.",
                    Icon = "bi-person-gear"
                },


                // -------------------------------------------------
                // ATTENDANCE
                // -------------------------------------------------

                new SystemFunctionViewModel
                {
                    Key = "Attendance.View",
                    Module = "Attendance",
                    Name = "View Attendance",
                    Description = "View employee attendance records.",
                    Icon = "bi-clock-history"
                },

                new SystemFunctionViewModel
                {
                    Key = "Attendance.Manage",
                    Module = "Attendance",
                    Name = "Manage Attendance",
                    Description = "Manage manual and automatic attendance.",
                    Icon = "bi-fingerprint"
                },


                // -------------------------------------------------
                // LEAVE
                // -------------------------------------------------

                new SystemFunctionViewModel
                {
                    Key = "Leave.View",
                    Module = "Leave",
                    Name = "View Leave Requests",
                    Description = "View leave requests.",
                    Icon = "bi-calendar2-check"
                },

                new SystemFunctionViewModel
                {
                    Key = "Leave.Create",
                    Module = "Leave",
                    Name = "Create Leave Request",
                    Description = "Create employee leave requests.",
                    Icon = "bi-calendar-plus"
                },

                new SystemFunctionViewModel
                {
                    Key = "Leave.Approve",
                    Module = "Leave",
                    Name = "Approve Leave",
                    Description = "Approve or reject leave requests.",
                    Icon = "bi-person-check"
                },


                // -------------------------------------------------
                // MISSIONS
                // -------------------------------------------------

                new SystemFunctionViewModel
                {
                    Key = "Missions.View",
                    Module = "Missions",
                    Name = "View Missions",
                    Description = "View employee missions.",
                    Icon = "bi-briefcase"
                },

                new SystemFunctionViewModel
                {
                    Key = "Missions.Create",
                    Module = "Missions",
                    Name = "Create Mission",
                    Description = "Create employee mission requests.",
                    Icon = "bi-plus-circle"
                },

                new SystemFunctionViewModel
                {
                    Key = "Missions.Approve",
                    Module = "Missions",
                    Name = "Approve Missions",
                    Description = "Approve or reject mission requests.",
                    Icon = "bi-person-check"
                },


                // -------------------------------------------------
                // PERMISSIONS
                // -------------------------------------------------

                new SystemFunctionViewModel
                {
                    Key = "Permissions.View",
                    Module = "Permissions",
                    Name = "View Permissions",
                    Description = "View employee permission requests.",
                    Icon = "bi-clock"
                },

                new SystemFunctionViewModel
                {
                    Key = "Permissions.Create",
                    Module = "Permissions",
                    Name = "Create Permission",
                    Description = "Create employee permission requests.",
                    Icon = "bi-plus-circle"
                },

                new SystemFunctionViewModel
                {
                    Key = "Permissions.Approve",
                    Module = "Permissions",
                    Name = "Approve Permissions",
                    Description = "Approve or reject employee permissions.",
                    Icon = "bi-person-check"
                },


                // -------------------------------------------------
                // PAYROLL
                // -------------------------------------------------

                new SystemFunctionViewModel
                {
                    Key = "Payroll.View",
                    Module = "Payroll",
                    Name = "View Payroll",
                    Description = "View payroll information.",
                    Icon = "bi-wallet2"
                },

                new SystemFunctionViewModel
                {
                    Key = "Payroll.Manage",
                    Module = "Payroll",
                    Name = "Manage Payroll",
                    Description = "Manage payroll processing.",
                    Icon = "bi-cash-stack"
                },

                new SystemFunctionViewModel
                {
                    Key = "Payslips.View",
                    Module = "Payroll",
                    Name = "View Payslips",
                    Description = "View employee payslips.",
                    Icon = "bi-receipt"
                },


                // -------------------------------------------------
                // REPORTS
                // -------------------------------------------------

                new SystemFunctionViewModel
                {
                    Key = "Reports.View",
                    Module = "Reports",
                    Name = "View Reports",
                    Description = "View HR reports and analytics.",
                    Icon = "bi-bar-chart"
                },


                // -------------------------------------------------
                // ADMINISTRATION
                // -------------------------------------------------

                new SystemFunctionViewModel
                {
                    Key = "Admin.Users",
                    Module = "Administration",
                    Name = "Manage Users",
                    Description = "Create and manage application users.",
                    Icon = "bi-people"
                },

                new SystemFunctionViewModel
                {
                    Key = "Admin.Roles",
                    Module = "Administration",
                    Name = "Manage Roles",
                    Description = "View and manage security roles.",
                    Icon = "bi-person-badge"
                },

                new SystemFunctionViewModel
                {
                    Key = "Admin.Permissions",
                    Module = "Administration",
                    Name = "Manage User Permissions",
                    Description = "Configure user-level function access.",
                    Icon = "bi-shield-lock"
                }
            };


        // =========================================================
        // INDEX
        //
        // GET:
        // /Admin/UserPermissions
        // =========================================================

        [HttpGet]
        public IActionResult Index(
            string? search = null)
        {
            var model =
                new UserPermissionsIndexViewModel
                {
                    Search = search ?? string.Empty,

                    Modules =
                        SystemFunctions
                            .GroupBy(x => x.Module)
                            .Select(group =>
                                new PermissionModuleViewModel
                                {
                                    Name = group.Key,

                                    Functions =
                                        group.ToList()
                                })
                            .ToList()
                };


            return View(model);
        }


        // =========================================================
        // EDIT
        //
        // GET:
        // /Admin/UserPermissions/Edit/{userId}
        // =========================================================

        [HttpGet]
        public IActionResult Edit(
            string? userId)
        {
            if (string.IsNullOrWhiteSpace(userId))
            {
                return BadRequest(
                    "A user ID is required."
                );
            }


            var model =
                new UserPermissionEditViewModel
                {
                    UserId = userId,

                    Functions =
                        SystemFunctions
                            .Select(x =>
                                new UserFunctionPermissionViewModel
                                {
                                    Key = x.Key,

                                    Module = x.Module,

                                    Name = x.Name,

                                    Description =
                                        x.Description,

                                    Icon = x.Icon,

                                    Allowed = false
                                })
                            .ToList()
                };


            /*
             * IMPORTANT:
             *
             * At this point load the selected user's existing
             * permissions from your actual permission store and
             * set:
             *
             * function.Allowed = true;
             *
             * where appropriate.
             *
             * Do not pretend permissions are already persisted
             * until the project has a defined permission table,
             * claim store or authorization-policy mechanism.
             */


            return View(model);
        }


        // =========================================================
        // EDIT POST
        //
        // POST:
        // /Admin/UserPermissions/Edit
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Edit(
            UserPermissionEditViewModel model)
        {
            if (string.IsNullOrWhiteSpace(
                model.UserId))
            {
                ModelState.AddModelError(
                    nameof(model.UserId),
                    "A user is required."
                );
            }


            // =====================================================
            // VALIDATE FUNCTION KEYS
            // =====================================================

            var validFunctionKeys =
                SystemFunctions
                    .Select(x => x.Key)
                    .ToHashSet(
                        StringComparer.OrdinalIgnoreCase
                    );


            foreach (
                var function
                in model.Functions
                    ?? new List<UserFunctionPermissionViewModel>())
            {
                if (
                    string.IsNullOrWhiteSpace(
                        function.Key
                    )
                    ||
                    !validFunctionKeys.Contains(
                        function.Key
                    )
                )
                {
                    ModelState.AddModelError(
                        string.Empty,
                        "One or more selected permissions are invalid."
                    );

                    break;
                }
            }


            if (!ModelState.IsValid)
            {
                RestoreFunctionMetadata(model);

                return View(model);
            }


            /*
             * =====================================================
             * SAVE PERMISSIONS HERE
             * =====================================================
             *
             * This is intentionally not writing to an invented
             * database table.
             *
             * Connect this section to your real storage mechanism:
             *
             * Option 1:
             * Identity user claims
             *
             * Option 2:
             * UserPermissions database table
             *
             * Option 3:
             * ASP.NET Core authorization policies
             *
             * Once your actual permission entity/schema is known,
             * this method should delete/replace the user's saved
             * function permissions transactionally.
             */


            TempData["SuccessMessage"] =
                "The permission selections are valid. " +
                "Connect the controller to the application's " +
                "permission store to persist the changes.";


            return RedirectToAction(
                nameof(Edit),
                new
                {
                    userId =
                        model.UserId
                }
            );
        }


        // =========================================================
        // ROLE DEFAULTS
        //
        // GET:
        // /Admin/UserPermissions/RoleDefaults?role=Manager
        // =========================================================

        [HttpGet]
        public IActionResult RoleDefaults(
            string? role)
        {
            if (string.IsNullOrWhiteSpace(role))
            {
                return BadRequest(
                    "A role is required."
                );
            }


            var permissions =
                GetDefaultPermissionsForRole(
                    role
                );


            return Json(
                new
                {
                    role,

                    permissions
                }
            );
        }


        // =========================================================
        // DEFAULT ROLE PERMISSIONS
        // =========================================================

        private static List<string>
            GetDefaultPermissionsForRole(
                string role)
        {
            if (
                role.Equals(
                    "SuperAdmin",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                return SystemFunctions
                    .Select(x => x.Key)
                    .ToList();
            }


            if (
                role.Equals(
                    "Admin",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                return new List<string>
                {
                    "Employees.View",
                    "Employees.Manage",

                    "Attendance.View",
                    "Attendance.Manage",

                    "Leave.View",
                    "Leave.Create",
                    "Leave.Approve",

                    "Missions.View",
                    "Missions.Create",
                    "Missions.Approve",

                    "Permissions.View",
                    "Permissions.Create",
                    "Permissions.Approve",

                    "Payroll.View",
                    "Payroll.Manage",
                    "Payslips.View",

                    "Reports.View",

                    "Admin.Users",
                    "Admin.Roles",
                    "Admin.Permissions"
                };
            }


            if (
                role.Equals(
                    "Manager",
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                return new List<string>
                {
                    "Employees.View",

                    "Attendance.View",

                    "Leave.View",
                    "Leave.Create",
                    "Leave.Approve",

                    "Missions.View",
                    "Missions.Create",
                    "Missions.Approve",

                    "Permissions.View",
                    "Permissions.Create",
                    "Permissions.Approve",

                    "Reports.View"
                };
            }


            // Employee defaults

            return new List<string>
            {
                "Attendance.View",

                "Leave.View",
                "Leave.Create",

                "Missions.View",
                "Missions.Create",

                "Permissions.View",
                "Permissions.Create",

                "Payslips.View"
            };
        }


        // =========================================================
        // RESTORE FUNCTION METADATA
        //
        // Browser posts only need key + Allowed values.
        // Restore trusted labels on the server.
        // =========================================================

        private static void RestoreFunctionMetadata(
            UserPermissionEditViewModel model)
        {
            if (model.Functions == null)
            {
                model.Functions =
                    new List<UserFunctionPermissionViewModel>();

                return;
            }


            foreach (
                var submitted
                in model.Functions)
            {
                var definition =
                    SystemFunctions
                        .FirstOrDefault(x =>
                            x.Key.Equals(
                                submitted.Key ?? "",
                                StringComparison.OrdinalIgnoreCase
                            )
                        );


                if (definition == null)
                {
                    continue;
                }


                submitted.Module =
                    definition.Module;

                submitted.Name =
                    definition.Name;

                submitted.Description =
                    definition.Description;

                submitted.Icon =
                    definition.Icon;
            }
        }
    }


    // =============================================================
    // VIEW MODELS
    // =============================================================

    public class SystemFunctionViewModel
    {
        public string Key { get; set; } =
            string.Empty;

        public string Module { get; set; } =
            string.Empty;

        public string Name { get; set; } =
            string.Empty;

        public string Description { get; set; } =
            string.Empty;

        public string Icon { get; set; } =
            string.Empty;
    }


    public class PermissionModuleViewModel
    {
        public string Name { get; set; } =
            string.Empty;

        public List<SystemFunctionViewModel>
            Functions
        { get; set; } =
                new();
    }


    public class UserPermissionsIndexViewModel
    {
        public string Search { get; set; } =
            string.Empty;

        public List<PermissionModuleViewModel>
            Modules
        { get; set; } =
                new();
    }


    public class UserPermissionEditViewModel
    {
        public string UserId { get; set; } =
            string.Empty;

        public string UserName { get; set; } =
            string.Empty;

        public string EmployeeName { get; set; } =
            string.Empty;

        public string Role { get; set; } =
            string.Empty;

        public List<UserFunctionPermissionViewModel>
            Functions
        { get; set; } =
                new();
    }


    public class UserFunctionPermissionViewModel
    {
        public string Key { get; set; } =
            string.Empty;

        public string Module { get; set; } =
            string.Empty;

        public string Name { get; set; } =
            string.Empty;

        public string Description { get; set; } =
            string.Empty;

        public string Icon { get; set; } =
            string.Empty;

        public bool Allowed { get; set; }
    }
}

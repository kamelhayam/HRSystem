using HRSystem.Infrastructure.Data;
using HRSystem.Infrastructure.Identity;
using HRSystem.Infrastructure.Models.Database;
// IMPORTANT:
// Add the namespace containing your ApplicationUser class.
// Example:
// using HRSystem.Infrastructure.Identity;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace HRSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public class UsersController : Controller
    {
        private const int DefaultPageSize = 10;

        private const string EmployeeCodeClaimType = "EmployeeCode";
        private const string EmployeeNameClaimType = "EmployeeName";

        private readonly AradositeDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public UsersController(
            AradositeDbContext db,
            UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // =========================================================
        // INDEX
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            string? role,
            int page = 1,
            int pageSize = DefaultPageSize)
        {
            page = Math.Max(page, 1);

            pageSize = pageSize switch
            {
                10 => 10,
                20 => 20,
                50 => 50,
                _ => DefaultPageSize
            };

            search = search?.Trim();
            role = role?.Trim();

            var identityUsers = await _userManager.Users
                .AsNoTracking()
                .OrderBy(x => x.UserName)
                .ToListAsync();

            var rows = new List<UserListViewModel>();

            foreach (var identityUser in identityUsers)
            {
                var roles =
                    await _userManager.GetRolesAsync(identityUser);

                var claims =
                    await _userManager.GetClaimsAsync(identityUser);

                int? employeeCode =
                    GetEmployeeCode(claims);

                string employeeName =
                    claims.FirstOrDefault(x =>
                        x.Type == EmployeeNameClaimType)
                        ?.Value ?? "";

                bool isActive =
                    !identityUser.LockoutEnd.HasValue ||
                    identityUser.LockoutEnd.Value <=
                    DateTimeOffset.UtcNow;

                rows.Add(new UserListViewModel
                {
                    Id = identityUser.Id,
                    EmployeeCode = employeeCode,
                    EmployeeName = employeeName,
                    UserName = identityUser.UserName ?? "",
                    Email = identityUser.Email ?? "",
                    Role = roles.FirstOrDefault() ?? "No Role",
                    IsActive = isActive
                });
            }

            // =====================================================
            // SEARCH
            // =====================================================

            if (!string.IsNullOrWhiteSpace(search))
            {
                rows = rows
                    .Where(x =>
                        ContainsIgnoreCase(
                            x.UserName,
                            search)
                        ||
                        ContainsIgnoreCase(
                            x.Email,
                            search)
                        ||
                        ContainsIgnoreCase(
                            x.EmployeeName,
                            search)
                        ||
                        ContainsIgnoreCase(
                            x.EmployeeCode?.ToString(),
                            search))
                    .ToList();
            }

            // =====================================================
            // ROLE FILTER
            // =====================================================

            if (!string.IsNullOrWhiteSpace(role))
            {
                rows = rows
                    .Where(x =>
                        string.Equals(
                            x.Role,
                            role,
                            StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            int totalRecords = rows.Count;

            int totalPages =
                totalRecords == 0
                    ? 1
                    : (int)Math.Ceiling(
                        totalRecords / (double)pageSize);

            if (page > totalPages)
            {
                page = totalPages;
            }

            var pagedUsers = rows
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var model = new UserIndexViewModel
            {
                Users = pagedUsers,

                Search = search,

                SelectedRole = role,

                Page = page,

                PageSize = pageSize,

                TotalPages = totalPages,

                TotalRecords = totalRecords,

                AvailableRoles = new List<string>
                {
                    "SuperAdmin",
                    "Admin",
                    "HRManager", "Manager",
                    "Employee",
                }
            };

            return View(model);
        }

        // =========================================================
        // CREATE GET
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadEmployeesAsync();
            LoadRoles("Employee");

            //LoadRoles();

            return View(new UserCreateViewModel
            {
                Role = "Employee",
                IsActive = true
            });
        }

        // =========================================================
        // CREATE POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            UserCreateViewModel model)
        {
            await LoadEmployeesAsync(
                model.EmployeeCode);

            LoadRoles(model.Role);

            ValidateSelectedRole(model.Role);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // =====================================================
            // EMPLOYEE
            // =====================================================

            var employee = await _db.IntranetEmployees
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.Empcode ==
                    model.EmployeeCode!.Value);

            if (employee == null)
            {
                ModelState.AddModelError(
                    nameof(model.EmployeeCode),
                    "Selected employee was not found.");

                return View(model);
            }

            string employeeName =
                employee.Fullname?.Trim() ?? "";

            // =====================================================
            // CHECK EXISTING USERNAME
            // =====================================================

            string userName =
                model.UserName.Trim();
            string Userempcode = model.EmployeeCode.ToString();
            var existingUser =
                await _userManager.FindByNameAsync(
                    userName);

            if (existingUser != null)
            {
                ModelState.AddModelError(
                    nameof(model.UserName),
                    "This username is already in use.");
            }

            // =====================================================
            // CHECK EMAIL
            // =====================================================

            string email =
                model.Email.Trim();

            var existingEmail =
                await _userManager.FindByEmailAsync(
                    email);

            if (existingEmail != null)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "This email address is already in use.");
            }

            // =====================================================
            // CHECK EMPLOYEE LINK
            // =====================================================

            if (await IsEmployeeLinkedAsync(
                model.EmployeeCode.Value))
            {
                ModelState.AddModelError(
                    nameof(model.EmployeeCode),
                    "This employee already has a system account.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // =====================================================
            // CREATE IDENTITY USER
            // =====================================================

            var user = new ApplicationUser
            {
                UserName = userName,
                Email = email,
                EmployeeCode =int.Parse( Userempcode),
                EmailConfirmed = true,
                LockoutEnabled = true
            };

            IdentityResult createResult =
                await _userManager.CreateAsync(
                    user,
                    model.Password);

            if (!createResult.Succeeded)
            {
                AddErrors(createResult);

                return View(model);
            }

            // =====================================================
            // ADD ROLE
            // =====================================================

            IdentityResult roleResult =
                await _userManager.AddToRoleAsync(
                    user,
                    model.Role);

            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                AddErrors(roleResult);

                return View(model);
            }

            // =====================================================
            // EMPLOYEE CLAIM
            // =====================================================

            var claims = new List<Claim>
            {
                new Claim(
                    EmployeeCodeClaimType,
                    model.EmployeeCode.Value.ToString()),

                new Claim(
                    EmployeeNameClaimType,
                    employeeName)
            };

            IdentityResult claimResult =
                await _userManager.AddClaimsAsync(
                    user,
                    claims);

            if (!claimResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                AddErrors(claimResult);

                return View(model);
            }

            // =====================================================
            // ACCOUNT STATUS
            // =====================================================

            if (!model.IsActive)
            {
                user.LockoutEnd =
                    DateTimeOffset.MaxValue;

                IdentityResult updateResult =
                    await _userManager.UpdateAsync(user);

                if (!updateResult.Succeeded)
                {
                    AddErrors(updateResult);

                    return View(model);
                }
            }

            TempData["SuccessMessage"] =
                $"{employeeName} user account was created successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =========================================================
        // EDIT GET
        // =========================================================

        [HttpGet]
        public async Task<IActionResult> Edit(string? id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return BadRequest();
            }

            var user =
                await _userManager.FindByIdAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            var claims =
                await _userManager.GetClaimsAsync(user);

            var roles =
                await _userManager.GetRolesAsync(user);

            int? employeeCode =
                GetEmployeeCode(claims);

            string employeeName =
                claims.FirstOrDefault(x =>
                    x.Type ==
                    EmployeeNameClaimType)
                    ?.Value ?? "";

            bool active =
                !user.LockoutEnd.HasValue ||
                user.LockoutEnd.Value <=
                DateTimeOffset.UtcNow;

            await LoadEmployeesAsync(employeeCode);

            string selectedRole =
                roles.FirstOrDefault() ??
                "Employee";

            LoadRoles(selectedRole);

            var model =
                new UserEditViewModel
                {
                    Id = user.Id,

                    EmployeeCode =
                        employeeCode,

                    EmployeeName =
                        employeeName,

                    UserName =
                        user.UserName ?? "",

                    Email =
                        user.Email ?? "",

                    Role =
                        selectedRole,

                    IsActive =
                        active
                };

            return View(model);
        }

        // =========================================================
        // EDIT POST
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            UserEditViewModel model)
        {
            await LoadEmployeesAsync(
                model.EmployeeCode);

            LoadRoles(model.Role);

            ValidateSelectedRole(model.Role);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user =
                await _userManager.FindByIdAsync(
                    model.Id);

            if (user == null)
            {
                return NotFound();
            }

            var employee =
                await _db.IntranetEmployees
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.Empcode ==
                    model.EmployeeCode!.Value);

            if (employee == null)
            {
                ModelState.AddModelError(
                    nameof(model.EmployeeCode),
                    "Selected employee was not found.");

                return View(model);
            }

            string employeeName =
                employee.Fullname?.Trim() ?? "";

            // =====================================================
            // USERNAME CHECK
            // =====================================================

            var duplicateUser =
                await _userManager.FindByNameAsync(
                    model.UserName.Trim());

            if (duplicateUser != null &&
                duplicateUser.Id != user.Id)
            {
                ModelState.AddModelError(
                    nameof(model.UserName),
                    "Username is already in use.");
            }

            // =====================================================
            // EMAIL CHECK
            // =====================================================

            var duplicateEmail =
                await _userManager.FindByEmailAsync(
                    model.Email.Trim());

            if (duplicateEmail != null &&
                duplicateEmail.Id != user.Id)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "Email address is already in use.");
            }

            // =====================================================
            // EMPLOYEE CHECK
            // =====================================================

            if (await IsEmployeeLinkedAsync(
                model.EmployeeCode.Value,
                user.Id))
            {
                ModelState.AddModelError(
                    nameof(model.EmployeeCode),
                    "This employee is linked to another user.");
            }

            bool editingOwnAccount =
                string.Equals(
                    user.UserName,
                    User.Identity?.Name,
                    StringComparison.OrdinalIgnoreCase);

            if (editingOwnAccount &&
                !model.IsActive)
            {
                ModelState.AddModelError(
                    nameof(model.IsActive),
                    "You cannot deactivate your own account.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // =====================================================
            // UPDATE USER
            // =====================================================

            user.UserName =
                model.UserName.Trim();

            user.Email =
                model.Email.Trim();

            user.EmailConfirmed = true;

            user.LockoutEnabled = true;
            user.EmployeeCode = model.EmployeeCode;
            user.LockoutEnd =
                model.IsActive
                    ? null
                    : DateTimeOffset.MaxValue;

            IdentityResult updateResult =
                await _userManager.UpdateAsync(user);

            if (!updateResult.Succeeded)
            {
                AddErrors(updateResult);

                return View(model);
            }

            // =====================================================
            // UPDATE ROLE
            // =====================================================

            var currentRoles =
                await _userManager
                    .GetRolesAsync(user);

            if (!currentRoles.Contains(
                model.Role,
                StringComparer.OrdinalIgnoreCase))
            {
                if (currentRoles.Any())
                {
                    IdentityResult removeResult =
                        await _userManager
                            .RemoveFromRolesAsync(
                                user,
                                currentRoles);

                    if (!removeResult.Succeeded)
                    {
                        AddErrors(removeResult);

                        return View(model);
                    }
                }

                IdentityResult addResult =
                    await _userManager.AddToRoleAsync(
                        user,
                        model.Role);

                if (!addResult.Succeeded)
                {
                    AddErrors(addResult);

                    return View(model);
                }
            }

            // =====================================================
            // UPDATE EMPLOYEE CLAIMS
            // =====================================================

            await ReplaceEmployeeClaimsAsync(
                user,
                model.EmployeeCode.Value,
                employeeName);

            TempData["SuccessMessage"] =
                $"{employeeName} account was updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        // =========================================================
        // ACTIVATE / DEACTIVATE
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(
            string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                return BadRequest();
            }

            var user =
                await _userManager
                    .FindByIdAsync(id);

            if (user == null)
            {
                return NotFound();
            }

            if (string.Equals(
                user.UserName,
                User.Identity?.Name,
                StringComparison.OrdinalIgnoreCase))
            {
                TempData["ErrorMessage"] =
                    "You cannot deactivate your own account.";

                return RedirectToAction(
                    nameof(Index));
            }

            bool currentlyActive =
                !user.LockoutEnd.HasValue ||
                user.LockoutEnd.Value <=
                DateTimeOffset.UtcNow;

            user.LockoutEnabled = true;

            user.LockoutEnd =
                currentlyActive
                    ? DateTimeOffset.MaxValue
                    : null;

            IdentityResult result =
                await _userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] =
                    string.Join(
                        " ",
                        result.Errors
                            .Select(x =>
                                x.Description));

                return RedirectToAction(
                    nameof(Index));
            }

            TempData["SuccessMessage"] =
                currentlyActive
                    ? "User account was deactivated successfully."
                    : "User account was activated successfully.";

            return RedirectToAction(
                nameof(Index));
        }

        // =========================================================
        // RESET PASSWORD
        // =========================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            UserResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] =
                    "Please enter a valid password.";

                return RedirectToAction(
                    nameof(Edit),
                    new
                    {
                        id = model.Id
                    });
            }

            var user =
                await _userManager
                    .FindByIdAsync(model.Id);

            if (user == null)
            {
                return NotFound();
            }

            string token =
                await _userManager
                    .GeneratePasswordResetTokenAsync(
                        user);

            IdentityResult result =
                await _userManager
                    .ResetPasswordAsync(
                        user,
                        token,
                        model.NewPassword);

            if (!result.Succeeded)
            {
                TempData["ErrorMessage"] =
                    string.Join(
                        " ",
                        result.Errors.Select(
                            x =>
                                x.Description));

                return RedirectToAction(
                    nameof(Edit),
                    new
                    {
                        id = model.Id
                    });
            }

            TempData["SuccessMessage"] =
                "Password was reset successfully.";

            return RedirectToAction(
                nameof(Edit),
                new
                {
                    id = model.Id
                });
        }

        // =========================================================
        // EMPLOYEE LIST
        // =========================================================

        private async Task LoadEmployeesAsync(int? selectedEmployeeCode = null)
        {
            var employees = await _db.IntranetEmployees
                .AsNoTracking()
                .OrderBy(x => x.Empcode)
                .ToListAsync();

            ViewBag.Employees = employees
                .Select(x => new SelectListItem
                {
                    Value = x.Empcode.ToString(),

                    Text = $"{x.Empcode} - {x.Fullname}",

                    Selected =
                        selectedEmployeeCode.HasValue &&
                        x.Empcode == selectedEmployeeCode.Value
                })
                .ToList();
        }

        // =========================================================
        // ROLE LIST
        // =========================================================

        private void LoadRoles(
            string? selectedRole = null)
        {
            ViewBag.Roles =
                GetAssignableRoles()
                .Select(x =>
                    new SelectListItem
                    {
                        Value = x,

                        Text = x,

                        Selected =
                            string.Equals(
                                x,
                                selectedRole,
                                StringComparison.OrdinalIgnoreCase)
                    })
                .ToList();
        }

        private List<string> GetAssignableRoles()
        {
            var roles =
                new List<string>
                {
                    "Admin",
                   "HRManager",

                    "Manager",
                    "Employee"
                };

            if (User.IsInRole(
                "SuperAdmin"))
            {
                roles.Insert(
                    0,
                    "SuperAdmin");
            }

            return roles;
        }

        // =========================================================
        // ROLE VALIDATION
        // =========================================================

        private void ValidateSelectedRole(
            string role)
        {
            bool valid =
                GetAssignableRoles()
                .Any(x =>
                    string.Equals(
                        x,
                        role,
                        StringComparison.OrdinalIgnoreCase));

            if (!valid)
            {
                ModelState.AddModelError(
                    "Role",
                    "You are not authorized to assign this role.");
            }
        }

        // =========================================================
        // EMPLOYEE ALREADY LINKED
        // =========================================================

        private async Task<bool> IsEmployeeLinkedAsync(
            int employeeCode,
            string? excludeUserId = null)
        {
            var users =
                await _userManager.Users
                    .ToListAsync();

            foreach (var user in users)
            {
                if (!string.IsNullOrWhiteSpace(
                    excludeUserId) &&
                    user.Id == excludeUserId)
                {
                    continue;
                }

                var claims =
                    await _userManager
                        .GetClaimsAsync(user);

                int? linkedEmployee =
                    GetEmployeeCode(claims);

                if (linkedEmployee ==
                    employeeCode)
                {
                    return true;
                }
            }

            return false;
        }

        // =========================================================
        // REPLACE EMPLOYEE CLAIMS
        // =========================================================

        private async Task ReplaceEmployeeClaimsAsync(
            ApplicationUser user,
            int employeeCode,
            string employeeName)
        {
            var currentClaims =
                await _userManager
                    .GetClaimsAsync(user);

            var employeeClaims =
                currentClaims
                .Where(x =>
                    x.Type ==
                        EmployeeCodeClaimType
                    ||
                    x.Type ==
                        EmployeeNameClaimType)
                .ToList();

            if (employeeClaims.Any())
            {
                IdentityResult removeResult =
                    await _userManager
                        .RemoveClaimsAsync(
                            user,
                            employeeClaims);

                if (!removeResult.Succeeded)
                {
                    throw new InvalidOperationException(
                        string.Join(
                            " ",
                            removeResult.Errors
                                .Select(x =>
                                    x.Description)));
                }
            }

            var claims =
                new List<Claim>
                {
                    new Claim(
                        EmployeeCodeClaimType,
                        employeeCode.ToString()),

                    new Claim(
                        EmployeeNameClaimType,
                        employeeName)
                };

            IdentityResult addResult =
                await _userManager
                    .AddClaimsAsync(
                        user,
                        claims);

            if (!addResult.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join(
                        " ",
                        addResult.Errors
                            .Select(x =>
                                x.Description)));
            }
        }

        // =========================================================
        // EMPLOYEE CLAIM
        // =========================================================

        private static int? GetEmployeeCode(
            IEnumerable<Claim> claims)
        {
            string? value =
                claims.FirstOrDefault(x =>
                    x.Type ==
                    EmployeeCodeClaimType)
                ?.Value;

            if (int.TryParse(
                value,
                out int employeeCode))
            {
                return employeeCode;
            }

            return null;
        }

        // =========================================================
        // IDENTITY ERRORS
        // =========================================================

        private void AddErrors(
            IdentityResult result)
        {
            foreach (var error
                     in result.Errors)
            {
                ModelState.AddModelError(
                    "",
                    error.Description);
            }
        }

        private static bool ContainsIgnoreCase(
            string? value,
            string? search)
        {
            if (string.IsNullOrWhiteSpace(value) ||
                string.IsNullOrWhiteSpace(search))
            {
                return false;
            }

            return value.Contains(
                search,
                StringComparison.OrdinalIgnoreCase);
        }
    }

    // =============================================================
    // VIEW MODELS
    // =============================================================

    public class UserIndexViewModel
    {
        public List<UserListViewModel> Users { get; set; }
            = new();

        public string? Search { get; set; }

        public string? SelectedRole { get; set; }

        public int Page { get; set; } = 1;

        public int PageSize { get; set; } = 10;

        public int TotalPages { get; set; } = 1;

        public int TotalRecords { get; set; }

        public List<string> AvailableRoles { get; set; }
            = new();

        public bool HasPreviousPage =>
            Page > 1;

        public bool HasNextPage =>
            Page < TotalPages;
    }

    public class UserListViewModel
    {
        public string Id { get; set; } = "";

        public int? EmployeeCode { get; set; }

        public string EmployeeName { get; set; } = "";

        public string UserName { get; set; } = "";

        public string Email { get; set; } = "";

        public string Role { get; set; } = "";

        public bool IsActive { get; set; }
    }

    public class UserCreateViewModel
    {
        public List<SelectListItem> Employees { get; set; } = new();

        [Required(
            ErrorMessage =
                "Please select an employee.")]
        public int? EmployeeCode { get; set; }

        [Required]
        [StringLength(
            100,
            MinimumLength = 3)]
        public string UserName { get; set; } = "";

        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        [Required]
        public string Role { get; set; } =
            "Employee";

        [Required]
        [DataType(DataType.Password)]
        [StringLength(
            100,
            MinimumLength = 6)]
        public string Password { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        [Compare(
            nameof(Password),
            ErrorMessage =
                "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = "";

        public bool IsActive { get; set; } =
            true;
    }

    public class UserEditViewModel
    {
        [Required]
        public string Id { get; set; } = "";

        [Required]
        public int? EmployeeCode { get; set; }

        public string EmployeeName { get; set; } = "";

        [Required]
        public string UserName { get; set; } = "";

        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        [Required]
        public string Role { get; set; } =
            "Employee";

        public bool IsActive { get; set; } =
            true;
    }

    public class UserResetPasswordViewModel
    {
        [Required]
        public string Id { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        [StringLength(
            100,
            MinimumLength = 6)]
        public string NewPassword { get; set; } = "";

        [Required]
        [DataType(DataType.Password)]
        [Compare(
            nameof(NewPassword),
            ErrorMessage =
                "Passwords do not match.")]
        public string ConfirmPassword { get; set; } = "";
    }
}
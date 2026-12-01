using HRSystem.Infrastructure.Data;
using HRSystem.Infrastructure.Identity;
using HRSystem.Web.ViewModels.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using HRSystem.Web.Services;
using Microsoft.AspNetCore.WebUtilities;
using System.Text;
using System.Text.Encodings.Web;
namespace HRSystem.Web.Controllers;

public class AccountController : Controller
{
    private const string EmployeeRole = "Employee";
    private const string ManagerRole = "Manager";

    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly AradositeDbContext _hrContext;
    private readonly ILogger<AccountController> _logger;
    private readonly IAppEmailSender _emailSender;
    private static readonly string[] EmployeeCodeProperties = { "EmpCode", "EmployeeCode" };
    private static readonly string[] EmployeeNameProperties =
    {
        "EmpName", "EmployeeName", "EmpArName", "EmpNameAr",
        "EmpEnName", "EmpNameEn", "FullName", "Name"
    };

    // If another employee's manager field matches EmployeeCode, that employee is a manager.
    private static readonly string[] ManagerCodeProperties =
    {
        "MgrId", "ManagerId", "MgrCode", "ManagerCode", "SupervisorId", "SupervisorCode"
    };

    public AccountController(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        AradositeDbContext hrContext,
        ILogger<AccountController> logger,
        IAppEmailSender emailSender)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _roleManager = roleManager;
        _hrContext = hrContext;
        _logger = logger;
        _emailSender = emailSender;
    }

    [AllowAnonymous, HttpGet]
    public IActionResult Login(string? returnUrl = null)
        => User.Identity?.IsAuthenticated == true
            ? RedirectToAction("Index", "Home")
            : View(new LoginVm { ReturnUrl = returnUrl });

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginVm model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Find the Identity user using the email address
        var user = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (user == null)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        // Prevent inactive HR accounts from logging in
        if (!user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "Your account is inactive. Please contact the administrator.");
            return View(model);
        }

        // Sign in using the actual ApplicationUser
        var result = await _signInManager.PasswordSignInAsync(
            user,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            {
                return LocalRedirect(model.ReturnUrl);
            }

            return RedirectToAction("Index", "Home");
        }

        string errorMessage = result.IsLockedOut
            ? "This account is temporarily locked. Please try again later."
            : result.IsNotAllowed
                ? "This account is not allowed to sign in."
                : "Invalid email or password.";

        ModelState.AddModelError(string.Empty, errorMessage);
        return View(model);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ForgotPassword()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new ForgotPasswordViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string email = model.Email.Trim();
        var user = await _userManager.FindByEmailAsync(email);

        // Do not disclose whether the email exists to prevent account enumeration.
        if (user == null || !user.IsActive || !await _userManager.IsEmailConfirmedAsync(user))
        {
            return RedirectToAction(nameof(ForgotPasswordConfirmation));
        }

        string rawToken = await _userManager.GeneratePasswordResetTokenAsync(user);
        string encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(rawToken));

        string? resetUrl = Url.Action(
            action: nameof(ResetPassword),
            controller: "Account",
            values: new { email = user.Email, token = encodedToken },
            protocol: Request.Scheme);

        if (string.IsNullOrWhiteSpace(resetUrl))
        {
            _logger.LogError("Could not generate password reset URL for user {UserId}.", user.Id);
            ModelState.AddModelError(string.Empty, "The reset link could not be generated. Please try again.");
            return View(model);
        }

        string safeName = HtmlEncoder.Default.Encode(
            string.IsNullOrWhiteSpace(user.FullName) ? "User" : user.FullName);
        string safeResetUrl = HtmlEncoder.Default.Encode(resetUrl);

        string emailBody = $"""
        <!DOCTYPE html>
        <html>
        <body style="margin:0;padding:0;background:#f4f8f5;font-family:Arial,sans-serif;color:#24352b;">
            <div style="max-width:620px;margin:35px auto;background:#ffffff;border:1px solid #dce6df;border-radius:14px;overflow:hidden;">
                <div style="padding:25px 30px;background:#198754;color:#ffffff;">
                    <h2 style="margin:0;font-size:23px;">HR System</h2>
                    <p style="margin:6px 0 0;color:rgba(255,255,255,.82);">Password Reset Request</p>
                </div>

                <div style="padding:30px;">
                    <p>Hello {safeName},</p>
                    <p style="line-height:1.6;">
                        We received a request to reset the password for your HR System account.
                    </p>
                    <p style="margin:28px 0;text-align:center;">
                        <a href="{safeResetUrl}"
                           style="display:inline-block;padding:13px 24px;color:#ffffff;background:#198754;text-decoration:none;border-radius:8px;font-weight:bold;">
                            Reset Password
                        </a>
                    </p>
                    <p style="line-height:1.6;color:#65756b;">
                        This link expires in 2 hours. If you did not request a password reset, you can ignore this
                        email and your password will remain unchanged.
                    </p>
                    <p style="margin-top:25px;font-size:12px;color:#87948c;word-break:break-all;">
                        If the button does not work, copy and paste this link into your browser:<br />
                        {safeResetUrl}
                    </p>
                </div>
            </div>
        </body>
        </html>
        """;

        try
        {
            await _emailSender.SendEmailAsync(
                user.Email!,
                "Reset your HR System password",
                emailBody);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Could not send password reset email.");

            ModelState.AddModelError(
                string.Empty,
                $"Email error: {exception.Message}");

            return View(model);
        }
        //catch (Exception exception)
        //{
        //    // Log technical details without exposing them to the browser.
        //    _logger.LogError(
        //        exception,
        //        "Could not send password reset email for user {UserId}.",
        //        user.Id);

        //    ModelState.AddModelError(string.Empty, "The reset email could not be sent. Please try again later.");
        //    return View(model);
        //}

        return RedirectToAction(nameof(ForgotPasswordConfirmation));
    }
    [AllowAnonymous]
    [HttpGet]
    public IActionResult ForgotPasswordConfirmation()
    {
        return View();
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ResetPassword(
    string? email,
    string? token)
    {
        if (string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(token))
        {
            TempData["ResetError"] =
                "The password reset link is invalid or incomplete.";

            return RedirectToAction(
                nameof(ForgotPassword));
        }

        var model = new ResetPasswordViewModel
        {
            Email = email,
            Token = token
        };

        return View(model);
    }
    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(
    ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Find user by email
        var user = await _userManager.FindByEmailAsync(
            model.Email.Trim());

        if (user == null)
        {
            // Do not expose whether account exists
            return RedirectToAction(
                nameof(ResetPasswordConfirmation));
        }

        // Decode token received from reset link
        string decodedToken;

        try
        {
            var tokenBytes =
                WebEncoders.Base64UrlDecode(
                    model.Token);

            decodedToken =
                Encoding.UTF8.GetString(
                    tokenBytes);
        }
        catch
        {
            ModelState.AddModelError(
                string.Empty,
                "The password reset link is invalid.");

            return View(model);
        }

        // Reset Identity password
        var result =
            await _userManager.ResetPasswordAsync(
                user,
                decodedToken,
                model.Password);

        if (result.Succeeded)
        {
            // Invalidates existing authentication sessions
            await _userManager.UpdateSecurityStampAsync(user);

            _logger.LogInformation(
                "Password reset successfully for user {UserId}.",
                user.Id);

            return RedirectToAction(
                nameof(ResetPasswordConfirmation));
        }

        // Display Identity password validation errors
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(
                string.Empty,
                error.Description);
        }

        return View(model);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ResetPasswordConfirmation()
    {
        return View();
    }


    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();

        return RedirectToAction(nameof(Login),"Account",  new { area = "" });
    }

    [AllowAnonymous, HttpGet]
    public IActionResult AccessDenied() => View();




    private void AddIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
    }
  

    // ======================================================
    // REGISTER GET
    // ======================================================

    //[Authorize(Roles = "Admin,SuperAdmin")]
    [HttpGet]
    public async Task<IActionResult> Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }
        var model = new RegisterViewModel();

        await PopulateEmployeesAsync(model);

        return View(model);
    }


    // ======================================================
    // REGISTER POST
    // ======================================================

    //[Authorize(Roles = "Admin,SuperAdmin")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(
        RegisterViewModel model)
    {
        model.UserName =
            model.UserName?.Trim() ?? string.Empty;

        model.Email =
            model.Email?.Trim() ?? string.Empty;


        // ----------------------------------------------
        // Employee required
        // ----------------------------------------------

        if (!model.EmployeeCode.HasValue)
        {
            ModelState.AddModelError(
                nameof(model.EmployeeCode),
                "Please select an employee.");
        }


        // ----------------------------------------------
        // Check duplicate EmployeeCode
        // ----------------------------------------------

        if (model.EmployeeCode.HasValue)
        {
            var employeeAlreadyRegistered =
                await _userManager.Users.AnyAsync(x =>
                    x.EmployeeCode == model.EmployeeCode.Value);

            if (employeeAlreadyRegistered)
            {
                ModelState.AddModelError(
                    nameof(model.EmployeeCode),
                    "This employee already has a registered account.");
            }
        }


        // ----------------------------------------------
        // Check username
        // ----------------------------------------------

        if (!string.IsNullOrWhiteSpace(model.UserName))
        {
            var existingUser =
                await _userManager.FindByNameAsync(
                    model.UserName);

            if (existingUser != null)
            {
                ModelState.AddModelError(
                    nameof(model.UserName),
                    "This username is already registered.");
            }
        }


        // ----------------------------------------------
        // Check email
        // ----------------------------------------------

        if (!string.IsNullOrWhiteSpace(model.Email))
        {
            var existingEmail =
                await _userManager.FindByEmailAsync(
                    model.Email);

            if (existingEmail != null)
            {
                ModelState.AddModelError(
                    nameof(model.Email),
                    "This email address is already registered.");
            }
        }


        if (!ModelState.IsValid)
        {
            await PopulateEmployeesAsync(model);

            return View(model);
        }


        // ----------------------------------------------
        // Find HR employee
        // ----------------------------------------------

        var employeeCode =
            model.EmployeeCode!.Value;

        var employee = await _hrContext.IntranetEmployees
            .AsNoTracking()
            .FirstOrDefaultAsync(x =>
                x.Empcode == employeeCode);

        if (employee == null)
        {
            ModelState.AddModelError(
                nameof(model.EmployeeCode),
                "Employee could not be found.");

            await PopulateEmployeesAsync(model);

            return View(model);
        }


        // ----------------------------------------------
        // Employee Name
        // IMPORTANT:
        // Change EmpName if your real field has another
        // name.
        // ----------------------------------------------

        var employeeName =
            employee.Fullname ?? $"Employee {employeeCode}";


        // ----------------------------------------------
        // Manager determination
        //
        // Example:
        // Employee 100 is Manager if another employee
        // has MgrId = 100.
        //
        // If your manager field has another name,
        // replace MgrId.
        // ----------------------------------------------

        var deptId =
        await _hrContext.IntranetEmployees
            .AsNoTracking()
            .Where(x => x.Empcode == employeeCode)
            .Select(x => x.DeptId)
            .FirstOrDefaultAsync();

        var managerId =
            await _hrContext.IntranetDepts
                .AsNoTracking()
                .Where(x => x.DeptId == deptId)
                .Select(x => x.ManagerId)
                .FirstOrDefaultAsync();

        var isManager =
            managerId.HasValue &&
            Convert.ToInt32(managerId.Value) == employeeCode;


        var roleName =
            isManager
                ? ManagerRole
                : EmployeeRole;


        // ----------------------------------------------
        // Verify Identity role exists
        // ----------------------------------------------

        if (!await _roleManager.RoleExistsAsync(roleName))
        {
            ModelState.AddModelError(
                string.Empty,
                $"The role '{roleName}' does not exist.");

            await PopulateEmployeesAsync(model);

            return View(model);
        }


        // ----------------------------------------------
        // Create Identity user
        // ----------------------------------------------

        var user = new ApplicationUser
        {
            UserName = model.UserName,

            Email = model.Email,

            EmployeeCode = employeeCode,

            FullName = employeeName,

            IsActive = true,

            EmailConfirmed = true,

            LockoutEnabled = true
        };


        var createResult =
            await _userManager.CreateAsync(
                user,
                model.Password);


        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }

            await PopulateEmployeesAsync(model);

            return View(model);
        }


        // ----------------------------------------------
        // Assign Employee / Manager automatically
        // ----------------------------------------------

        var roleResult =
            await _userManager.AddToRoleAsync(
                user,
                roleName);


        if (!roleResult.Succeeded)
        {
            foreach (var error in roleResult.Errors)
            {
                ModelState.AddModelError(
                    string.Empty,
                    error.Description);
            }


            // Rollback user creation
            await _userManager.DeleteAsync(user);


            await PopulateEmployeesAsync(model);

            return View(model);
        }


        TempData["SuccessMessage"] =
            $"{employeeName} registered successfully as {roleName}.";


        return RedirectToAction(nameof(Register));
    }


    // ======================================================
    // POPULATE EMPLOYEE SEARCH LIST
    // ======================================================

    private async Task PopulateEmployeesAsync(RegisterViewModel model)
    {
        // =====================================================
        // 1. Get employee codes already registered in Identity
        // =====================================================
        var usedEmployeeCodes = await _userManager.Users
            .AsNoTracking()
            .Where(x => x.EmployeeCode.HasValue)
            .Select(x => x.EmployeeCode!.Value)
            .ToListAsync();

        // =====================================================
        // 2. Load employees from HR database
        //
        // IMPORTANT:
        // Do NOT use usedEmployeeCodes.Contains() here.
        // This query should stay simple for SQL Server.
        // =====================================================
        var employees = await _hrContext.IntranetEmployees
            .AsNoTracking()
            .Select(x => new { x.Empcode, x.Fullname })
            .ToListAsync();

        // =====================================================
        // 3. Filter in memory
        // =====================================================
        var availableEmployees = employees
            .Select(x => new
            {
                EmployeeCode = Convert.ToInt32(x.Empcode),
                EmployeeName = x.Fullname ?? ""
            })
            .Where(x => !usedEmployeeCodes.Contains(x.EmployeeCode) || model.EmployeeCode == x.EmployeeCode)
            .OrderBy(x => x.EmployeeName)
            .ThenBy(x => x.EmployeeCode)
            .ToList();

        // =====================================================
        // 4. Create SelectList
        // =====================================================
        model.Employees = availableEmployees
            .Select(x => new SelectListItem
            {
                Value = x.EmployeeCode.ToString(),
                Text = $"{x.EmployeeCode} - {x.EmployeeName}",
                Selected = model.EmployeeCode == x.EmployeeCode
            })
            .ToList();
    }

    // ======================================================
    // AJAX - GET AUTOMATIC EMPLOYEE ROLE
    // ======================================================

    [Authorize(Roles = "Admin,SuperAdmin")]
    [HttpGet]
    public async Task<IActionResult> GetEmployeeRole(
        int employeeCode)
    {
        var employee =
            await _hrContext.IntranetEmployees
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.Empcode == employeeCode);

        if (employee == null)
        {
            return Json(new
            {
                success = false,
                message = "Employee not found."
            });
        }

        var deptId =
            await _hrContext.IntranetEmployees
                .AsNoTracking()
                .Where(x => x.Empcode == employeeCode)
                .Select(x => x.DeptId)
                .FirstOrDefaultAsync();

        var managerId =
            await _hrContext.IntranetDepts
                .AsNoTracking()
                .Where(x => x.DeptId == deptId)
                .Select(x => x.ManagerId)
                .FirstOrDefaultAsync();

        var isManager =
            managerId.HasValue &&
            Convert.ToInt32(managerId.Value) == employeeCode;


        return Json(new
        {
            success = true,

            employeeName =
                employee.Fullname,

            role =
                isManager
                    ? ManagerRole
                    : EmployeeRole
        });
    }


    // ======================================================
    // AJAX - CHECK USERNAME
    // ======================================================

    [Authorize(Roles = "Admin,SuperAdmin")]
    [HttpGet]
    public async Task<IActionResult> CheckUserName(
        string userName)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            return Json(new
            {
                available = false,
                message = ""
            });
        }


        var user =
            await _userManager.FindByNameAsync(
                userName.Trim());


        return Json(new
        {
            available = user == null,

            message =
                user == null
                    ? "Username is available."
                    : "Username is already registered."
        });
    }


    // ======================================================
    // AJAX - CHECK EMAIL
    // ======================================================

    [Authorize(Roles = "Admin,SuperAdmin")]
    [HttpGet]
    public async Task<IActionResult> CheckEmail(
        string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return Json(new
            {
                available = false,
                message = ""
            });
        }


        var user =
            await _userManager.FindByEmailAsync(
                email.Trim());


        return Json(new
        {
            available = user == null,

            message =
                user == null
                    ? "Email is available."
                    : "Email is already registered."
        });
    }

} // <-- AccountController ENDS HERE


// ======================================================
// LOGIN VIEWMODEL
// ======================================================

public class LoginVm
{
    [Required(ErrorMessage = "Email is required."), EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [Display(Name = "Email address")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Password is required."), DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    [Display(Name = "Remember me")]
    public bool RememberMe { get; set; }

    public string? ReturnUrl { get; set; }
}
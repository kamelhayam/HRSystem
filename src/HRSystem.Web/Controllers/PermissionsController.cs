using HRSystem.Infrastructure.Data;
using HRSystem.Infrastructure.Identity;
using HRSystem.Infrastructure.Models.Database;
using HRSystem.Web.ViewModels.Permissions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;

namespace HRSystem.Web.Controllers
{
    [Authorize]
    public class PermissionsController : Controller
    {
        private readonly AradositeDbContext _db;
        private readonly UserManager<ApplicationUser> _userManager;

        public PermissionsController(
            AradositeDbContext db,
            UserManager<ApplicationUser> userManager)
        {
            _db = db;
            _userManager = userManager;
        }

        // ============================================================
        // My Permissions
        // Admin sees all requests.
        // Normal employee sees only their own requests.
        // GET: /Permissions
        // ============================================================

        // ============================================================
        // Permissions Index with pagination
        // Admin / SuperAdmin: see all employee permissions
        // Normal employee: sees only their own permissions
        // GET: /Permissions?page=1
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Index(int page = 1)
        {
            const int pageSize = 10;

            bool isAdmin = await IsAdminUserAsync();
            if (page < 1)
            {
                page = 1;
            }

            // Normal employees must be linked to an employee record;
            // Admin and SuperAdmin do not require an EmployeeCode.
            decimal? currentEmployeeCode = null;
            if (!isAdmin)
            {
                currentEmployeeCode = await GetCurrentEmployeeCodeAsync();
                if (!currentEmployeeCode.HasValue)
                {
                    TempData["ErrorMessage"] = "The current user is not linked to an employee record.";

                    return View(new PermissionIndexViewModel
                    {
                        Permissions = new List<PermissionListViewModel>(),
                        CurrentPage = 1,
                        TotalPages = 0,
                        PageSize = pageSize,
                        TotalItems = 0
                    });
                }
            }

            // Base query joining requests with employees.
            var query =
                from request in _db.TblRequests.AsNoTracking()
                join employee in _db.IntranetEmployees.AsNoTracking()
                    on request.EmpCode equals (decimal)employee.Empcode into employeeGroup
                from employee in employeeGroup.DefaultIfEmpty()
                select new
                {
                    Request = request,
                    Employee = employee
                };

            if (!isAdmin)
            {
                decimal employeeCode = currentEmployeeCode!.Value;
                query = query.Where(x => x.Request.EmpCode == employeeCode);
            }

            // Calculate pagination bounds before applying Skip/Take.
            int totalItems = await query.CountAsync();
            int totalPages = totalItems == 0
                ? 0
                : (int)Math.Ceiling(totalItems / (double)pageSize);

            if (totalPages > 0 && page > totalPages)
            {
                page = totalPages;
            }

            // Fetch only the rows for the resolved page.
            List<PermissionListViewModel> permissions = await query
                .OrderByDescending(x => x.Request.ReqId)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new PermissionListViewModel
                {
                    ReqId = x.Request.ReqId,
                    EmpCode = x.Request.EmpCode,
                    EmployeeName = x.Employee != null ? x.Employee.Fullname ?? "" : "",
                    StartDate = x.Request.StartDate,
                    EndDate = x.Request.EndDate,
                    StartTime = x.Request.StartTime,
                    EndTime = x.Request.EndTime,
                    Description = x.Request.Description,
                    Comments = x.Request.Comments,
                    Paied = x.Request.Paied,
                    Status = x.Request.Status,
                    MgrConfirm = x.Request.MgrConfirm,
                    AltEmpConfirm = x.Request.AltEmpConfirm
                })
                .ToListAsync();

            var model = new PermissionIndexViewModel
            {
                Permissions = permissions,
                CurrentPage = page,
                TotalPages = totalPages,
                PageSize = pageSize,
                TotalItems = totalItems
            };

            return View(model);
        }
        // ============================================================
        // Create GET
        // Admin sees all employees.
        // Normal employee sees only themselves.
        // GET: /Permissions/Create
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            bool isAdmin = await IsAdminUserAsync();

            var model = new PermissionFormViewModel
            {
                PermissionDate = DateTime.Today,
                StartTime = new TimeSpan(9, 0, 0),
                EndTime = new TimeSpan(10, 0, 0),
                Paied = false
            };

            // ==========================================
            // ADMIN
            // No EmployeeCode required.
            // Show all employees.
            // ==========================================
            if (isAdmin)
            {
                await LoadEmployeeListAsync(
                    model,
                    true);

                return View(model);
            }

            // ==========================================
            // NORMAL EMPLOYEE
            // ==========================================

            decimal? currentEmployeeCode =
                await GetCurrentEmployeeCodeAsync();

            if (!currentEmployeeCode.HasValue)
            {
                TempData["ErrorMessage"] =
                    "The current user is not linked to an employee record.";

                return RedirectToAction(nameof(Index));
            }

            model.EmpCode =
                currentEmployeeCode.Value;

            model.EmployeeName =
                await GetEmployeeNameAsync(
                    currentEmployeeCode.Value);

            await LoadEmployeeListAsync(
                model,
                false);

            return View(model);
        }

        // ============================================================
        // Create POST
        // POST: /Permissions/Create
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            PermissionFormViewModel model)
        {
            bool isAdmin =
                await IsAdminUserAsync();

            decimal? currentEmployeeCode = null;

            // --------------------------------------------------------
            // Determine the employee for this permission
            // --------------------------------------------------------

            if (isAdmin)
            {
                // Admin chooses an employee from the full list.
                if (!model.EmpCode.HasValue)
                {
                    ModelState.AddModelError(
                        nameof(model.EmpCode),
                        "Please select an employee.");
                }
            }
            else
            {
                // Normal employee must be linked to an employee record.
                currentEmployeeCode =
                    await GetCurrentEmployeeCodeAsync();

                if (!currentEmployeeCode.HasValue)
                {
                    ModelState.AddModelError(
                        "",
                        "The current user is not linked to an employee record.");

                    await LoadEmployeeListAsync(
                        model,
                        isAdmin: false);

                    return View(model);
                }

                // Do not trust EmpCode posted from the browser.
                model.EmpCode =
                    currentEmployeeCode.Value;
            }

            ValidatePermissionForm(model);

            if (!model.EmpCode.HasValue)
            {
                await LoadEmployeeListAsync(
                    model,
                    isAdmin);

                return View(model);
            }

            decimal selectedEmployeeCode =
                model.EmpCode.Value;

            int? selectedEmployeeCodeInt =
                ConvertDecimalEmployeeCodeToInt(
                    selectedEmployeeCode);

            if (!selectedEmployeeCodeInt.HasValue)
            {
                ModelState.AddModelError(
                    nameof(model.EmpCode),
                    "The selected employee code is invalid.");

                await LoadEmployeeListAsync(
                    model,
                    isAdmin);

                return View(model);
            }

            int employeeCode =
                selectedEmployeeCodeInt.Value;

            bool employeeExists =
                await _db.IntranetEmployees
                    .AsNoTracking()
                    .AnyAsync(x =>
                        x.Empcode == employeeCode);

            if (!employeeExists)
            {
                ModelState.AddModelError(
                    nameof(model.EmpCode),
                    "The selected employee was not found.");
            }

            // --------------------------------------------------------
            // Find the manager of the selected employee
            // --------------------------------------------------------

            int? managerCode = null;

            if (employeeExists)
            {
                managerCode =
                    await GetEmployeeManagerCodeAsync(
                        employeeCode);
            }

            /*
             * MgrId is nullable.
             *
             * Do not block Admin or employee creation when no manager
             * relationship is currently available.
             *
             * The permission will be saved with MgrId = NULL.
             */

            if (!ModelState.IsValid)
            {
                model.EmployeeName =
                    await GetEmployeeNameAsync(
                        selectedEmployeeCode);

                await LoadEmployeeListAsync(
                    model,
                    isAdmin);

                return View(model);
            }

            string permissionDate =
                FormatDateForDatabase(
                    model.PermissionDate!.Value);

            string startTime =
                FormatTimeForDatabase(
                    model.StartTime!.Value);

            string endTime =
                FormatTimeForDatabase(
                    model.EndTime!.Value);

            // Admin has no employee code, so AddBy remains NULL.
            int? addBy = null;

            if (!isAdmin &&
                currentEmployeeCode.HasValue)
            {
                addBy =
                    ConvertDecimalEmployeeCodeToInt(
                        currentEmployeeCode.Value);
            }

            try
            {
                int affectedRows =
                    await _db.Database.ExecuteSqlInterpolatedAsync(
                        $@"
                            INSERT INTO dbo.tblRequests
                            (
                                EMP_CODE,
                                StartDate,
                                EndDate,
                                StartTime,
                                EndTime,
                                Description,
                                Comments,
                                Paied,
                                Status,
                                MgrConfirm,
                                AltEmpConfirm,
                                AddBy,
                                MgrId
                            )
                            VALUES
                            (
                                {selectedEmployeeCode},
                                {permissionDate},
                                {permissionDate},
                                {startTime},
                                {endTime},
                                {model.Description},
                                {model.Comments},
                                {model.Paied},
                                {null},
                                {null},
                                {null},
                                {addBy},
                                {managerCode}
                            )
                        ");

                if (affectedRows > 0)
                {
                    if (managerCode.HasValue)
                    {
                        TempData["SuccessMessage"] =
                            "Permission request created successfully.";
                    }
                    else
                    {
                        TempData["SuccessMessage"] =
                            "Permission request created successfully. " +
                            "No manager was assigned to the selected employee.";
                    }

                    return RedirectToAction(nameof(Index));
                }

                ModelState.AddModelError(
                    "",
                    "The permission request could not be saved.");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(
                    "",
                    "An error occurred while saving the permission: " +
                    ex.Message);
            }

            await LoadEmployeeListAsync(
                model,
                isAdmin);

            return View(model);
        }

        // ============================================================
        // Details
        // Admin can view any request.
        // Employee can view only their own request.
        // GET: /Permissions/Details/5
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Details(decimal id)
        {
            bool isAdmin =
                await IsAdminUserAsync();

            TblRequest? request;

            if (isAdmin)
            {
                request =
                    await _db.TblRequests
                        .AsNoTracking()
                        .FirstOrDefaultAsync(x =>
                            x.ReqId == id);
            }
            else
            {
                decimal? currentEmployeeCode =
                    await GetCurrentEmployeeCodeAsync();

                if (!currentEmployeeCode.HasValue)
                {
                    return Unauthorized();
                }

                request =
                    await _db.TblRequests
                        .AsNoTracking()
                        .FirstOrDefaultAsync(x =>
                            x.ReqId == id &&
                            x.EmpCode ==
                                currentEmployeeCode.Value);
            }

            if (request == null)
            {
                return NotFound();
            }

            var model =
                new PermissionListViewModel
                {
                    ReqId = request.ReqId,
                    EmpCode = request.EmpCode,

                    EmployeeName =
                        await GetEmployeeNameAsync(
                            request.EmpCode),

                    StartDate = request.StartDate,
                    EndDate = request.EndDate,
                    StartTime = request.StartTime,
                    EndTime = request.EndTime,

                    Description = request.Description,
                    Comments = request.Comments,
                    Paied = request.Paied,
                    Status = request.Status,
                    MgrConfirm = request.MgrConfirm,
                    AltEmpConfirm = request.AltEmpConfirm
                };

            return View(model);
        }

        // ============================================================
        // Edit GET
        // Admin can edit any pending permission.
        // Employee can edit only their own pending permission.
        // GET: /Permissions/Edit/5
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> Edit(decimal id)
        {
            bool isAdmin =
                await IsAdminUserAsync();

            decimal? currentEmployeeCode = null;

            TblRequest? request;

            if (isAdmin)
            {
                request =
                    await _db.TblRequests
                        .AsNoTracking()
                        .FirstOrDefaultAsync(x =>
                            x.ReqId == id);
            }
            else
            {
                currentEmployeeCode =
                    await GetCurrentEmployeeCodeAsync();

                if (!currentEmployeeCode.HasValue)
                {
                    return Unauthorized();
                }

                request =
                    await _db.TblRequests
                        .AsNoTracking()
                        .FirstOrDefaultAsync(x =>
                            x.ReqId == id &&
                            x.EmpCode ==
                                currentEmployeeCode.Value);
            }

            if (request == null)
            {
                return NotFound();
            }

            if (!IsPending(request.Status))
            {
                TempData["ErrorMessage"] =
                    "Only pending permission requests can be edited.";

                return RedirectToAction(nameof(Index));
            }

            var model =
                new PermissionFormViewModel
                {
                    ReqId = request.ReqId,
                    EmpCode = request.EmpCode,

                    EmployeeName =
                        await GetEmployeeNameAsync(
                            request.EmpCode),

                    PermissionDate =
                        ParseDatabaseDate(
                            request.StartDate),

                    StartTime =
                        ParseDatabaseTime(
                            request.StartTime),

                    EndTime =
                        ParseDatabaseTime(
                            request.EndTime),

                    Description = request.Description,
                    Comments = request.Comments,
                    Paied = request.Paied ?? false,

                    Status = request.Status,
                    MgrConfirm = request.MgrConfirm,
                    AltEmpConfirm = request.AltEmpConfirm,
                    AddBy = request.AddBy
                };

            await LoadEmployeeListAsync(
                model,
                isAdmin);

            return View(model);
        }

        // ============================================================
        // Edit POST
        // POST: /Permissions/Edit/5
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            decimal id,
            PermissionFormViewModel model)
        {
            if (!model.ReqId.HasValue ||
                id != model.ReqId.Value)
            {
                return BadRequest();
            }

            bool isAdmin =
                await IsAdminUserAsync();

            decimal? currentEmployeeCode = null;

            TblRequest? existingRequest;

            if (isAdmin)
            {
                existingRequest =
                    await _db.TblRequests
                        .AsNoTracking()
                        .FirstOrDefaultAsync(x =>
                            x.ReqId == id);
            }
            else
            {
                currentEmployeeCode =
                    await GetCurrentEmployeeCodeAsync();

                if (!currentEmployeeCode.HasValue)
                {
                    return Unauthorized();
                }

                existingRequest =
                    await _db.TblRequests
                        .AsNoTracking()
                        .FirstOrDefaultAsync(x =>
                            x.ReqId == id &&
                            x.EmpCode ==
                                currentEmployeeCode.Value);
            }

            if (existingRequest == null)
            {
                return NotFound();
            }

            if (!IsPending(existingRequest.Status))
            {
                TempData["ErrorMessage"] =
                    "Only pending permission requests can be edited.";

                return RedirectToAction(nameof(Index));
            }

            decimal selectedEmployeeCode;

            if (isAdmin)
            {
                if (!model.EmpCode.HasValue)
                {
                    ModelState.AddModelError(
                        nameof(model.EmpCode),
                        "Please select an employee.");

                    selectedEmployeeCode =
                        existingRequest.EmpCode;
                }
                else
                {
                    selectedEmployeeCode =
                        model.EmpCode.Value;
                }
            }
            else
            {
                selectedEmployeeCode =
                    currentEmployeeCode!.Value;

                model.EmpCode =
                    currentEmployeeCode.Value;
            }

            ValidatePermissionForm(model);

            int? selectedEmployeeCodeInt =
                ConvertDecimalEmployeeCodeToInt(
                    selectedEmployeeCode);

            if (!selectedEmployeeCodeInt.HasValue)
            {
                ModelState.AddModelError(
                    nameof(model.EmpCode),
                    "Invalid employee code.");
            }

            int? managerCode = null;

            if (selectedEmployeeCodeInt.HasValue)
            {
                bool employeeExists =
                    await _db.IntranetEmployees
                        .AsNoTracking()
                        .AnyAsync(x =>
                            x.Empcode ==
                                selectedEmployeeCodeInt.Value);

                if (!employeeExists)
                {
                    ModelState.AddModelError(
                        nameof(model.EmpCode),
                        "The selected employee was not found.");
                }
                else
                {
                    managerCode =
                        await GetEmployeeManagerCodeAsync(
                            selectedEmployeeCodeInt.Value);
                }
            }

            if (!ModelState.IsValid)
            {
                model.EmployeeName =
                    await GetEmployeeNameAsync(
                        selectedEmployeeCode);

                await LoadEmployeeListAsync(
                    model,
                    isAdmin);

                return View(model);
            }

            string permissionDate =
                FormatDateForDatabase(
                    model.PermissionDate!.Value);

            string startTime =
                FormatTimeForDatabase(
                    model.StartTime!.Value);

            string endTime =
                FormatTimeForDatabase(
                    model.EndTime!.Value);

            try
            {
                int affectedRows =
                    await _db.Database.ExecuteSqlInterpolatedAsync(
                        $@"
                            UPDATE dbo.tblRequests
                            SET
                                EMP_CODE =
                                    {selectedEmployeeCode},

                                StartDate =
                                    {permissionDate},

                                EndDate =
                                    {permissionDate},

                                StartTime =
                                    {startTime},

                                EndTime =
                                    {endTime},

                                Description =
                                    {model.Description},

                                Comments =
                                    {model.Comments},

                                Paied =
                                    {model.Paied},

                                MgrId =
                                    {managerCode}

                            WHERE
                                Req_Id = {id}

                                AND
                                (
                                    Status IS NULL
                                    OR LTRIM(RTRIM(Status)) = ''
                                )
                        ");

                if (affectedRows == 0)
                {
                    TempData["ErrorMessage"] =
                        "The permission request was not updated. " +
                        "It may already have been approved or rejected.";

                    return RedirectToAction(nameof(Index));
                }

                TempData["SuccessMessage"] =
                    "Permission request updated successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(
                    "",
                    "An error occurred while updating the permission: " +
                    ex.Message);

                await LoadEmployeeListAsync(
                    model,
                    isAdmin);

                return View(model);
            }
        }

        // ============================================================
        // Delete
        // Admin can delete any pending request.
        // Employee can delete only their own pending request.
        // POST: /Permissions/Delete/5
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(decimal id)
        {
            bool isAdmin =
                await IsAdminUserAsync();

            try
            {
                int affectedRows;

                if (isAdmin)
                {
                    affectedRows =
                        await _db.Database.ExecuteSqlInterpolatedAsync(
                            $@"
                                DELETE FROM dbo.tblRequests
                                WHERE
                                    Req_Id = {id}
                                    AND
                                    (
                                        Status IS NULL
                                        OR LTRIM(RTRIM(Status)) = ''
                                    )
                            ");
                }
                else
                {
                    decimal? currentEmployeeCode =
                        await GetCurrentEmployeeCodeAsync();

                    if (!currentEmployeeCode.HasValue)
                    {
                        return Unauthorized();
                    }

                    affectedRows =
                        await _db.Database.ExecuteSqlInterpolatedAsync(
                            $@"
                                DELETE FROM dbo.tblRequests
                                WHERE
                                    Req_Id = {id}
                                    AND EMP_CODE =
                                        {currentEmployeeCode.Value}
                                    AND
                                    (
                                        Status IS NULL
                                        OR LTRIM(RTRIM(Status)) = ''
                                    )
                            ");
                }

                if (affectedRows == 0)
                {
                    TempData["ErrorMessage"] =
                        "Only pending permission requests can be deleted.";
                }
                else
                {
                    TempData["SuccessMessage"] =
                        "Permission request deleted successfully.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] =
                    "An error occurred while deleting the request: " +
                    ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }

        // ============================================================
        // Manager Approval
        // Admin sees all requests.
        // Manager sees requests assigned to their employee code.
        // GET: /Permissions/ManagerApproval
        // ============================================================

        [HttpGet]
        public async Task<IActionResult> ManagerApproval()
        {
            bool isAdmin =
                await IsAdminUserAsync();

            int? currentManagerCode = null;

            if (!isAdmin)
            {
                decimal? currentEmployeeCode =
                    await GetCurrentEmployeeCodeAsync();

                if (!currentEmployeeCode.HasValue)
                {
                    TempData["ErrorMessage"] =
                        "The current user is not linked to an employee record.";

                    return RedirectToAction(nameof(Index));
                }

                currentManagerCode =
                    ConvertDecimalEmployeeCodeToInt(
                        currentEmployeeCode.Value);

                if (!currentManagerCode.HasValue)
                {
                    TempData["ErrorMessage"] =
                        "The current manager employee code is invalid.";

                    return RedirectToAction(nameof(Index));
                }
            }

            var query =
                from request in _db.TblRequests.AsNoTracking()

                join employee in
                    _db.IntranetEmployees.AsNoTracking()

                    on request.EmpCode
                    equals (decimal)employee.Empcode

                    into employeeGroup

                from employee in employeeGroup.DefaultIfEmpty()

                select new
                {
                    Request = request,
                    Employee = employee
                };

            // Manager sees only assigned records.
            // Admin sees all records.
            if (!isAdmin)
            {
                int managerCode =
                    currentManagerCode!.Value;

                query = query.Where(x =>
                    x.Request.MgrId == managerCode);
            }

            List<PermissionApprovalViewModel> permissions =
                await query
                    .OrderByDescending(x => x.Request.ReqId)
                    .Select(x =>
                        new PermissionApprovalViewModel
                        {
                            ReqId = x.Request.ReqId,
                            EmpCode = x.Request.EmpCode,

                            EmployeeName =
                                x.Employee != null
                                    ? x.Employee.Fullname ?? ""
                                    : "",

                            StartDate =
                                x.Request.StartDate,

                            EndDate =
                                x.Request.EndDate,

                            StartTime =
                                x.Request.StartTime,

                            EndTime =
                                x.Request.EndTime,

                            Description =
                                x.Request.Description,

                            Comments =
                                x.Request.Comments,

                            Paied =
                                x.Request.Paied,

                            Status =
                                x.Request.Status,

                            MgrConfirm =
                                x.Request.MgrConfirm,

                            AltEmpConfirm =
                                x.Request.AltEmpConfirm,

                            IsCurrentUserManager = true,
                            IsCurrentUserAlternative = false
                        })
                    .ToListAsync();

            return View(permissions);
        }

        // ============================================================
        // Approve
        // Admin can approve any request.
        // Manager can approve assigned requests.
        // POST: /Permissions/Approve/5
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(decimal id)
        {
            bool isAdmin =
                await IsAdminUserAsync();

            int? currentManagerCode = null;

            TblRequest? request;

            if (isAdmin)
            {
                request =
                    await _db.TblRequests
                        .AsNoTracking()
                        .FirstOrDefaultAsync(x =>
                            x.ReqId == id);
            }
            else
            {
                decimal? currentEmployeeCode =
                    await GetCurrentEmployeeCodeAsync();

                if (!currentEmployeeCode.HasValue)
                {
                    return Unauthorized();
                }

                currentManagerCode =
                    ConvertDecimalEmployeeCodeToInt(
                        currentEmployeeCode.Value);

                if (!currentManagerCode.HasValue)
                {
                    return Unauthorized();
                }

                request =
                    await _db.TblRequests
                        .AsNoTracking()
                        .FirstOrDefaultAsync(x =>
                            x.ReqId == id &&
                            x.MgrId ==
                                currentManagerCode.Value);
            }

            if (request == null)
            {
                return NotFound();
            }

            //if (!CanChangeDecision(request.StartDate))
            //{
            //    TempData["ErrorMessage"] =
            //        "The decision cannot be changed because the " +
            //        "permission date has already started or passed.";

            //    return RedirectToAction(
            //        nameof(ManagerApproval));
            //}

            try
            {
                int affectedRows;

                if (isAdmin)
                {
                    affectedRows =
                        await _db.Database.ExecuteSqlInterpolatedAsync(
                            $@"
                                UPDATE dbo.tblRequests
                                SET
                                    Status = {"Y"},
                                    MgrConfirm = {true}
                                WHERE Req_Id = {id}
                            ");
                }
                else
                {
                    affectedRows =
                        await _db.Database.ExecuteSqlInterpolatedAsync(
                            $@"
                                UPDATE dbo.tblRequests
                                SET
                                    Status = {"Y"},
                                    MgrConfirm = {true}
                                WHERE
                                    Req_Id = {id}
                                    AND MgrId =
                                        {currentManagerCode!.Value}
                            ");
                }

                if (affectedRows == 0)
                {
                    TempData["ErrorMessage"] =
                        "The permission request was not found " +
                        "or is not assigned to you.";
                }
                else
                {
                    TempData["SuccessMessage"] =
                        "Permission request approved successfully.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] =
                    "An error occurred while approving the request: " +
                    ex.Message;
            }

            return RedirectToAction(
                nameof(ManagerApproval));
        }

        // ============================================================
        // Reject
        // POST: /Permissions/Reject/5
        // ============================================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(decimal id)
        {
            bool isAdmin =
                await IsAdminUserAsync();

            int? currentManagerCode = null;

            TblRequest? request;

            if (isAdmin)
            {
                request =
                    await _db.TblRequests
                        .AsNoTracking()
                        .FirstOrDefaultAsync(x =>
                            x.ReqId == id);
            }
            else
            {
                decimal? currentEmployeeCode =
                    await GetCurrentEmployeeCodeAsync();

                if (!currentEmployeeCode.HasValue)
                {
                    return Unauthorized();
                }

                currentManagerCode =
                    ConvertDecimalEmployeeCodeToInt(
                        currentEmployeeCode.Value);

                if (!currentManagerCode.HasValue)
                {
                    return Unauthorized();
                }

                request =
                    await _db.TblRequests
                        .AsNoTracking()
                        .FirstOrDefaultAsync(x =>
                            x.ReqId == id &&
                            x.MgrId ==
                                currentManagerCode.Value);
            }

            if (request == null)
            {
                return NotFound();
            }

            //if (!CanChangeDecision(request.StartDate))
            //{
            //    TempData["ErrorMessage"] =
            //        "The decision cannot be changed because the " +
            //        "permission date has already started or passed.";

            //    return RedirectToAction(
            //        nameof(ManagerApproval));
            //}

            try
            {
                int affectedRows;

                if (isAdmin)
                {
                    affectedRows =
                        await _db.Database.ExecuteSqlInterpolatedAsync(
                            $@"
                                UPDATE dbo.tblRequests
                                SET
                                    Status = {"N"},
                                    MgrConfirm = {false}
                                WHERE Req_Id = {id}
                            ");
                }
                else
                {
                    affectedRows =
                        await _db.Database.ExecuteSqlInterpolatedAsync(
                            $@"
                                UPDATE dbo.tblRequests
                                SET
                                    Status = {"N"},
                                    MgrConfirm = {false}
                                WHERE
                                    Req_Id = {id}
                                    AND MgrId =
                                        {currentManagerCode!.Value}
                            ");
                }

                if (affectedRows == 0)
                {
                    TempData["ErrorMessage"] =
                        "The permission request was not found " +
                        "or is not assigned to you.";
                }
                else
                {
                    TempData["SuccessMessage"] =
                        "Permission request rejected successfully.";
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] =
                    "An error occurred while rejecting the request: " +
                    ex.Message;
            }

            return RedirectToAction(
                nameof(ManagerApproval));
        }

        // ============================================================
        // Private helpers
        // ============================================================

        private async Task<bool> IsAdminUserAsync()
        {
            ApplicationUser? user =
                await _userManager.GetUserAsync(User);

            if (user == null)
            {
                return false;
            }

            var roles =
                await _userManager.GetRolesAsync(user);

            return roles.Any(role =>
                role.Equals(
                    "Admin",
                    StringComparison.OrdinalIgnoreCase)
                ||
                role.Equals(
                    "SuperAdmin",
                    StringComparison.OrdinalIgnoreCase));
        }
        private async Task<decimal?> GetCurrentEmployeeCodeAsync()
        {
            ApplicationUser? user =
                await _userManager.GetUserAsync(User);

            if (user == null ||
                user.EmployeeCode == null)
            {
                return null;
            }

            string employeeCodeText =
                Convert.ToString(
                    user.EmployeeCode,
                    CultureInfo.InvariantCulture) ?? "";

            if (decimal.TryParse(
                employeeCodeText,
                NumberStyles.Number,
                CultureInfo.InvariantCulture,
                out decimal employeeCode))
            {
                return employeeCode;
            }

            return null;
        }

        private async Task<string> GetEmployeeNameAsync(
            decimal employeeCode)
        {
            int? code =
                ConvertDecimalEmployeeCodeToInt(
                    employeeCode);

            if (!code.HasValue)
            {
                return "";
            }

            string? employeeName =
                await _db.IntranetEmployees
                    .AsNoTracking()
                    .Where(x =>
                        x.Empcode == code.Value)
                    .Select(x =>
                        x.Fullname)
                    .FirstOrDefaultAsync();

            return employeeName ?? "";
        }

        private async Task LoadEmployeeListAsync(
          PermissionFormViewModel model,
          bool isAdmin)
        {
            model.Employees =
                new List<SelectListItem>();

            if (isAdmin)
            {
                model.Employees =
                    await _db.IntranetEmployees
                        .AsNoTracking()
                        .Where(x => x.Empcode > 0)
                        .OrderBy(x => x.Fullname)
                        .Select(x => new SelectListItem
                        {
                            Value = x.Empcode.ToString(),
                            Text = x.Fullname ?? x.Empcode.ToString()
                        })
                        .ToListAsync();

                return;
            }

            decimal? currentEmployeeCode =
                await GetCurrentEmployeeCodeAsync();

            if (!currentEmployeeCode.HasValue)
            {
                return;
            }

            int? employeeCode =
                ConvertDecimalEmployeeCodeToInt(
                    currentEmployeeCode.Value);

            if (!employeeCode.HasValue)
            {
                return;
            }

            model.Employees =
                await _db.IntranetEmployees
                    .AsNoTracking()
                    .Where(x => x.Empcode == employeeCode.Value)
                    .Select(x => new SelectListItem
                    {
                        Value = x.Empcode.ToString(),
                        Text = x.Fullname ?? x.Empcode.ToString()
                    })
                    .ToListAsync();
        }

        private async Task<int?> GetEmployeeManagerCodeAsync(
             int employeeCode)
        {
            var deptId =
                await _db.IntranetEmployees
                    .AsNoTracking()
                    .Where(x =>
                        x.Empcode == employeeCode)
                    .Select(x =>
                        x.DeptId)
                    .FirstOrDefaultAsync();

            var managerId =
                await _db.IntranetDepts
                    .AsNoTracking()
                    .Where(x =>
                        x.DeptId == deptId)
                    .Select(x =>
                        x.ManagerId)
                    .FirstOrDefaultAsync();

            if (!managerId.HasValue)
            {
                return null;
            }

            return Convert.ToInt32(
                managerId.Value);
        }
        private void ValidatePermissionForm(
            PermissionFormViewModel model)
        {
            if (!model.PermissionDate.HasValue)
            {
                ModelState.AddModelError(
                    nameof(model.PermissionDate),
                    "Permission date is required.");
            }

            if (!model.StartTime.HasValue)
            {
                ModelState.AddModelError(
                    nameof(model.StartTime),
                    "Start time is required.");
            }

            if (!model.EndTime.HasValue)
            {
                ModelState.AddModelError(
                    nameof(model.EndTime),
                    "End time is required.");
            }

            if (model.StartTime.HasValue &&
                model.EndTime.HasValue &&
                model.EndTime.Value <=
                    model.StartTime.Value)
            {
                ModelState.AddModelError(
                    nameof(model.EndTime),
                    "End time must be later than start time.");
            }

            if (string.IsNullOrWhiteSpace(
                model.Description))
            {
                ModelState.AddModelError(
                    nameof(model.Description),
                    "Reason is required.");
            }

            if (!string.IsNullOrWhiteSpace(
                    model.Description) &&
                model.Description.Length > 255)
            {
                ModelState.AddModelError(
                    nameof(model.Description),
                    "Reason cannot exceed 255 characters.");
            }

            if (!string.IsNullOrWhiteSpace(
                    model.Comments) &&
                model.Comments.Length > 255)
            {
                ModelState.AddModelError(
                    nameof(model.Comments),
                    "Comments cannot exceed 255 characters.");
            }
        }

        private static bool IsPending(string? status)
        {
            return string.IsNullOrWhiteSpace(status);
        }

        private static string FormatDateForDatabase(
            DateTime date)
        {
            return date.ToString(
                "yyyy/MM/dd",
                CultureInfo.InvariantCulture);
        }

        private static string FormatTimeForDatabase(
            TimeSpan time)
        {
            return time.ToString(@"hh\:mm\:ss");
        }

        private static DateTime? ParseDatabaseDate(
            string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            string[] acceptedFormats =
            {
                "yyyy/MM/dd",
                "yyyy-MM-dd",
                "dd/MM/yyyy",
                "MM/dd/yyyy"
            };

            if (DateTime.TryParseExact(
                value.Trim(),
                acceptedFormats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out DateTime result))
            {
                return result;
            }

            if (DateTime.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out result))
            {
                return result;
            }

            return null;
        }

        private static TimeSpan? ParseDatabaseTime(
            string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            string[] acceptedFormats =
            {
                @"hh\:mm\:ss",
                @"hh\:mm"
            };

            if (TimeSpan.TryParseExact(
                value.Trim(),
                acceptedFormats,
                CultureInfo.InvariantCulture,
                out TimeSpan result))
            {
                return result;
            }

            if (TimeSpan.TryParse(
                value.Trim(),
                CultureInfo.InvariantCulture,
                out result))
            {
                return result;
            }

            return null;
        }

        private static bool CanChangeDecision(
            string? permissionDate)
        {
            DateTime? parsedDate =
                ParseDatabaseDate(permissionDate);

            if (!parsedDate.HasValue)
            {
                return false;
            }

            return DateTime.Today <
                   parsedDate.Value.Date;
        }

        private static int? ConvertDecimalEmployeeCodeToInt(
            decimal employeeCode)
        {
            if (employeeCode > int.MaxValue ||
                employeeCode < int.MinValue)
            {
                return null;
            }

            return decimal.ToInt32(employeeCode);
        }
    }
}
using HRSystem.Infrastructure.Data;
using HRSystem.Infrastructure.Identity;
using HRSystem.Infrastructure.Models.Database;
using HRSystem.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace HRSystem.Web.Controllers;

//[Authorize(Roles = "SuperAdmin,HRAdmin,HRManager")]
[Authorize]
public class LeavesController : Controller
{

    private readonly AradositeDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;



    public LeavesController(
        AradositeDbContext db,
        UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // ============================================================
    // INDEX
    // ============================================================
    [Authorize(Roles = "Employee,Manager,Admin,SuperAdmin")]
    public async Task<IActionResult> Index(string? search, int? employeeCode, decimal? leaveTypeId, int page = 1)
    {
        const int pageSize = 10;
        page = Math.Max(1, page);

        var user = await _userManager.GetUserAsync(User);
        
        if (user == null) return Challenge();
       // user.EmployeeCode = user.EmployeeCode;

        bool isAdmin = User.IsInRole("Admin") || User.IsInRole("SuperAdmin");
        bool isEmployeeOrManager = User.IsInRole("Employee") || User.IsInRole("Manager");
        if ( !user.EmployeeCode.HasValue) return Forbid();

        var query = _db.TblEmpVacs.AsNoTracking().AsQueryable();

        // Non-admins only see their own requests and cannot override employeeCode via query string.
        if (!isAdmin)
        {
            int empCode = user.EmployeeCode!.Value;
            decimal empDec = Convert.ToDecimal(empCode);
            query = query.Where(x => x.EmpCode == empDec );
            employeeCode = empCode;
        }
        else if (employeeCode.HasValue)
        {
            decimal empDec = Convert.ToDecimal(employeeCode.Value);
            query = query.Where(x => x.EmpCode == empDec);
        }

        if (leaveTypeId.HasValue)
            query = query.Where(x => x.VacType.HasValue && x.VacType.Value == leaveTypeId.Value);

        var leaveData = await query.OrderByDescending(x => x.VacId).ToListAsync();

        var employeeDict = (await _db.IntranetEmployees.AsNoTracking()
            .Select(x => new { x.Empcode, Name = x.Fullname ?? "" }).ToListAsync())
            .GroupBy(x => x.Empcode).ToDictionary(x => x.Key, x => x.First().Name);

        var leaveTypeDict = (await _db.TblVacTypes.AsNoTracking()
            .Select(x => new { x.TypeId, Name = x.Description ?? "" }).ToListAsync())
            .GroupBy(x => x.TypeId).ToDictionary(x => x.Key, x => x.First().Name);

        var records = leaveData.Select(x =>
        {
            int empCode = Convert.ToInt32(x.EmpCode);
            DateTime? start = ParseLegacyDate(x.StartDate);
            DateTime? end = ParseLegacyDate(x.EndDate);

            return new LeaveListRowViewModel
            {
                Id = x.VacId,
                EmployeeCode = empCode,
                EmployeeName = employeeDict.TryGetValue(empCode, out var empName) ? empName : "-",
                LeaveTypeId = x.VacType ?? 0,
                LeaveTypeName = x.VacType.HasValue && leaveTypeDict.TryGetValue(x.VacType.Value, out var typeName) ? typeName : "-",
                StartDate = start,
                EndDate = end,
                NumberOfDays = x.Duration ?? CalculateDays(start, end),
                AlternativeEmployeeCode = x.AlterEmpId,
                AlternativeEmployeeName = x.AlterEmpId.HasValue && employeeDict.TryGetValue(x.AlterEmpId.Value, out var altName) ? altName : null,
                RequestDate = x.ReqDate,
                Notes = x.Notes,
                Status = x.Status,
                ManagerConfirmed = x.MgrConfirm,
                AlternativeEmployeeConfirmed = x.AltEmpConfirm
            };
        }).ToList();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();
            records = records.Where(x =>
                x.EmployeeCode.ToString().Contains(search) ||
                x.EmployeeName.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                x.LeaveTypeName.Contains(search, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        int totalRecords = records.Count;
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalRecords / (double)pageSize));
        if (page > totalPages) page = totalPages;

        return View(new LeaveListViewModel
        {
            Search = search,
            EmployeeCode = employeeCode,
            LeaveTypeId = leaveTypeId,
            Employees = isAdmin ? await GetEmployeeItemsAsync() : new List<SelectListItem>(),
            LeaveTypes = await GetLeaveTypeItemsAsync(),
            Records = records.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalRecords = totalRecords
        });
    }


    private async Task<int?> GetCurrentEmployeeCodeAsync()
    {
        var user =
            await _userManager.GetUserAsync(User);

        return user?.EmployeeCode;
    }
    // ============================================================
    // CREATE GET
    // ============================================================

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model =
            new LeaveRequestViewModel
            {
                StartDate =
                    DateTime.Today,

                EndDate =
                    DateTime.Today
            };

        await PopulateListsAsync(model);

        return View(model);
    }

    // ============================================================
    // CREATE POST
    // ============================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        LeaveRequestViewModel model)
    {
        ValidateRequest(model);

        if (!ModelState.IsValid)
        {
            await PopulateListsAsync(model);

            return View(model);
        }

        var overlap =
            await HasOverlappingLeaveAsync(
                model.EmployeeCode!.Value,
                model.StartDate!.Value,
                model.EndDate!.Value,
                null);

        if (overlap)
        {
            ModelState.AddModelError(
                "",
                "Employee already has a leave request during this period.");

            await PopulateListsAsync(model);

            return View(model);
        }

        int duration =
            CalculateDays(
                model.StartDate,
                model.EndDate);

        int? managerId =
            await GetManagerIdAsync(
                model.EmployeeCode.Value);

        var entity =
            new TblEmpVac
            {
                EmpCode =
                    model.EmployeeCode.Value,

                VacType =
                    model.LeaveTypeId,

                StartDate =
                    FormatLegacyDate(
                        model.StartDate.Value),

                EndDate =
                    FormatLegacyDate(
                        model.EndDate.Value),

                Notes =
                    model.Notes?.Trim(),

                // New application.
                // Keep approval state pending.
                Status =
                    null,

                MgrConfirm =
                    null,

                AltEmpConfirm =
                    model.AlternativeEmployeeCode.HasValue
                        ? null
                        : true,

                AddBy =
                    model.EmployeeCode.Value,

                MgrId =
                    managerId,

                ReqDate =
                    DateTime.Now,

                Duration =
                    duration,

                AlterEmpId =
                    model.AlternativeEmployeeCode,

                Guid =
                    System.Guid
                        .NewGuid()
                        .ToString()
            };

        _db.TblEmpVacs.Add(entity);

        await _db.SaveChangesAsync();

        TempData["Success"] =
            "Leave request created successfully.";

        return RedirectToAction(
            nameof(Index));
    }

    // ============================================================
    // EDIT GET
    // ============================================================

    [HttpGet]
    public async Task<IActionResult> Edit(decimal id)
    {
        var entity =
            await _db.TblEmpVacs
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.VacId == id);

        if (entity == null)
        {
            return NotFound();
        }

        var model =
            new LeaveRequestViewModel
            {
                Id =
                    entity.VacId,

                EmployeeCode =
                    Convert.ToInt32(
                        entity.EmpCode),

                LeaveTypeId =
                    entity.VacType,

                StartDate =
                    ParseLegacyDate(
                        entity.StartDate),

                EndDate =
                    ParseLegacyDate(
                        entity.EndDate),

                AlternativeEmployeeCode =
                    entity.AlterEmpId,

                Notes =
                    entity.Notes
            };

        await PopulateListsAsync(model);

        return View(model);
    }

    // ============================================================
    // EDIT POST
    // ============================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        LeaveRequestViewModel model)
    {
        if (!model.Id.HasValue)
        {
            return BadRequest();
        }

        ValidateRequest(model);

        if (!ModelState.IsValid)
        {
            await PopulateListsAsync(model);

            return View(model);
        }

        var overlap =
            await HasOverlappingLeaveAsync(
                model.EmployeeCode!.Value,
                model.StartDate!.Value,
                model.EndDate!.Value,
                model.Id.Value);

        if (overlap)
        {
            ModelState.AddModelError(
                "",
                "Employee already has a leave request during this period.");

            await PopulateListsAsync(model);

            return View(model);
        }

        var entity =
            await _db.TblEmpVacs
                .FirstOrDefaultAsync(x =>
                    x.VacId == model.Id.Value);

        if (entity == null)
        {
            return NotFound();
        }

        entity.EmpCode =
            model.EmployeeCode.Value;

        entity.VacType =
            model.LeaveTypeId;

        entity.StartDate =
            FormatLegacyDate(
                model.StartDate.Value);

        entity.EndDate =
            FormatLegacyDate(
                model.EndDate.Value);

        entity.Duration =
            CalculateDays(
                model.StartDate,
                model.EndDate);

        entity.AlterEmpId =
            model.AlternativeEmployeeCode;

        entity.Notes =
            model.Notes?.Trim();

        await _db.SaveChangesAsync();

        TempData["Success"] =
            "Leave request updated successfully.";

        return RedirectToAction(
            nameof(Index));
    }

    // ============================================================
    // DELETE
    // ============================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(decimal id)
    {
        var entity =
            await _db.TblEmpVacs
                .FirstOrDefaultAsync(x =>
                    x.VacId == id);

        if (entity == null)
        {
            TempData["Error"] =
                "Leave request was not found.";

            return RedirectToAction(
                nameof(Index));
        }

        _db.TblEmpVacs.Remove(entity);

        await _db.SaveChangesAsync();

        TempData["Success"] =
            "Leave request deleted successfully.";

        return RedirectToAction(
            nameof(Index));
    }

    // ============================================================
    // DROPDOWNS
    // ============================================================

    private async Task PopulateListsAsync(
        LeaveRequestViewModel model)
    {
        model.Employees =
            await GetEmployeeItemsAsync();

        model.LeaveTypes =
            await GetLeaveTypeItemsAsync();
    }

    private async Task<List<SelectListItem>>
        GetEmployeeItemsAsync()
    {
        return await _db.IntranetEmployees
            .AsNoTracking()
            .OrderBy(x =>
                x.Fullname)
            .Select(x =>
                new SelectListItem
                {
                    Value =
                        x.Empcode.ToString(),

                    Text =
                        x.Empcode +
                        " - " +
                        (x.Fullname ?? "")
                })
            .ToListAsync();
    }

    private async Task<List<SelectListItem>>
        GetLeaveTypeItemsAsync()
    {
        var types =
            await _db.TblVacTypes
                .AsNoTracking()
                .OrderBy(x =>
                    x.TypeId)
                .Select(x => new
                {
                    x.TypeId,
                    x.Description
                })
                .ToListAsync();

        return types
            .GroupBy(x =>
                x.TypeId)
            .Select(x =>
                x.First())
            .Select(x =>
                new SelectListItem
                {
                    Value =
                        x.TypeId.ToString(),

                    Text =
                        x.Description ?? "-"
                })
            .ToList();
    }

    // ============================================================
    // MANAGER
    // ============================================================

    private async Task<int?> GetManagerIdAsync(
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

    // ============================================================
    // VALIDATION
    // ============================================================

    private void ValidateRequest(
        LeaveRequestViewModel model)
    {
        if (model.StartDate.HasValue &&
            model.EndDate.HasValue &&
            model.EndDate.Value.Date <
            model.StartDate.Value.Date)
        {
            ModelState.AddModelError(
                nameof(model.EndDate),
                "End date must be on or after start date.");
        }

        if (model.EmployeeCode.HasValue &&
            model.AlternativeEmployeeCode.HasValue &&
            model.EmployeeCode.Value ==
            model.AlternativeEmployeeCode.Value)
        {
            ModelState.AddModelError(
                nameof(model.AlternativeEmployeeCode),
                "Employee cannot be the alternative employee for their own leave.");
        }
    }

    // ============================================================
    // OVERLAP
    // ============================================================

    private async Task<bool>
        HasOverlappingLeaveAsync(
            int employeeCode,
            DateTime startDate,
            DateTime endDate,
            decimal? excludeId)
    {
        decimal code =
            employeeCode;

        var query =
            _db.TblEmpVacs
                .AsNoTracking()
                .Where(x =>
                    x.EmpCode == code);

        if (excludeId.HasValue)
        {
            query =
                query.Where(x =>
                    x.VacId !=
                    excludeId.Value);
        }

        var requests =
            await query
                .Select(x => new
                {
                    x.StartDate,
                    x.EndDate
                })
                .ToListAsync();

        foreach (var request in requests)
        {
            var existingStart =
                ParseLegacyDate(
                    request.StartDate);

            var existingEnd =
                ParseLegacyDate(
                    request.EndDate);

            if (!existingStart.HasValue ||
                !existingEnd.HasValue)
            {
                continue;
            }

            if (startDate.Date <=
                    existingEnd.Value.Date &&
                endDate.Date >=
                    existingStart.Value.Date)
            {
                return true;
            }
        }

        return false;
    }

    // ============================================================
    // DATE HELPERS
    // ============================================================

    private static string FormatLegacyDate(
        DateTime value)
    {
        return value.ToString(
            "yyyy/MM/dd",
            CultureInfo.InvariantCulture);
    }

    private static DateTime? ParseLegacyDate(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string[] formats =
        {
            "yyyy/MM/dd",
            "yyyy-MM-dd",
            "dd/MM/yyyy",
            "dd-MM-yyyy",
            "MM/dd/yyyy"
        };

        if (DateTime.TryParseExact(
                value.Trim(),
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            return date.Date;
        }

        if (DateTime.TryParse(
                value,
                out date))
        {
            return date.Date;
        }

        return null;
    }

    private static int CalculateDays(
        DateTime? startDate,
        DateTime? endDate)
    {
        if (!startDate.HasValue ||
            !endDate.HasValue ||
            endDate.Value.Date <
            startDate.Value.Date)
        {
            return 0;
        }

        return
            (endDate.Value.Date -
             startDate.Value.Date).Days + 1;
    }






    // ============================================================
    // MANAGER APPROVALS
    // ============================================================

    [HttpGet]
    public async Task<IActionResult> ManagerApprovalsold(
       DateTime? fromDate,
       DateTime? toDate,
       int? employeeCode,
       decimal? leaveTypeId,
       string approvalStatus = "Pending",
       int page = 1)
    {
        const int pageSize = 10;

        if (page < 1)
        {
            page = 1;
        }

        if (fromDate.HasValue &&
            toDate.HasValue &&
            toDate.Value.Date < fromDate.Value.Date)
        {
            ModelState.AddModelError(
                "",
                "To Date cannot be before From Date.");

            toDate = fromDate;
        }

        // ========================================================
        // CURRENT LOGGED-IN MANAGER
        // ========================================================

        int? currentManagerCode =
            await GetCurrentEmployeeCodeAsync();

        if (!currentManagerCode.HasValue)
        {
            TempData["Error"] =
                "Your login account is not linked to an employee record.";

            return RedirectToAction(
                nameof(Index));
        }



        // ========================================================
        // LOAD EMPLOYEES AND DEPARTMENTS
        // ========================================================

        var employeeData =
            await (
                from employee in
                    _db.IntranetEmployees.AsNoTracking()

                join department in
                    _db.IntranetDepts.AsNoTracking()

                on employee.DeptId
                    equals department.DeptId

                into departmentJoin

                from department in
                    departmentJoin.DefaultIfEmpty()

                select new
                {
                    Code =
                        employee.Empcode,

                    Name =
                        employee.Fullname ?? "",

                    DepartmentName =
                        department != null
                            ? department.DeptNameConf ?? ""
                            : ""
                })
                .ToListAsync();

        var employeeNames =
            employeeData.ToDictionary(
                x => x.Code,
                x => x.Name);

        var employeeDepartments =
            employeeData.ToDictionary(
                x => x.Code,
                x => x.DepartmentName);

        string currentManagerName =
            employeeNames.TryGetValue(
                currentManagerCode.Value,
                out string? managerName)
                    ? managerName
                    : User.Identity?.Name ?? "";

        // ========================================================
        // LOAD LEAVE TYPES
        // ========================================================

        var leaveTypeData =
            await _db.TblVacTypes
                .AsNoTracking()
                .Select(x => new
                {
                    x.TypeId,

                    Name =
                        x.Description ?? ""
                })
                .ToListAsync();

        var leaveTypeNames =
            leaveTypeData
                .GroupBy(x => x.TypeId)
                .ToDictionary(
                    x => x.Key,
                    x => x.First().Name);

        // ========================================================
        // SECURITY FILTER
        //
        // Only requests assigned to the currently logged-in manager.
        // No managerId is accepted from the browser.
        // ========================================================

        var query =
            _db.TblEmpVacs
                .AsNoTracking()
                .Where(x =>
                    x.MgrId == 
                    currentManagerCode.Value   || x.AlterEmpId == currentManagerCode.Value);

        // ========================================================
        // EMPLOYEE FILTER
        // ========================================================

        if (employeeCode.HasValue)
        {
            decimal code =
                employeeCode.Value;

            query =
                query.Where(x =>
                    x.EmpCode == code);
        }

        // ========================================================
        // LEAVE TYPE FILTER
        // ========================================================

        if (leaveTypeId.HasValue)
        {
            query =
                query.Where(x =>
                    x.VacType.HasValue &&
                    x.VacType.Value ==
                    leaveTypeId.Value);
        }

        // ========================================================
        // STATUS FILTER
        // ========================================================

        approvalStatus =
            string.IsNullOrWhiteSpace(
                approvalStatus)
                ? "Pending"
                : approvalStatus;

        switch (approvalStatus)
        {
            case "Approved":

                query =
                    query.Where(x =>
                        x.MgrConfirm == true &&
                        x.Status == true);

                break;

            case "Rejected":

                query =
                    query.Where(x =>
                        x.MgrConfirm == false ||
                        x.Status == false);

                break;

            case "WaitingAlternative":

                query =
                    query.Where(x =>
                        x.Status == null &&
                        x.AlterEmpId.HasValue &&
                        x.AltEmpConfirm != true);

                break;

            case "All":

                break;

            default:

                /*
                 * These requests are ready for manager approval.
                 * If an alternative employee exists, that employee
                 * must have approved first.
                 */
                query =
                    query.Where(x =>
                        x.Status == null &&
                        x.MgrConfirm == null &&
                        (
                            !x.AlterEmpId.HasValue ||
                            x.AltEmpConfirm == true
                        ));

                approvalStatus =
                    "Pending";

                break;
        }

        var leaveRecords =
            await query
                .OrderByDescending(x =>
                    x.ReqDate)
                .ThenByDescending(x =>
                    x.VacId)
                .ToListAsync();

        // ========================================================
        // MAP RECORDS
        // ========================================================

        IEnumerable<LeaveApprovalRowViewModel> records =
            leaveRecords.Select(x =>
            {
                int empCode =
                    Convert.ToInt32(
                        x.EmpCode);

                DateTime? startDate =
                    ParseLegacyDate(
                        x.StartDate);

                DateTime? endDate =
                    ParseLegacyDate(
                        x.EndDate);

                return new LeaveApprovalRowViewModel
                {
                    Id =
                        x.VacId,

                    EmployeeCode =
                        empCode,

                    EmployeeName =
                        employeeNames.TryGetValue(
                            empCode,
                            out string? employeeName)
                                ? employeeName
                                : "-",

                    DepartmentName =
                        employeeDepartments.TryGetValue(
                            empCode,
                            out string? departmentName)
                                ? departmentName
                                : "-",

                    LeaveTypeId =
                        x.VacType,

                    LeaveTypeName =
                        x.VacType.HasValue &&
                        leaveTypeNames.TryGetValue(
                            x.VacType.Value,
                            out string? typeName)
                                ? typeName
                                : "-",

                    StartDate =
                        startDate,

                    EndDate =
                        endDate,

                    Duration =
                        x.Duration ??
                        CalculateDays(
                            startDate,
                            endDate),

                    ManagerId =
                        x.MgrId,

                    ManagerName =
                        currentManagerName,

                    AlternativeEmployeeCode =
                        x.AlterEmpId,

                    AlternativeEmployeeName =
                        x.AlterEmpId.HasValue &&
                        employeeNames.TryGetValue(
                            x.AlterEmpId.Value,
                            out string? alternativeName)
                                ? alternativeName
                                : "-",

                    AlternativeEmployeeConfirmed =
                        x.AltEmpConfirm,

                    ManagerConfirmed =
                        x.MgrConfirm,

                    Status =
                        x.Status,

                    RequestDate =
                        x.ReqDate,

                    Notes =
                        x.Notes
                };
            });

        // ========================================================
        // DATE FILTER
        //
        // Includes requests whose period overlaps selected period.
        // ========================================================

        if (fromDate.HasValue)
        {
            records =
                records.Where(x =>
                    x.EndDate.HasValue &&
                    x.EndDate.Value.Date >=
                    fromDate.Value.Date);
        }

        if (toDate.HasValue)
        {
            records =
                records.Where(x =>
                    x.StartDate.HasValue &&
                    x.StartDate.Value.Date <=
                    toDate.Value.Date);
        }

        var filteredRecords =
            records.ToList();

        // ========================================================
        // PAGINATION
        // ========================================================

        int totalRecords =
            filteredRecords.Count;

        int totalPages =
            Math.Max(
                1,
                (int)Math.Ceiling(
                    totalRecords /
                    (double)pageSize));

        if (page > totalPages)
        {
            page = totalPages;
        }

        var pageRecords =
            filteredRecords
                .Skip(
                    (page - 1) *
                    pageSize)
                .Take(pageSize)
                .ToList();

        // ========================================================
        // VIEW MODEL
        // ========================================================

        var model =
            new LeaveApprovalViewModel
            {
                FromDate =
                    fromDate,

                ToDate =
                    toDate,

                EmployeeCode =
                    employeeCode,

                /*
                 * Informational only.
                 * The manager cannot change it from the screen.
                 */
                ManagerId =
                    currentManagerCode.Value,

                LeaveTypeId =
                    leaveTypeId,

                ApprovalStatus =
                    approvalStatus,

                Employees =
                    employeeData
                        .OrderBy(x => x.Name)
                        .Select(x =>
                            new SelectListItem
                            {
                                Value =
                                    x.Code.ToString(),

                                Text =
                                    x.Code +
                                    " - " +
                                    x.Name
                            })
                        .ToList(),

                /*
                 * No manager dropdown is needed.
                 * Keep the list empty if the ViewModel still has it.
                 */
                Managers =
                    new List<SelectListItem>(),

                LeaveTypes =
                    leaveTypeData
                        .GroupBy(x =>
                            x.TypeId)
                        .Select(x =>
                            x.First())
                        .OrderBy(x =>
                            x.TypeId)
                        .Select(x =>
                            new SelectListItem
                            {
                                Value =
                                    x.TypeId.ToString(),

                                Text =
                                    x.Name
                            })
                        .ToList(),

                Records =
                    pageRecords,

                Page =
                    page,

                PageSize =
                    pageSize,

                TotalRecords =
                    totalRecords
            };

        ViewBag.CurrentManagerCode =
            currentManagerCode.Value;

        ViewBag.CurrentManagerName =
            currentManagerName;

        return View(model);
    }




    [HttpGet]
    public async Task<IActionResult> ManagerApprovals(
    DateTime? fromDate,
    DateTime? toDate,
    int? employeeCode,
    decimal? leaveTypeId,
    string approvalStatus = "Pending",
    int page = 1)
    {
        const int pageSize = 10;
        page = Math.Max(1, page);

        if (fromDate.HasValue && toDate.HasValue && toDate.Value.Date < fromDate.Value.Date)
        {
            ModelState.AddModelError("", "To Date cannot be before From Date.");
            toDate = fromDate;
        }

        // Current logged-in employee (may act as manager or alternative employee)
        int? currentEmpCode = await GetCurrentEmployeeCodeAsync();
        if (!currentEmpCode.HasValue)
        {
            TempData["Error"] = "Your login account is not linked to an employee record.";
            return RedirectToAction(nameof(Index));
        }

        int loggedInEmployeeCode = currentEmpCode.Value;
        decimal loggedInCode = loggedInEmployeeCode;

        // Load lookups: employees, departments, and leave types
        var employeeData = await (
            from employee in _db.IntranetEmployees.AsNoTracking()
            join department in _db.IntranetDepts.AsNoTracking()
                on employee.DeptId equals department.DeptId into departmentJoin
            from department in departmentJoin.DefaultIfEmpty()
            select new
            {
                Code = employee.Empcode,
                Name = employee.Fullname ?? string.Empty,
                DepartmentName = department != null ? (department.DeptNameConf ?? string.Empty) : string.Empty
            })
            .ToListAsync();

        var employeeNames = employeeData
            .GroupBy(x => x.Code)
            .ToDictionary(x => x.Key, x => x.First().Name);

        var employeeDepartments = employeeData
            .GroupBy(x => x.Code)
            .ToDictionary(x => x.Key, x => x.First().DepartmentName);

        string currentEmployeeName = employeeNames.TryGetValue(loggedInEmployeeCode, out string? loggedInName)
            ? loggedInName
            : User.Identity?.Name ?? string.Empty;

        var leaveTypeData = await _db.TblVacTypes
            .AsNoTracking()
            .Select(x => new
            {
                x.TypeId,
                Name = x.Description ?? string.Empty
            })
            .ToListAsync();

        var leaveTypeNames = leaveTypeData
            .GroupBy(x => x.TypeId)
            .ToDictionary(x => x.Key, x => x.First().Name);

        // Base query: restrict strictly to requests where current user is manager or alternative
        var query = _db.TblEmpVacs
            .AsNoTracking()
            .Where(x => x.MgrId == loggedInCode || x.AlterEmpId == loggedInCode);

        if (employeeCode.HasValue)
        {
            decimal selectedEmployeeCode = employeeCode.Value;
            query = query.Where(x => x.EmpCode == selectedEmployeeCode);
        }

        if (leaveTypeId.HasValue)
        {
            query = query.Where(x => x.VacType.HasValue && x.VacType.Value == leaveTypeId.Value);
        }

        approvalStatus = string.IsNullOrWhiteSpace(approvalStatus)
            ? "Pending"
            : approvalStatus.Trim();

        query = approvalStatus switch
        {
            "Approved" => query.Where(x =>
                (x.MgrId == loggedInCode && x.MgrConfirm == true) ||
                (x.AlterEmpId == loggedInCode && x.AltEmpConfirm == true)),

            "Rejected" => query.Where(x =>
                (x.MgrId == loggedInCode && x.MgrConfirm == false) ||
                (x.AlterEmpId == loggedInCode && x.AltEmpConfirm == false)),

            "WaitingAlternative" => query.Where(x =>
                x.MgrId == loggedInCode &&
                x.Status == null &&
                x.MgrConfirm == null &&
                x.AlterEmpId.HasValue &&
                x.AltEmpConfirm == null),

            "All" => query,

            _ => SetPendingFilter(query, loggedInCode, out approvalStatus)
        };

        var leaveRecords = await query
            .OrderByDescending(x => x.ReqDate)
            .ThenByDescending(x => x.VacId)
            .ToListAsync();

        // Map entities to row view models
        var records = leaveRecords.Select(x =>
        {
            int empCode = Convert.ToInt32(x.EmpCode);
            DateTime? startDate = ParseLegacyDate(x.StartDate);
            DateTime? endDate = ParseLegacyDate(x.EndDate);

            string managerName = "-";
            if (x.MgrId.HasValue)
            {
                int managerCode = Convert.ToInt32(x.MgrId.Value);
                if (employeeNames.TryGetValue(managerCode, out string? foundManagerName))
                {
                    managerName = foundManagerName;
                }
            }

            string alternativeEmployeeName = "-";
            if (x.AlterEmpId.HasValue)
            {
                int altCode = Convert.ToInt32(x.AlterEmpId.Value);
                if (employeeNames.TryGetValue(altCode, out string? foundAltName))
                {
                    alternativeEmployeeName = foundAltName;
                }
            }

            return new LeaveApprovalRowViewModel
            {
                Id = x.VacId,
                EmployeeCode = empCode,
                EmployeeName = employeeNames.TryGetValue(empCode, out string? empName) ? empName : "-",
                DepartmentName = employeeDepartments.TryGetValue(empCode, out string? deptName) ? deptName : "-",
                LeaveTypeId = x.VacType,
                LeaveTypeName = x.VacType.HasValue && leaveTypeNames.TryGetValue(x.VacType.Value, out string? typeName) ? typeName : "-",
                StartDate = startDate,
                EndDate = endDate,
                Duration = x.Duration ?? CalculateDays(startDate, endDate),
                ManagerId = x.MgrId,
                ManagerName = managerName,
                AlternativeEmployeeCode = x.AlterEmpId,
                AlternativeEmployeeName = alternativeEmployeeName,
                AlternativeEmployeeConfirmed = x.AltEmpConfirm,
                ManagerConfirmed = x.MgrConfirm,
                Status = x.Status,
                RequestDate = x.ReqDate,
                Notes = x.Notes,

                // Current logged-in employee role flags
                IsCurrentUserManager = x.MgrId.HasValue && x.MgrId.Value == loggedInCode,
                IsCurrentUserAlternative = x.AlterEmpId.HasValue && x.AlterEmpId.Value == loggedInCode
            };








        });

        // Overlap date filter on parsed legacy dates
        if (fromDate.HasValue)
        {
            records = records.Where(x => x.EndDate.HasValue && x.EndDate.Value.Date >= fromDate.Value.Date);
        }

        if (toDate.HasValue)
        {
            records = records.Where(x => x.StartDate.HasValue && x.StartDate.Value.Date <= toDate.Value.Date);
        }

        var filteredRecords = records.ToList();

        // Pagination
        int totalRecords = filteredRecords.Count;
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalRecords / (double)pageSize));
        page = Math.Min(page, totalPages);

        var pageRecords = filteredRecords
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        var model = new LeaveApprovalViewModel
        {
            FromDate = fromDate,
            ToDate = toDate,
            EmployeeCode = employeeCode,
            ManagerId = loggedInEmployeeCode, // Holds current logged-in employee code (manager or alternative)
            LeaveTypeId = leaveTypeId,
            ApprovalStatus = approvalStatus,
            Employees = employeeData
                .OrderBy(x => x.Name)
                .Select(x => new SelectListItem
                {
                    Value = x.Code.ToString(),
                    Text = $"{x.Code} - {x.Name}"
                })
                .ToList(),
            Managers = new List<SelectListItem>(),
            LeaveTypes = leaveTypeData
                .GroupBy(x => x.TypeId)
                .Select(x => x.First())
                .OrderBy(x => x.TypeId)
                .Select(x => new SelectListItem
                {
                    Value = x.TypeId.ToString(),
                    Text = x.Name
                })
                .ToList(),
            Records = pageRecords,
            Page = page,
            PageSize = pageSize,
            TotalRecords = totalRecords
        };

        ViewBag.CurrentManagerCode = loggedInEmployeeCode;
        ViewBag.CurrentManagerName = currentEmployeeName;
        ViewBag.CurrentEmployeeCode = loggedInEmployeeCode;
        ViewBag.CurrentEmployeeName = currentEmployeeName;

        return View(model);
    }

    private static IQueryable<TblEmpVac> SetPendingFilter(
        IQueryable<TblEmpVac> query,
        decimal loggedInCode,
        out string normalizedStatus)
    {
        normalizedStatus = "Pending";

        return query.Where(x =>
            x.Status == null &&
            (
                (x.MgrId == loggedInCode &&
                 x.MgrConfirm == null &&
                 (!x.AlterEmpId.HasValue || x.AltEmpConfirm == true))
                ||
                (x.AlterEmpId == loggedInCode && x.AltEmpConfirm == null)
            ));
    }



    // ============================================================
    // MANAGER APPROVE
    // ============================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ManagerApprove(decimal id)
    {
        int? currentManagerCode =
            await GetCurrentEmployeeCodeAsync();

        if (!currentManagerCode.HasValue)
        {
            return Forbid();
        }

        var request =
            await _db.TblEmpVacs
                .FirstOrDefaultAsync(x =>
                    x.VacId == id);

        if (request == null)
        {
            return NotFound();
        }

        // Only the assigned manager may approve.
        if (request.MgrId !=
            currentManagerCode.Value)
        {
            return Forbid();
        }

        //if (request.Status != null ||
        //    request.MgrConfirm != null)
        //{
        //    TempData["Error"] =
        //        "This request has already been processed.";

        //    return RedirectToAction(
        //        nameof(ManagerApprovals));
        //}

        if (request.AlterEmpId.HasValue &&
            request.AltEmpConfirm != true)
        {
            TempData["Error"] =
                "Alternative employee confirmation is required first.";

            return RedirectToAction(
                nameof(ManagerApprovals));
        }

        request.MgrConfirm =
            true;

        /*
         * Manager approval is currently final because the existing
         * table has no separate HR approval property.
         */
        request.Status =
            true;

        await _db.SaveChangesAsync();

        TempData["Success"] =
            "Leave request approved successfully.";

        return RedirectToAction(
            nameof(ManagerApprovals));
    }


    // ============================================================
    // MANAGER REJECT
    // ============================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ManagerReject(decimal id)
    {
        int? currentManagerCode =
            await GetCurrentEmployeeCodeAsync();

        if (!currentManagerCode.HasValue)
        {
            return Forbid();
        }

        var request =
            await _db.TblEmpVacs
                .FirstOrDefaultAsync(x =>
                    x.VacId == id);

        if (request == null)
        {
            return NotFound();
        }

        // Only the assigned manager may reject.
        if (request.MgrId !=
            currentManagerCode.Value)
        {
            return Forbid();
        }

        //if (request.Status != null ||
        //    request.MgrConfirm != null)
        //{
        //    TempData["Error"] =
        //        "This request has already been processed.";

        //    return RedirectToAction(
        //        nameof(ManagerApprovals));
        //}

        request.MgrConfirm =
            false;

        request.Status =
            false;

        await _db.SaveChangesAsync();

        TempData["Success"] =
            "Leave request rejected.";

        return RedirectToAction(
            nameof(ManagerApprovals));
    }

    private IActionResult RedirectToApprovalList(
    DateTime? fromDate,
    DateTime? toDate,
    int? employeeCode,
    int? managerId,
    decimal? leaveTypeId,
    string approvalStatus,
    int page)
    {
        return RedirectToAction(
            nameof(ManagerApprovals),
            new
            {
                fromDate =
                    fromDate?.ToString(
                        "yyyy-MM-dd"),

                toDate =
                    toDate?.ToString(
                        "yyyy-MM-dd"),

                employeeCode,
                managerId,
                leaveTypeId,
                approvalStatus,
                page
            });
    }




    // ============================================================
    // ALTERNATIVE EMPLOYEE APPROVE
    // ============================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AlternativeApprove(decimal id)
    {
        int? currentEmpCode =
            await GetCurrentEmployeeCodeAsync();

        if (!currentEmpCode.HasValue)
        {
            return Forbid();
        }

        var request =
            await _db.TblEmpVacs
                .FirstOrDefaultAsync(x =>
                    x.VacId == id);

        if (request == null)
        {
            return NotFound();
        }

        // ========================================================
        // SECURITY
        //
        // Only the employee stored in AlterEmpId
        // can approve as the alternative employee.
        // ========================================================

        if (!request.AlterEmpId.HasValue ||
            request.AlterEmpId.Value != currentEmpCode.Value)
        {
            return Forbid();
        }

        // ========================================================
        // ALREADY COMPLETED
        // ========================================================

        //if (request.Status != null)
        //{


        //        if (request.Status == true)
        //    {
        //        TempData["Error"] =
        //            "This leave request has already been completed.";
        //            return RedirectToAction(
        //      nameof(ManagerApprovals));
        //        }

      
        //}

        //// ========================================================
        //// ALREADY CONFIRMED
        //// ========================================================

        //if (request.AltEmpConfirm != null)
        //{
        //    if (request.AltEmpConfirm == true)
        //    {
        //        TempData["Error"] =
        //            "You have already responded to this leave request.";

        //        return RedirectToAction(
        //            nameof(ManagerApprovals));
        //    }
        //}

        // ========================================================
        // APPROVE AS ALTERNATIVE EMPLOYEE
        // ========================================================

        request.AltEmpConfirm = true;
        request.Status = true;

        /*
         * IMPORTANT:
         * Do NOT change Status here.
         * Do NOT change MgrConfirm here.
         *
         * The manager still needs to approve.
         */

        await _db.SaveChangesAsync();

        TempData["Success"] =
            "Alternative employee confirmation completed successfully.";

        return RedirectToAction(
            nameof(ManagerApprovals));
    }

    // ============================================================
    // ALTERNATIVE EMPLOYEE REJECT
    // ============================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AlternativeReject(decimal id)
    {
        int? currentEmpCode =
            await GetCurrentEmployeeCodeAsync();

        if (!currentEmpCode.HasValue)
        {
            return Forbid();
        }

        var request =
            await _db.TblEmpVacs
                .FirstOrDefaultAsync(x =>
                    x.VacId == id);

        if (request == null)
        {
            return NotFound();
        }

        // ========================================================
        // SECURITY
        // Only assigned alternative employee may reject
        // ========================================================

        if (!request.AlterEmpId.HasValue ||
            request.AlterEmpId.Value != currentEmpCode.Value)
        {
            return Forbid();
        }

        // ========================================================
        // ALREADY COMPLETED
        // ========================================================

        //if (request.Status != null)
        //{
        //    TempData["Error"] =
        //        "This leave request has already been completed.";

        //    return RedirectToAction(
        //        nameof(ManagerApprovals));
        //}

        //// ========================================================
        //// ALREADY ANSWERED
        //// ========================================================

        //if (request.AltEmpConfirm != null)
        //{
        //    TempData["Error"] =
        //        "You have already responded to this leave request.";

        //    return RedirectToAction(
        //        nameof(ManagerApprovals));
        //}

        // ========================================================
        // REJECT
        // ========================================================

        request.AltEmpConfirm = false;

        /*
         * Alternative employee rejection means
         * this leave request cannot continue to manager approval.
         */

        request.Status = false;

        await _db.SaveChangesAsync();

        TempData["Success"] =
            "Leave request rejected.";

        return RedirectToAction(
            nameof(ManagerApprovals));
    }



}
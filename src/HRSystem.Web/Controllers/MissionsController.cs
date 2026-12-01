using HRSystem.Infrastructure.Data;
using HRSystem.Infrastructure.Models.Database;
using HRSystem.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

using HRSystem.Infrastructure.Identity;

namespace HRSystem.Web.Controllers;

[Authorize]
public class MissionsController : Controller
{
    private readonly AradositeDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public MissionsController(
        AradositeDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }


    // =====================================================
    // MISSION LIST
    // =====================================================
    [Authorize(Roles = "Employee,Manager,Admin,SuperAdmin")]

    [HttpGet]
    public async Task<IActionResult> Index(DateTime? fromDate, DateTime? toDate, int? employeeCode, string status = "All", int page = 1)
    {
        const int pageSize = 10;
        page = Math.Max(1, page);

        if (fromDate.HasValue && toDate.HasValue && toDate.Value.Date < fromDate.Value.Date)
        {
            ModelState.AddModelError("", "To Date cannot be before From Date.");
            toDate = fromDate;
        }

        var employeeData = await (
            from employee in _db.IntranetEmployees.AsNoTracking()
            join department in _db.IntranetDepts.AsNoTracking() on employee.DeptId equals department.DeptId into departmentJoin
            from department in departmentJoin.DefaultIfEmpty()
            select new { Code = employee.Empcode, Name = employee.Fullname ?? "", DepartmentName = department != null ? department.DeptNameConf ?? "" : "" })
            .ToListAsync();

        var employeeLookup = employeeData
            .GroupBy(x => x.Code)
            .ToDictionary(x => x.Key, x => x.First());



        var user = await _userManager.GetUserAsync(User);

        if (user == null) return Challenge();
        // user.EmployeeCode = user.EmployeeCode;

        bool isAdmin = User.IsInRole("Admin") || User.IsInRole("SuperAdmin");
        bool isEmployeeOrManager = User.IsInRole("Employee") || User.IsInRole("Manager");
        if (!user.EmployeeCode.HasValue) return Forbid();

        var query = _db.TblMissions.AsNoTracking().AsQueryable();

        if (!isAdmin)
        {
            if (!user.EmployeeCode.HasValue)
            {
                return Forbid();
            }

            int currentEmployeeCode =
                user.EmployeeCode.Value;

            // Filter to current employee only
            query = query.Where(x => x.EmpCode == currentEmployeeCode);
        }
        if (employeeCode.HasValue)
        {
            decimal selectedCode = employeeCode.Value;
            query = query.Where(x => x.EmpCode == selectedCode);
        }

        status = string.IsNullOrWhiteSpace(status) ? "All" : status.Trim();
        query = status switch
        {
            "Approved" => query.Where(x => x.Status == "Y" || (x.MgrConfirm == true && x.AltEmpConfirm == true)),
            "Rejected" => query.Where(x => x.Status == "N" || x.MgrConfirm == false || x.AltEmpConfirm == false),
            "Pending" => query.Where(x => x.Status == null || x.Status == "" || (x.Status != "Y" && x.Status != "N")),
            _ => query
        };
        if (status is not ("Approved" or "Rejected" or "Pending")) status = "All";

        var missions = await query.OrderByDescending(x => x.MissionId).ToListAsync();




        IEnumerable<MissionRowViewModel> records = missions.Select(x =>
        {
            int empCode = Convert.ToInt32(x.EmpCode ?? 0);
            employeeLookup.TryGetValue(empCode, out var emp);

            return new MissionRowViewModel
            {
                MissionId = x.MissionId,
                EmployeeCode = empCode,
                EmployeeName = emp?.Name ?? "-",
                DepartmentName = emp?.DepartmentName ?? "-",
                Description = x.Description ?? "",
                StartDate = ParseMissionDate(x.StartDate),
                StartTime = ParseMissionTime(x.StartTime),
                EndDate = ParseMissionDate(x.EndDate),
                EndTime = ParseMissionTime(x.EndTime),
                Notes = x.Notes,
                Status = x.Status,
                ManagerConfirmed = x.MgrConfirm,
                AlternativeConfirmed = x.AltEmpConfirm,
                AddedBy = x.AddBy
            };
        });

        if (fromDate.HasValue) records = records.Where(x => x.EndDate.HasValue && x.EndDate.Value.Date >= fromDate.Value.Date);
        if (toDate.HasValue) records = records.Where(x => x.StartDate.HasValue && x.StartDate.Value.Date <= toDate.Value.Date);

        var filteredRecords = records.ToList();
        int totalRecords = filteredRecords.Count;
        int totalPages = Math.Max(1, (int)Math.Ceiling(totalRecords / (double)pageSize));
        page = Math.Min(page, totalPages);

        return View(new MissionListViewModel
        {
            FromDate = fromDate,
            ToDate = toDate,
            EmployeeCode = employeeCode,
            Status = status,
            Employees = employeeData.OrderBy(x => x.Name).Select(x => new SelectListItem { Value = x.Code.ToString(), Text = $"{x.Code} - {x.Name}" }).ToList(),
            Records = filteredRecords.Skip((page - 1) * pageSize).Take(pageSize).ToList(),
            Page = page,
            PageSize = pageSize,
            TotalRecords = totalRecords
        });
    }


    // =====================================================
    // CREATE GET
    // =====================================================

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var model =
            new MissionRequestViewModel
            {
                StartDate =
                    DateTime.Today,

                EndDate =
                    DateTime.Today,

                StartTime =
                    new TimeSpan(
                        8,
                        0,
                        0),

                EndTime =
                    new TimeSpan(
                        16,
                        0,
                        0)
            };

        await LoadEmployeesAsync(model);

        return View(model);
    }


    // =====================================================
    // CREATE POST
    // =====================================================
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        MissionRequestViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await LoadEmployeesAsync(model);

            return View(model);
        }


        // =====================================================
        // CURRENT LOGGED-IN EMPLOYEE
        // =====================================================

        int? currentEmployeeCode =
            await GetCurrentEmployeeCodeAsync();

        if (!currentEmployeeCode.HasValue)
        {
            ModelState.AddModelError(
                "",
                "Your login account is not linked to an employee record.");

            await LoadEmployeesAsync(model);

            return View(model);
        }


        // =====================================================
        // VALIDATE SELECTED EMPLOYEE
        // =====================================================

        if (!model.EmployeeCode.HasValue)
        {
            ModelState.AddModelError(
                nameof(model.EmployeeCode),
                "Employee is required.");

            await LoadEmployeesAsync(model);

            return View(model);
        }


        // =====================================================
        // GET MANAGER FOR SELECTED EMPLOYEE
        // =====================================================

        int? managerCode =
            await GetEmployeeManagerCodeAsync(
               Convert.ToInt32(  model.EmployeeCode.Value));

        if (!managerCode.HasValue)
        {
            ModelState.AddModelError(
                nameof(model.EmployeeCode),
                "The selected employee does not have an assigned manager.");

            await LoadEmployeesAsync(model);

            return View(model);
        }


        // =====================================================
        // CREATE MISSION
        // =====================================================

        var mission =
            new TblMission
            {
                EmpCode =
                    model.EmployeeCode,

                Description =
                    model.Description?.Trim(),

                StartDate =
                    FormatMissionDate(
                        model.StartDate),

                StartTime =
                    FormatMissionTime(
                        model.StartTime),

                EndDate =
                    FormatMissionDate(
                        model.EndDate),

                EndTime =
                    FormatMissionTime(
                        model.EndTime),

                Notes =
                    model.Notes?.Trim(),

                // New mission = Pending
                Status =
                    null,

                MgrConfirm =
                    null,

                AltEmpConfirm =
                    null,

                // Person creating request
                AddBy =
                    currentEmployeeCode.Value,

                // Employee's assigned manager
                MgrId =
                    managerCode.Value
            };


        // =====================================================
        // SAVE
        // =====================================================

        _db.TblMissions.Add(
            mission);

        await _db.SaveChangesAsync();


        TempData["Success"] =
            "Mission request created successfully and sent to the manager for approval.";


        return RedirectToAction(
            nameof(Index));
    }

    // =====================================================
    // DETAILS
    // =====================================================

    [HttpGet]
    public async Task<IActionResult> Details(
        decimal id)
    {
        var mission =
            await _db.TblMissions
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.MissionId == id);

        if (mission == null)
        {
            return NotFound();
        }

        int empCode =
            Convert.ToInt32(
                mission.EmpCode ?? 0);

        //var employee =
        //    await _db.IntranetEmployees
        //        .AsNoTracking()
        //        .FirstOrDefaultAsync(x =>
        //            x.Empcode == empCode);
        var employeeInfo = await (
    from employee in _db.IntranetEmployees.AsNoTracking()
    join department in _db.IntranetDepts.AsNoTracking()
        on employee.DeptId equals department.DeptId into departmentJoin
    from department in departmentJoin.DefaultIfEmpty()
    where employee.Empcode == empCode
    select new
    {
        Name = employee.Fullname ?? string.Empty,
        DepartmentName = department != null ? (department.DeptNameConf ?? string.Empty) : string.Empty
    })
    .FirstOrDefaultAsync();



        var model =
            new MissionRowViewModel
            {
                MissionId =
                    mission.MissionId,

                EmployeeCode =
                    empCode,
               
                EmployeeName =
    employeeInfo?.Name ?? "-",

                DepartmentName =
    employeeInfo?.DepartmentName ?? "-",

                Description =
                    mission.Description ?? "",

                StartDate =
                    ParseMissionDate(
                        mission.StartDate),

                StartTime =
                    ParseMissionTime(
                        mission.StartTime),

                EndDate =
                    ParseMissionDate(
                        mission.EndDate),

                EndTime =
                    ParseMissionTime(
                        mission.EndTime),

                Notes =
                    mission.Notes,

                Status =
                    mission.Status,

                ManagerConfirmed =
                    mission.MgrConfirm,

                AlternativeConfirmed =
                    mission.AltEmpConfirm,

                AddedBy =
                    mission.AddBy
            };

        return View(model);
    }


    // =====================================================
    // EDIT GET
    // =====================================================

    [HttpGet]
    public async Task<IActionResult> Edit(
        decimal id)
    {
        var mission =
            await _db.TblMissions
                .AsNoTracking()
                .FirstOrDefaultAsync(x =>
                    x.MissionId == id);

        if (mission == null)
        {
            return NotFound();
        }


        // ============================================
        // PUT THE CHECK HERE
        // ============================================

        int? currentEmployeeCode =
            await GetCurrentEmployeeCodeAsync();

        if (!currentEmployeeCode.HasValue)
        {
            TempData["Error"] =
                "Your login account is not linked to an employee.";

            return RedirectToAction(nameof(Index));
        }

        if (mission.EmpCode != currentEmployeeCode.Value)
        {
            return Forbid();
        }

        // ============================================
        // THEN CONTINUE WITH EDIT

        if (mission.MgrConfirm != null ||
            !string.IsNullOrWhiteSpace(
                mission.Status))
        {
            TempData["Error"] =
                "A processed mission cannot be edited.";

            return RedirectToAction(
                nameof(Index));
        }

        var model =
            new MissionRequestViewModel
            {
                MissionId =
                    mission.MissionId,

                EmployeeCode =
                    mission.EmpCode,

                Description =
                    mission.Description,

                StartDate =
                    ParseMissionDate(
                        mission.StartDate),

                StartTime =
                    ParseMissionTime(
                        mission.StartTime),

                EndDate =
                    ParseMissionDate(
                        mission.EndDate),

                EndTime =
                    ParseMissionTime(
                        mission.EndTime),

                Notes =
                    mission.Notes,

                Status =
                    mission.Status,

                ManagerConfirmed =
                    mission.MgrConfirm,

                AlternativeConfirmed =
                    mission.AltEmpConfirm,

                AddedBy =
                    mission.AddBy
            };

        await LoadEmployeesAsync(model);

        return View(model);
    }


    // =====================================================
    // EDIT POST
    // =====================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        decimal id,
        MissionRequestViewModel model)
    {
        if (id != model.MissionId)
        {
            return BadRequest();
        }

        //ValidateMissionPeriod(model);

        if (!ModelState.IsValid)
        {
            await LoadEmployeesAsync(model);

            return View(model);
        }

        var mission =
            await _db.TblMissions
                .FirstOrDefaultAsync(x =>
                    x.MissionId == id);

        if (mission == null)
        {
            return NotFound();
        }
        // PUT SECURITY CHECK HERE
        // ============================================

        int? currentEmployeeCode =
            await GetCurrentEmployeeCodeAsync();

        if (!currentEmployeeCode.HasValue)
        {
            TempData["Error"] =
                "Your login account is not linked to an employee.";

            return RedirectToAction(nameof(Index));
        }

        if (mission.EmpCode != currentEmployeeCode.Value)
        {
            return Forbid();
        }


        if (mission.MgrConfirm != null ||
            !string.IsNullOrWhiteSpace(
                mission.Status))
        {
            TempData["Error"] =
                "A processed mission cannot be edited.";

            return RedirectToAction(
                nameof(Index));
        }

        mission.EmpCode =
            model.EmployeeCode;

        mission.Description =
            model.Description?.Trim();

        mission.StartDate =
            FormatMissionDate(
                model.StartDate);

        mission.StartTime =
            FormatMissionTime(
                model.StartTime);

        mission.EndDate =
            FormatMissionDate(
                model.EndDate);

        mission.EndTime =
            FormatMissionTime(
                model.EndTime);

        mission.Notes =
            model.Notes?.Trim();

        await _db.SaveChangesAsync();

        TempData["Success"] =
            "Mission request updated successfully.";

        return RedirectToAction(
            nameof(Index));
    }


    // =====================================================
    // DELETE
    // =====================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(
        decimal id)
    {
        var mission =
            await _db.TblMissions
                .FirstOrDefaultAsync(x =>
                    x.MissionId == id);

        if (mission == null)
        {
            return NotFound();
        }


        // ============================================
        // PUT SECURITY CHECK HERE
        // ============================================

        int? currentEmployeeCode =
            await GetCurrentEmployeeCodeAsync();

        if (!currentEmployeeCode.HasValue)
        {
            TempData["Error"] =
                "Your login account is not linked to an employee.";

            return RedirectToAction(nameof(Index));
        }

        if (mission.EmpCode != currentEmployeeCode.Value)
        {
            return Forbid();
        }
/////////////////


        if (mission.MgrConfirm != null ||
            !string.IsNullOrWhiteSpace(
                mission.Status))
        {
            TempData["Error"] =
                "A processed mission cannot be deleted.";

            return RedirectToAction(
                nameof(Index));
        }

        _db.TblMissions.Remove(mission);

        await _db.SaveChangesAsync();

        TempData["Success"] =
            "Mission request deleted successfully.";

        return RedirectToAction(
            nameof(Index));
    }


    // =====================================================
    // LOAD EMPLOYEES
    // =====================================================

    private async Task LoadEmployeesAsync(
        MissionRequestViewModel model)
    {
        model.Employees =
            await _db.IntranetEmployees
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




    // =====================================================
    // DATE CONVERSION
    // =====================================================

    private static DateTime? ParseMissionDate(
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
            "MM/dd/yyyy",
            "M/d/yyyy",
            "d/M/yyyy"
        };

        if (DateTime.TryParseExact(
            value.Trim(),
            formats,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateTime exactDate))
        {
            return exactDate;
        }

        if (DateTime.TryParse(
            value.Trim(),
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateTime parsedDate))
        {
            return parsedDate;
        }

        return null;
    }


    // =====================================================
    // TIME CONVERSION
    // =====================================================

    private static TimeSpan? ParseMissionTime(
        string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        string[] formats =
        {
            @"hh\:mm\:ss",
            @"h\:mm\:ss",
            @"hh\:mm",
            @"h\:mm"
        };

        if (TimeSpan.TryParseExact(
            value.Trim(),
            formats,
            CultureInfo.InvariantCulture,
            out TimeSpan exactTime))
        {
            return exactTime;
        }

        if (TimeSpan.TryParse(
            value.Trim(),
            CultureInfo.InvariantCulture,
            out TimeSpan parsedTime))
        {
            return parsedTime;
        }

        return null;
    }


    private static string? FormatMissionDate(
        DateTime? date)
    {
        return date?.ToString(
            "yyyy/MM/dd",
            CultureInfo.InvariantCulture);
    }


    private static string? FormatMissionTime(
        TimeSpan? time)
    {
        return time?.ToString(
            @"hh\:mm\:ss",
            CultureInfo.InvariantCulture);
    }


    // =====================================================
    // CURRENT EMPLOYEE
    //
    // Replace this body with your already working
    // GetCurrentEmployeeCodeAsync implementation if this
    // controller does not inherit it.
    // =====================================================

    private async Task<int?> GetCurrentEmployeeCodeAsync()
    {
        var user =
            await _userManager.GetUserAsync(User);

        return user?.EmployeeCode;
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


    [HttpGet]
    public async Task<IActionResult> ManagerApprovals(DateTime? fromDate, DateTime? toDate, int? employeeCode, decimal? leaveTypeId, string approvalStatus = "Pending", int page = 1)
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
        var query = _db.TblMissions
            .AsNoTracking()
            .Where(x => x.MgrId == loggedInCode );

        if (employeeCode.HasValue)
        {
            decimal selectedEmployeeCode = employeeCode.Value;
            query = query.Where(x => x.EmpCode == selectedEmployeeCode);
        }

        //if (leaveTypeId.HasValue)
        //{
        //    query = query.Where(x => x.VacType.HasValue && x.VacType.Value == leaveTypeId.Value);
        //}

        approvalStatus = string.IsNullOrWhiteSpace(approvalStatus)
            ? "Pending"
            : approvalStatus.Trim();

        query = approvalStatus switch
        {
            "Approved" => query.Where(x =>
                (x.MgrId == loggedInCode && x.MgrConfirm == true) ||
                ( x.AltEmpConfirm == true)),

            "Rejected" => query.Where(x =>
                (x.MgrId == loggedInCode && x.MgrConfirm == false) ||
                ( x.AltEmpConfirm == false)),

            "WaitingAlternative" => query.Where(x =>
                x.MgrId == loggedInCode &&
                x.Status == null &&
                x.MgrConfirm == null &&
                //x.AlterEmpId.HasValue &&
                x.AltEmpConfirm == null),

            "All" => query,

            _ => SetPendingFilter(query, loggedInCode, out approvalStatus)
        };

        var leaveRecords = await query
            .OrderByDescending(x => x.StartDate)
            .ThenByDescending(x => x.MissionId)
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

            return new MissionApprovalRowViewModel
            {
                MissionId = x.MissionId,
                EmployeeCode = empCode,
                EmployeeName = employeeNames.TryGetValue(empCode, out string? empName) ? empName : "-",
                DepartmentName = employeeDepartments.TryGetValue(empCode, out string? deptName) ? deptName : "-",
                //LeaveTypeId = x.VacType,
                //LeaveTypeName = x.VacType.HasValue && leaveTypeNames.TryGetValue(x.VacType.Value, out string? typeName) ? typeName : "-",
                StartDate = startDate,
                EndDate = endDate,
                Duration =  CalculateDays(startDate, endDate),
                ManagerId = x.MgrId,
                ManagerName = managerName,
                //AlternativeEmployeeCode = x.AlterEmpId,
                AlternativeEmployeeName = alternativeEmployeeName,
                //AlternativeEmployeeConfirmed = x.AltEmpConfirm,
                ManagerConfirmed = x.MgrConfirm,
                Status = x.Status,
                RequestDate = DateTime.Parse(x.StartDate),
                Notes = x.Notes,

                // Current logged-in employee role flags
                IsCurrentUserManager = x.MgrId.HasValue && x.MgrId.Value == loggedInCode,
                //IsCurrentUserAlternative = x.AlterEmpId.HasValue && x.AlterEmpId.Value == loggedInCode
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

        var model = new MissionApprovalViewModel
        {
            FromDate = fromDate,
            ToDate = toDate,
            EmployeeCode = employeeCode,
            ManagerId = loggedInEmployeeCode, // Holds current logged-in employee code (manager or alternative)
            //LeaveTypeId = leaveTypeId,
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
            //LeaveTypes = leaveTypeData
            //    .GroupBy(x => x.TypeId)
            //    .Select(x => x.First())
            //    .OrderBy(x => x.TypeId)
            //    .Select(x => new SelectListItem
            //    {
            //        Value = x.TypeId.ToString(),
            //        Text = x.Name
            //    })
                //.ToList(),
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




    private static IQueryable<TblMission> SetPendingFilter(
        IQueryable<TblMission> query,
        decimal loggedInCode,
        out string normalizedStatus)
    {
        normalizedStatus = "Pending";

        return query.Where(x =>
            x.Status == null &&
            (
                (x.MgrId == loggedInCode &&
                 x.MgrConfirm == null &&
                 ( x.AltEmpConfirm == true))
                ||
                ( x.AltEmpConfirm == null)
            ));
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
            await _db.TblMissions
                .FirstOrDefaultAsync(x =>
                    x.MissionId == id);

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


        request.MgrConfirm =
            true;

        /*
         * Manager approval is currently final because the existing
         * table has no separate HR approval property.
         */
        request.Status = "Y";

        await _db.SaveChangesAsync();

        TempData["Success"] =
            "Leave request approved successfully.";

        return RedirectToAction(
            nameof(ManagerApprovals));
    }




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
            await _db.TblMissions
                .FirstOrDefaultAsync(x =>
                    x.MissionId == id);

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

        request.Status = "N";

        await _db.SaveChangesAsync();

        TempData["Success"] =
            "Leave request rejected.";

        return RedirectToAction(
            nameof(ManagerApprovals));
    }




}
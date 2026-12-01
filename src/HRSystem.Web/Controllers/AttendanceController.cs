using HRSystem.Infrastructure.Data;
using HRSystem.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace HRSystem.Web.Controllers;

[Authorize(Roles = "SuperAdmin,HRAdmin,HRManager")]
public class AttendanceController : Controller
{
    private readonly AradositeDbContext _db;

    public AttendanceController(
        AradositeDbContext db)
    {
        _db = db;
    }

    // ============================================================
    // INDEX
    // ============================================================

    [HttpGet]
    public async Task<IActionResult> Index(
        DateTime? fromDate,
        DateTime? toDate,
        int? employeeCode,
        int? departmentId,
        int page = 1)
    {
        const int pageSize = 20;

        if (page < 1)
        {
            page = 1;
        }

        var startDate =
            fromDate ?? DateTime.Today;

        var endDate =
            toDate ?? DateTime.Today;

        if (endDate.Date < startDate.Date)
        {
            endDate = startDate;
        }

        // ========================================================
        // EMPLOYEE DROPDOWN
        // ========================================================

        var employees =
            await _db.IntranetEmployees
                .AsNoTracking()
                .OrderBy(x => x.Fullname)
                .Select(x => new SelectListItem
                {
                    Value = x.Empcode.ToString(),

                    Text =
                        x.Empcode.ToString()
                        + " - "
                        + (x.Fullname ?? "")
                })
                .ToListAsync();

        // ========================================================
        // DEPARTMENT DROPDOWN
        // ========================================================

        var departments =
            await _db.IntranetDepts
                .AsNoTracking()
                .OrderBy(x => x.DeptNameConf)
                .Select(x => new SelectListItem
                {
                    Value = x.DeptId.ToString(),

                    Text =
                        x.DeptNameConf ?? ""
                })
                .ToListAsync();


        // ========================================================
        // EMPLOYEE INFORMATION
        // ========================================================

        var employeeQuery =
            _db.IntranetEmployees
                .AsNoTracking()
                .AsQueryable();

        if (employeeCode.HasValue)
        {
            employeeQuery =
                employeeQuery.Where(x =>
                    x.Empcode ==
                    employeeCode.Value);
        }

        if (departmentId.HasValue)
        {
            employeeQuery =
                employeeQuery.Where(x =>
                    x.DeptId ==
                    departmentId.Value);
        }

        var employeeData =
            await (
                from employee in employeeQuery

                join department
                    in _db.IntranetDepts
                        .AsNoTracking()

                on employee.DeptId
                    equals department.DeptId

                into departmentJoin

                from department
                    in departmentJoin.DefaultIfEmpty()

                select new
                {
                    EmployeeCode =
                        employee.Empcode,

                    EmployeeName =
                        employee.Fullname ?? "",

                    DepartmentName =
                        department != null
                            ? department.DeptNameConf ?? ""
                            : ""
                })
                .ToListAsync();


        // ========================================================
        // ALLOWED EMPLOYEE CODES
        //
        // This makes Department filtering happen before we
        // process the attendance transactions.
        // ========================================================

        var allowedEmployeeCodes =
            employeeData
                .Select(x => x.EmployeeCode)
                .ToHashSet();


        // ========================================================
        // GET FINGERPRINT TRANSACTIONS
        //
        // IMPORTANT:
        // We now use tblTransactions instead of
        // tblSecurityTransactionsLog.
        // ========================================================

        var transactionsQuery =
            _db.TblTransactions
                .AsNoTracking()
                .AsQueryable();

        if (employeeCode.HasValue)
        {
            decimal code =
                employeeCode.Value;

            transactionsQuery =
                transactionsQuery.Where(x =>
                    x.EmpCode == code);
        }

        var transactions =
            await transactionsQuery
                .Select(x => new
                {
                    x.TransId,
                    x.EmpCode,
                    x.Date,
                    x.Time,
                    x.ActionType,
                    x.ReaderId,
                    x.ActionType2
                })
                .ToListAsync();


        // ========================================================
        // PARSE LEGACY DATE/TIME
        // ========================================================

        var parsedTransactions =
            transactions
                .Select(x =>
                {
                    var dateValid =
                        TryParseLegacyDate(
                            x.Date,
                            out DateTime parsedDate);

                    var timeValid =
                        TryParseLegacyTime(
                            x.Time,
                            out TimeSpan parsedTime);

                    return new
                    {
                        EmployeeCode =
                            Convert.ToInt32(x.EmpCode),

                        DateValid =
                            dateValid,

                        AttendanceDate =
                            parsedDate.Date,

                        TimeValid =
                            timeValid,

                        AttendanceTime =
                            parsedTime,

                        ActionType =
                            x.ActionType?.Trim(),

                        ReaderId =
                            x.ReaderId
                    };
                })
                .Where(x =>
                    x.DateValid &&
                    x.TimeValid)

                .Where(x =>
                    x.AttendanceDate >=
                    startDate.Date &&

                    x.AttendanceDate <=
                    endDate.Date)

                .Where(x =>
                    allowedEmployeeCodes
                        .Contains(
                            x.EmployeeCode))

                .ToList();


        // ========================================================
        // GROUP BY EMPLOYEE + DATE
        // ========================================================

        var grouped =
            parsedTransactions
                .GroupBy(x => new
                {
                    x.EmployeeCode,
                    x.AttendanceDate
                })
                .Select(g =>
                {
                    // ---------------------------------------------
                    // First Entry
                    // ---------------------------------------------

                    var checkIn =
                        g.Where(x =>
                                x.ActionType == "E")
                         .OrderBy(x =>
                                x.AttendanceTime)
                         .Select(x =>
                                (TimeSpan?)
                                x.AttendanceTime)
                         .FirstOrDefault();


                    // ---------------------------------------------
                    // Last Leave
                    // ---------------------------------------------

                    var checkOut =
                        g.Where(x =>
                                x.ActionType == "L")
                         .OrderByDescending(x =>
                                x.AttendanceTime)
                         .Select(x =>
                                (TimeSpan?)
                                x.AttendanceTime)
                         .FirstOrDefault();


                    return new
                    {
                        g.Key.EmployeeCode,

                        AttendanceDate =
                            g.Key.AttendanceDate,

                        CheckIn =
                            checkIn,

                        CheckOut =
                            checkOut
                    };
                })
                .ToList();


        // ========================================================
        // COMBINE ATTENDANCE WITH EMPLOYEE
        // ========================================================

        var attendance =
            (
                from record in grouped

                join employee in employeeData

                on record.EmployeeCode
                    equals employee.EmployeeCode

                select new AttendanceRowViewModel
                {
                    EmployeeCode =
                        employee.EmployeeCode,

                    EmployeeName =
                        employee.EmployeeName,

                    DepartmentName =
                        employee.DepartmentName,

                    AttendanceDate =
                        record.AttendanceDate,

                    CheckIn =
                        record.CheckIn.HasValue
                            ? record.CheckIn.Value
                                .ToString(@"hh\:mm")
                            : null,

                    CheckOut =
                        record.CheckOut.HasValue
                            ? record.CheckOut.Value
                                .ToString(@"hh\:mm")
                            : null,

                    Status =
                        record.CheckIn.HasValue
                            ? "Present"
                            : "Incomplete",

                    LateMinutes =
                        CalculateLateMinutes(
                            record.CheckIn),

                    WorkingHours =
                        CalculateWorkingHours(
                            record.CheckIn,
                            record.CheckOut)
                })
                .OrderByDescending(x =>
                    x.AttendanceDate)
                .ThenBy(x =>
                    x.EmployeeName)
                .ToList();


        // ========================================================
        // PAGINATION
        // ========================================================

        var totalRecords =
            attendance.Count;

        var totalPages =
            totalRecords == 0
                ? 1
                : (int)Math.Ceiling(
                    totalRecords /
                    (double)pageSize);


        if (page > totalPages)
        {
            page = totalPages;
        }


        var records =
            attendance
                .Skip(
                    (page - 1) *
                    pageSize)
                .Take(pageSize)
                .ToList();


        // ========================================================
        // VIEW MODEL
        // ========================================================

        var model =
            new AttendanceViewModel
            {
                FromDate =
                    startDate,

                ToDate =
                    endDate,

                EmployeeCode =
                    employeeCode,

                DepartmentId =
                    departmentId,

                Employees =
                    employees,

                Departments =
                    departments,

                Records =
                    records,

                Page =
                    page,

                PageSize =
                    pageSize,

                TotalRecords =
                    totalRecords
            };


        return View(model);
    }


    [HttpGet]
    public async Task<IActionResult> Manual(
    DateTime? fromDate,
    DateTime? toDate,
    int? employeeCode,
    int? departmentId,
    int page = 1)
    {
        const int pageSize = 20;

        if (page < 1)
        {
            page = 1;
        }

        var startDate =
            fromDate ?? DateTime.Today;

        var endDate =
            toDate ?? DateTime.Today;

        if (endDate.Date < startDate.Date)
        {
            endDate = startDate;
        }


        // ========================================================
        // EMPLOYEE DROPDOWN
        // ========================================================

        var employees =
            await _db.IntranetEmployees
                .AsNoTracking()
                .OrderBy(x => x.Fullname)
                .Select(x => new SelectListItem
                {
                    Value = x.Empcode.ToString(),

                    Text =
                        x.Empcode.ToString()
                        + " - "
                        + (x.Fullname ?? "")
                })
                .ToListAsync();


        // ========================================================
        // DEPARTMENT DROPDOWN
        // ========================================================

        var departments =
            await _db.IntranetDepts
                .AsNoTracking()
                .OrderBy(x => x.DeptNameConf)
                .Select(x => new SelectListItem
                {
                    Value = x.DeptId.ToString(),
                    Text = x.DeptNameConf ?? ""
                })
                .ToListAsync();


        // ========================================================
        // EMPLOYEE INFORMATION
        // ========================================================

        var employeeQuery =
            _db.IntranetEmployees
                .AsNoTracking()
                .AsQueryable();


        if (employeeCode.HasValue)
        {
            employeeQuery =
                employeeQuery.Where(x =>
                    x.Empcode == employeeCode.Value);
        }


        if (departmentId.HasValue)
        {
            employeeQuery =
                employeeQuery.Where(x =>
                    x.DeptId == departmentId.Value);
        }


        var employeeData =
            await (
                from employee in employeeQuery

                join department in
                    _db.IntranetDepts.AsNoTracking()

                on employee.DeptId
                    equals department.DeptId

                into departmentJoin

                from department in
                    departmentJoin.DefaultIfEmpty()

                select new
                {
                    EmployeeCode =
                        employee.Empcode,

                    EmployeeName =
                        employee.Fullname ?? "",

                    DepartmentName =
                        department != null
                            ? department.DeptNameConf ?? ""
                            : ""
                })
                .ToListAsync();


        var allowedEmployeeCodes =
            employeeData
                .Select(x => x.EmployeeCode)
                .ToHashSet();


        // ========================================================
        // MANUAL/SECURITY TRANSACTIONS
        // ========================================================

        var transactionsQuery =
            _db.TblSecurityTransactionsLogs
                .AsNoTracking()
                .AsQueryable();


        if (employeeCode.HasValue)
        {
            decimal code =
                employeeCode.Value;

            transactionsQuery =
                transactionsQuery.Where(x =>
                    x.EmpCode == code);
        }


        var transactions =
            await transactionsQuery
                .Select(x => new
                {
                    x.EmpCode,
                    x.Date,
                    x.Time,
                    x.ActionType
                })
                .ToListAsync();


        // ========================================================
        // PARSE DATE AND TIME
        // ========================================================

        var parsed =
            transactions
                .Select(x =>
                {
                    var validDate =
                        TryParseLegacyDate(
                            x.Date,
                            out DateTime date);

                    var validTime =
                        TryParseLegacyTime(
                            x.Time,
                            out TimeSpan time);

                    return new
                    {
                        EmployeeCode =
                            Convert.ToInt32(x.EmpCode),

                        ValidDate =
                            validDate,

                        ValidTime =
                            validTime,

                        Date =
                            date.Date,

                        Time =
                            time,

                        ActionType =
                            x.ActionType?.Trim()
                    };
                })
                .Where(x =>
                    x.ValidDate &&
                    x.ValidTime)

                .Where(x =>
                    x.Date >= startDate.Date &&
                    x.Date <= endDate.Date)

                .Where(x =>
                    allowedEmployeeCodes.Contains(
                        x.EmployeeCode))

                .ToList();


        // ========================================================
        // GROUP DAILY RECORDS
        // ========================================================

        var grouped =
            parsed
                .GroupBy(x => new
                {
                    x.EmployeeCode,
                    x.Date
                })
                .Select(g =>
                {
                    var checkIn =
                        g.Where(x =>
                                x.ActionType == "E")
                         .OrderBy(x => x.Time)
                         .Select(x =>
                                (TimeSpan?)x.Time)
                         .FirstOrDefault();


                    var checkOut =
                        g.Where(x =>
                                x.ActionType == "L")
                         .OrderByDescending(x =>
                                x.Time)
                         .Select(x =>
                                (TimeSpan?)x.Time)
                         .FirstOrDefault();


                    return new
                    {
                        g.Key.EmployeeCode,

                        AttendanceDate =
                            g.Key.Date,

                        CheckIn =
                            checkIn,

                        CheckOut =
                            checkOut
                    };
                })
                .ToList();


        // ========================================================
        // BUILD RESULT
        // ========================================================

        var attendance =
            (
                from record in grouped

                join employee in employeeData

                on record.EmployeeCode
                    equals employee.EmployeeCode

                select new AttendanceRowViewModel
                {
                    EmployeeCode =
                        employee.EmployeeCode,

                    EmployeeName =
                        employee.EmployeeName,

                    DepartmentName =
                        employee.DepartmentName,

                    AttendanceDate =
                        record.AttendanceDate,

                    CheckIn =
                        record.CheckIn.HasValue
                            ? record.CheckIn.Value
                                .ToString(@"hh\:mm")
                            : null,

                    CheckOut =
                        record.CheckOut.HasValue
                            ? record.CheckOut.Value
                                .ToString(@"hh\:mm")
                            : null,

                    Status =
                        record.CheckIn.HasValue
                            ? "Present"
                            : "Incomplete",

                    LateMinutes =
                        CalculateLateMinutes(
                            record.CheckIn),

                    WorkingHours =
                        CalculateWorkingHours(
                            record.CheckIn,
                            record.CheckOut)
                })
                .OrderByDescending(x =>
                    x.AttendanceDate)
                .ThenBy(x =>
                    x.EmployeeName)
                .ToList();


        // ========================================================
        // PAGINATION
        // ========================================================

        var totalRecords =
            attendance.Count;


        var totalPages =
            totalRecords == 0
                ? 1
                : (int)Math.Ceiling(
                    totalRecords /
                    (double)pageSize);


        if (page > totalPages)
        {
            page = totalPages;
        }


        var records =
            attendance
                .Skip(
                    (page - 1) *
                    pageSize)
                .Take(pageSize)
                .ToList();


        // ========================================================
        // MODEL
        // ========================================================

        var model =
            new AttendanceViewModel
            {
                FromDate =
                    startDate,

                ToDate =
                    endDate,

                EmployeeCode =
                    employeeCode,

                DepartmentId =
                    departmentId,

                Employees =
                    employees,

                Departments =
                    departments,

                Records =
                    records,

                Page =
                    page,

                PageSize =
                    pageSize,

                TotalRecords =
                    totalRecords
            };


        return View(model);
    }


    [HttpGet]
    public async Task<IActionResult> Fingerprint(
    DateTime? fromDate,
    DateTime? toDate,
    int? employeeCode,
    int? departmentId,
    int page = 1)
    {
        const int pageSize = 20;

        if (page < 1)
        {
            page = 1;
        }

        var startDate =
            fromDate ?? DateTime.Today;

        var endDate =
            toDate ?? DateTime.Today;

        if (endDate < startDate)
        {
            endDate = startDate;
        }


        // =========================================================
        // EMPLOYEE DROPDOWN
        // =========================================================

        var employees =
            await _db.IntranetEmployees
                .AsNoTracking()
                .OrderBy(x => x.Fullname)
                .Select(x => new SelectListItem
                {
                    Value = x.Empcode.ToString(),

                    Text =
                        x.Empcode.ToString()
                        + " - "
                        + (x.Fullname ?? "")
                })
                .ToListAsync();


        // =========================================================
        // DEPARTMENT DROPDOWN
        // =========================================================

        var departments =
            await _db.IntranetDepts
                .AsNoTracking()
                .OrderBy(x => x.DeptNameConf)
                .Select(x => new SelectListItem
                {
                    Value =
                        x.DeptId.ToString(),

                    Text =
                        x.DeptNameConf ?? ""
                })
                .ToListAsync();


        // =========================================================
        // EMPLOYEE DATA
        // =========================================================

        var employeeQuery =
            _db.IntranetEmployees
                .AsNoTracking()
                .AsQueryable();

        if (employeeCode.HasValue)
        {
            employeeQuery =
                employeeQuery.Where(x =>
                    x.Empcode ==
                    employeeCode.Value);
        }

        if (departmentId.HasValue)
        {
            employeeQuery =
                employeeQuery.Where(x =>
                    x.DeptId ==
                    departmentId.Value);
        }


        var employeeData =
            await (
                from employee in employeeQuery

                join department
                    in _db.IntranetDepts
                        .AsNoTracking()

                on employee.DeptId
                    equals department.DeptId

                into departmentJoin

                from department
                    in departmentJoin.DefaultIfEmpty()

                select new
                {
                    EmployeeCode =
                        employee.Empcode,

                    EmployeeName =
                        employee.Fullname ?? "",

                    DepartmentName =
                        department != null
                            ? department.DeptNameConf
                            : ""
                })
                .ToListAsync();


        // =========================================================
        // FINGERPRINT TRANSACTIONS
        // =========================================================

        var transactionQuery =
            _db.TblTransactions
                .AsNoTracking()
                .AsQueryable();


        if (employeeCode.HasValue)
        {
            transactionQuery =
                transactionQuery.Where(x =>
                    x.EmpCode ==
                    employeeCode.Value);
        }


        var transactions =
            await transactionQuery
                .Select(x => new
                {
                    x.TransId,
                    x.EmpCode,
                    x.Date,
                    x.Time,
                    x.ActionType
                })
                .ToListAsync();


        // =========================================================
        // PARSE LEGACY DATE / TIME
        // =========================================================

        var parsedTransactions =
            transactions
                .Select(x =>
                {
                    var dateOk =
                        DateTime.TryParse(
                            x.Date?.Trim(),
                            out DateTime parsedDate);

                    var timeOk =
                        TimeSpan.TryParse(
                            x.Time?.Trim(),
                            out TimeSpan parsedTime);

                    return new
                    {
                        EmployeeCode =
                            Convert.ToInt32(
                                x.EmpCode),

                        DateValid =
                            dateOk,

                        TimeValid =
                            timeOk,

                        AttendanceDate =
                            parsedDate.Date,

                        AttendanceTime =
                            parsedTime,

                        ActionType =
                            x.ActionType?.Trim()
                    };
                })
                .Where(x =>
                    x.DateValid &&
                    x.TimeValid &&
                    x.AttendanceDate >=
                        startDate.Date &&
                    x.AttendanceDate <=
                        endDate.Date)
                .ToList();


        // =========================================================
        // GROUP BY EMPLOYEE + DAY
        // =========================================================

        var dailyTransactions =
            parsedTransactions
                .GroupBy(x => new
                {
                    x.EmployeeCode,
                    x.AttendanceDate
                })
                .Select(group =>
                {
                    // First Entry
                    var checkIn =
                        group
                            .Where(x =>
                                x.ActionType == "E")
                            .OrderBy(x =>
                                x.AttendanceTime)
                            .Select(x =>
                                (TimeSpan?)
                                x.AttendanceTime)
                            .FirstOrDefault();


                    // Last Leave
                    var checkOut =
                        group
                            .Where(x =>
                                x.ActionType == "L")
                            .OrderByDescending(x =>
                                x.AttendanceTime)
                            .Select(x =>
                                (TimeSpan?)
                                x.AttendanceTime)
                            .FirstOrDefault();


                    return new
                    {
                        group.Key.EmployeeCode,

                        group.Key.AttendanceDate,

                        CheckIn =
                            checkIn,

                        CheckOut =
                            checkOut
                    };
                })
                .ToList();


        // =========================================================
        // JOIN WITH EMPLOYEES
        // =========================================================

        var attendance =
            (
                from record
                    in dailyTransactions

                join employee
                    in employeeData

                on record.EmployeeCode
                    equals employee.EmployeeCode

                select new AttendanceRowViewModel
                {
                    EmployeeCode =
                        employee.EmployeeCode,

                    EmployeeName =
                        employee.EmployeeName,

                    DepartmentName =
                        employee.DepartmentName
                        ?? "",

                    AttendanceDate =
                        record.AttendanceDate,

                    CheckIn =
                        record.CheckIn.HasValue
                            ? record.CheckIn.Value
                                .ToString(@"hh\:mm")
                            : null,

                    CheckOut =
                        record.CheckOut.HasValue
                            ? record.CheckOut.Value
                                .ToString(@"hh\:mm")
                            : null,

                    Status =
                        record.CheckIn.HasValue
                            ? "Present"
                            : "Missing Check In",

                    LateMinutes =
                        CalculateLateMinutes(
                            record.CheckIn),

                    WorkingHours =
                        CalculateWorkingHours(
                            record.CheckIn,
                            record.CheckOut)
                })
                .OrderByDescending(x =>
                    x.AttendanceDate)
                .ThenBy(x =>
                    x.EmployeeName)
                .ToList();


        // =========================================================
        // PAGINATION
        // =========================================================

        var totalRecords =
            attendance.Count;

        var totalPages =
            (int)Math.Ceiling(
                totalRecords /
                (double)pageSize);

        if (totalPages > 0 &&
            page > totalPages)
        {
            page = totalPages;
        }


        var records =
            attendance
                .Skip(
                    (page - 1)
                    * pageSize)
                .Take(pageSize)
                .ToList();


        // =========================================================
        // MODEL
        // =========================================================

        var model =
            new AttendanceViewModel
            {
                FromDate =
                    startDate,

                ToDate =
                    endDate,

                EmployeeCode =
                    employeeCode,

                DepartmentId =
                    departmentId,

                Employees =
                    employees,

                Departments =
                    departments,

                Records =
                    records,

                Page =
                    page,

                PageSize =
                    pageSize,

                TotalRecords =
                    totalRecords
            };


        return View(model);
    }

    // ============================================================
    // LEGACY DATE PARSING
    // ============================================================

    private static bool TryParseLegacyDate(
        string? value,
        out DateTime result)
    {
        result = default;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        value = value.Trim();

        string[] formats =
        {
            "yyyy/MM/dd",
            "yyyy-MM-dd",

            "dd/MM/yyyy",
            "dd-MM-yyyy",

            "MM/dd/yyyy",
            "MM-dd-yyyy",

            "yyyyMMdd"
        };

        if (DateTime.TryParseExact(
                value,
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out result))
        {
            return true;
        }

        return DateTime.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out result);
    }


    // ============================================================
    // LEGACY TIME PARSING
    // ============================================================

    private static bool TryParseLegacyTime(
        string? value,
        out TimeSpan result)
    {
        result = default;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        value = value.Trim();

        if (TimeSpan.TryParse(
                value,
                CultureInfo.InvariantCulture,
                out result))
        {
            return true;
        }

        DateTime parsed;

        string[] formats =
        {
            "HH:mm:ss",
            "HH:mm",
            "H:mm:ss",
            "H:mm",
            "hh:mm:ss tt",
            "hh:mm tt"
        };

        if (DateTime.TryParseExact(
                value,
                formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out parsed))
        {
            result =
                parsed.TimeOfDay;

            return true;
        }

        return false;
    }


    // ============================================================
    // CALCULATE LATE
    //
    // TEMPORARY:
    // Keep 09:00 only until we wire this to the existing
    // Aradosite work-schedule rules.
    // ============================================================

    private static int CalculateLateMinutes(
        TimeSpan? checkIn)
    {
        if (!checkIn.HasValue)
        {
            return 0;
        }

        var officialStart =
            new TimeSpan(
                9,
                0,
                0);

        if (checkIn.Value <=
            officialStart)
        {
            return 0;
        }

        return (int)
            (checkIn.Value -
             officialStart)
            .TotalMinutes;
    }


    // ============================================================
    // WORKING HOURS
    // ============================================================

    private static string CalculateWorkingHours(
        TimeSpan? checkIn,
        TimeSpan? checkOut)
    {
        if (!checkIn.HasValue ||
            !checkOut.HasValue)
        {
            return "-";
        }

        if (checkOut.Value <
            checkIn.Value)
        {
            return "-";
        }

        var duration =
            checkOut.Value -
            checkIn.Value;

        return
            $"{(int)duration.TotalHours:00}:" +
            $"{duration.Minutes:00}";
    }
}
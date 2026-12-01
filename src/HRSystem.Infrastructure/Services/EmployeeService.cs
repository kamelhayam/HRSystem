using HRSystem.Application.DTOs;
using HRSystem.Application.Interfaces;
using HRSystem.Infrastructure.Data;
using HRSystem.Infrastructure.Models.Database;
using Microsoft.EntityFrameworkCore;

namespace HRSystem.Infrastructure.Services;

public class EmployeeService : IEmployeeService
{
    private readonly AradositeDbContext db;

    public EmployeeService(AradositeDbContext db)
    {
        this.db = db;
    }

    // =========================================================
    // GET ALL
    // =========================================================

    public async Task<IReadOnlyList<EmployeeDto>> GetAllAsync(
        string? search = null,
        int page = 1,
        int pageSize = 10)
    {
        if (page < 1)
        {
            page = 1;
        }

        if (pageSize < 1)
        {
            pageSize = 10;
        }

        var employeeQuery = db.IntranetEmployees
            .AsNoTracking()
            .AsQueryable();

        // =========================================================
        // SEARCH
        // =========================================================

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            bool isNumber =
                int.TryParse(search, out int employeeCode);

            employeeQuery = employeeQuery.Where(x =>
                (isNumber && x.Empcode == employeeCode) ||

                (x.Fullname != null &&
                 x.Fullname.Contains(search)) ||

                (x.Email != null &&
                 x.Email.Contains(search)) ||

                (x.MobilePhone != null &&
                 x.MobilePhone.Contains(search)));
        }

        // =========================================================
        // JOIN DATA
        // =========================================================

        var result =
            from employee in employeeQuery

            join department in db.IntranetDepts.AsNoTracking()
                on employee.DeptId equals department.DeptId
                into departments

            from department in departments.DefaultIfEmpty()

            join title in db.IntranetTitles.AsNoTracking()
                on employee.TitleId equals title.TitleId
                into titles

            from title in titles.DefaultIfEmpty()

            join status in db.IntranetEmpStatuses.AsNoTracking()
                on employee.EmpStatusId equals status.EmpStatusId
                into statuses

            from status in statuses.DefaultIfEmpty()

            orderby employee.Empcode

            select new EmployeeDto
            {
                Id = employee.Empcode,

                EmployeeNumber =
                    employee.Empcode.ToString(),

                FullNameAr =
                    employee.Fullname ?? string.Empty,

                FullNameEn =
                    employee.Fullname ?? string.Empty,

                WorkEmail =
                    employee.Email,

                Mobile =
                    employee.MobilePhone,

                HiringDate =
                    employee.EnrollmentDate,

                Status =
                    employee.EmpStatusId,

                DepartmentId =
                    employee.DeptId,

                JobTitleId =
                    employee.TitleId,

                ManagerId =
                    department != null
                        ? ConvertNullableDecimalToInt(
                            department.ManagerId)
                        : null,

                DepartmentName =
                    department != null
                        ? department.DeptNameConf
                        : null,

                JobTitleName =
                    title != null
                        ? title.TitleLable
                        : null,

                StatusName =
                    status != null
                        ? status.EmpStatusLable
                        : null,

                Active =
                    employee.Active
            };

        // =========================================================
        // PAGINATION
        // =========================================================

        return await result
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    // =========================================================
    // GET BY ID
    // =========================================================

    public async Task<EmployeeDto?> GetByIdAsync(int id)
    {
        var result =
            from employee in db.IntranetEmployees.AsNoTracking()

            where employee.Empcode == id

            join department in db.IntranetDepts.AsNoTracking()
                on employee.DeptId equals department.DeptId
                into departments

            from department in departments.DefaultIfEmpty()

            join title in db.IntranetTitles.AsNoTracking()
                on employee.TitleId equals title.TitleId
                into titles

            from title in titles.DefaultIfEmpty()

            join status in db.IntranetEmpStatuses.AsNoTracking()
                on employee.EmpStatusId equals status.EmpStatusId
                into statuses

            from status in statuses.DefaultIfEmpty()

            select new EmployeeDto
            {
                Id = employee.Empcode,

                EmployeeNumber =
                    employee.Empcode.ToString(),

                FullNameAr =
                    employee.Fullname ?? string.Empty,

                FullNameEn =
                    employee.Fullname ?? string.Empty,

                WorkEmail =
                    employee.Email,

                Mobile =
                    employee.MobilePhone,

                HiringDate =
                    employee.EnrollmentDate,

                Status =
                    employee.EmpStatusId,

                DepartmentId =
                    employee.DeptId,

                JobTitleId =
                    employee.TitleId,

                ManagerId =
                    department != null
                        ? ConvertNullableDecimalToInt(
                            department.ManagerId)
                        : null,

                DepartmentName =
                    department != null
                        ? department.DeptNameConf
                        : null,

                JobTitleName =
                    title != null
                        ? title.TitleLable
                        : null,

                StatusName =
                    status != null
                        ? status.EmpStatusLable
                        : null,

                Active =
                    employee.Active
            };

        return await result.FirstOrDefaultAsync();
    }


    // =========================================================
    // CREATE
    // =========================================================

    public async Task<int> CreateAsync(
        EmployeeDto dto,
        string? userId)
    {
        if (dto == null)
            throw new ArgumentNullException(nameof(dto));

        if (string.IsNullOrWhiteSpace(dto.EmployeeNumber))
        {
            throw new InvalidOperationException(
                "Employee number is required.");
        }

        if (!int.TryParse(
                dto.EmployeeNumber.Trim(),
                out int employeeCode))
        {
            throw new InvalidOperationException(
                "Employee number must be numeric.");
        }

        if (employeeCode <= 0)
        {
            throw new InvalidOperationException(
                "Employee number must be greater than zero.");
        }

        bool exists = await db.IntranetEmployees
            .AnyAsync(x => x.Empcode == employeeCode);

        if (exists)
        {
            throw new InvalidOperationException(
                "Employee number already exists.");
        }

        var employee = new IntranetEmployee
        {
            // EMPCODE is ValueGeneratedNever()
            Empcode = employeeCode,

            Fullname =
                Clean(dto.FullNameAr),

            Email =
                Clean(dto.WorkEmail),

            MobilePhone =
                Clean(dto.Mobile),

            EnrollmentDate =
                dto.HiringDate,

            EmpStatusId =
                dto.Status,

            DeptId =
                dto.DepartmentId,

            TitleId =
                dto.JobTitleId,

            Active = "Y",

            AddedBy =
                Clean(userId)
        };

        db.IntranetEmployees.Add(employee);

        await db.SaveChangesAsync();

        return employee.Empcode;
    }


    // =========================================================
    // UPDATE
    // =========================================================

    public async Task UpdateAsync(
        EmployeeDto dto,
        string? userId)
    {
        if (dto == null)
            throw new ArgumentNullException(nameof(dto));

        int employeeCode = dto.Id;

        // In case Id isn't populated but EmployeeNumber is.
        if (employeeCode <= 0 &&
            !string.IsNullOrWhiteSpace(dto.EmployeeNumber))
        {
            int.TryParse(
                dto.EmployeeNumber.Trim(),
                out employeeCode);
        }

        if (employeeCode <= 0)
        {
            throw new InvalidOperationException(
                "Invalid employee code.");
        }

        var employee =
            await db.IntranetEmployees
                .FirstOrDefaultAsync(
                    x => x.Empcode == employeeCode);

        if (employee == null)
        {
            throw new KeyNotFoundException(
                $"Employee {employeeCode} was not found.");
        }

        employee.Fullname =
            Clean(dto.FullNameAr);

        employee.Email =
            Clean(dto.WorkEmail);

        employee.MobilePhone =
            Clean(dto.Mobile);

        employee.EnrollmentDate =
            dto.HiringDate;

        employee.EmpStatusId =
            dto.Status;

        employee.DeptId =
            dto.DepartmentId;

        employee.TitleId =
            dto.JobTitleId;

        // Do not modify EMPCODE here.
        // It is the primary key of the live database.

        if (!string.IsNullOrWhiteSpace(userId))
        {
            employee.AddedBy = Clean(userId);
        }

        await db.SaveChangesAsync();
    }


    // =========================================================
    // DELETE / DEACTIVATE
    // =========================================================

    public async Task DeleteAsync(
        int id,
        string? userId)
    {
        var employee =
            await db.IntranetEmployees
                .FirstOrDefaultAsync(
                    x => x.Empcode == id);

        if (employee == null)
        {
            throw new KeyNotFoundException(
                $"Employee {id} was not found.");
        }

        /*
         * IMPORTANT:
         *
         * Do NOT physically delete employees from the
         * existing HR database.
         *
         * Employee codes may already be referenced by:
         * salary, vacations, missions, attendance, etc.
         *
         * We deactivate the employee instead.
         */

        employee.Active = "N";

        if (!string.IsNullOrWhiteSpace(userId))
        {
            employee.AddedBy =
                Clean(userId);
        }

        await db.SaveChangesAsync();
    }


    // =========================================================
    // HELPERS
    // =========================================================

    private static string? Clean(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return value.Trim();
    }


    private static int? ConvertNullableDecimalToInt(
        decimal? value)
    {
        if (!value.HasValue)
            return null;

        if (value.Value > int.MaxValue ||
            value.Value < int.MinValue)
            return null;

        return decimal.ToInt32(value.Value);
    }



    public async Task<int> GetCountAsync(
        string? search = null)
    {
        var query = db.IntranetEmployees
            .AsNoTracking()
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            search = search.Trim();

            bool isNumber =
                int.TryParse(search, out int employeeCode);

            query = query.Where(x =>
                (isNumber && x.Empcode == employeeCode) ||

                (x.Fullname != null &&
                 x.Fullname.Contains(search)) ||

                (x.Email != null &&
                 x.Email.Contains(search)) ||

                (x.MobilePhone != null &&
                 x.MobilePhone.Contains(search)));
        }

        return await query.CountAsync();
    }
}
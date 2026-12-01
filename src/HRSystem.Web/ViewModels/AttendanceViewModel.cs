using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRSystem.Web.ViewModels;

public class AttendanceViewModel
{
    public DateTime FromDate { get; set; }

    public DateTime ToDate { get; set; }

    public int? EmployeeCode { get; set; }

    public int? DepartmentId { get; set; }

    public string? Search { get; set; }

    public List<SelectListItem> Employees { get; set; } = new();

    public List<SelectListItem> Departments { get; set; } = new();

    public List<AttendanceRowViewModel> Records { get; set; } = new();

    // Pagination
    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 20;

    public int TotalRecords { get; set; }

    public int TotalPages =>
        PageSize > 0
            ? (int)Math.Ceiling(
                TotalRecords / (double)PageSize)
            : 0;

    public bool HasPreviousPage =>
        Page > 1;

    public bool HasNextPage =>
        Page < TotalPages;
}


public class AttendanceRowViewModel
{
    public int EmployeeCode { get; set; }

    public string EmployeeName { get; set; } = "";

    public string DepartmentName { get; set; } = "";

    public DateTime AttendanceDate { get; set; }

    public string? CheckIn { get; set; }

    public string? CheckOut { get; set; }

    public string Status { get; set; } = "";

    public int LateMinutes { get; set; }

    public string WorkingHours { get; set; } = "";
}
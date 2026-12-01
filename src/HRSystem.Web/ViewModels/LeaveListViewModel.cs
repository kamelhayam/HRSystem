using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRSystem.Web.ViewModels;

public class LeaveListViewModel
{
    public string? Search { get; set; }

    public int? EmployeeCode { get; set; }

    public decimal? LeaveTypeId { get; set; }

    public List<SelectListItem> Employees { get; set; } = new();

    public List<SelectListItem> LeaveTypes { get; set; } = new();

    public List<LeaveListRowViewModel> Records { get; set; } = new();

    public int Page { get; set; }

    public int PageSize { get; set; }

    public int TotalRecords { get; set; }

    public int TotalPages =>
        Math.Max(
            1,
            (int)Math.Ceiling(
                TotalRecords /
                (double)PageSize));

    public bool HasPreviousPage =>
        Page > 1;

    public bool HasNextPage =>
        Page < TotalPages;
}

public class LeaveListRowViewModel
{
    public decimal Id { get; set; }

    public int EmployeeCode { get; set; }

    public string EmployeeName { get; set; } = "";

    public decimal LeaveTypeId { get; set; }

    public string LeaveTypeName { get; set; } = "";

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public int NumberOfDays { get; set; }

    public int? AlternativeEmployeeCode { get; set; }

    public string? AlternativeEmployeeName { get; set; }

    public DateTime? RequestDate { get; set; }

    public string? Notes { get; set; }

    public bool? Status { get; set; }

    public bool? ManagerConfirmed { get; set; }

    public bool? AlternativeEmployeeConfirmed { get; set; }
}
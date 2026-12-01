using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace HRSystem.Web.ViewModels;

public class MissionRequestViewModel : IValidatableObject
{
    public decimal MissionId { get; set; }

    [Required(ErrorMessage = "Employee is required.")]
    [Display(Name = "Employee")]
    public decimal? EmployeeCode { get; set; }

    [Required(ErrorMessage = "Mission description is required.")]
    [Display(Name = "Mission Description")]
    [StringLength(
        1000,
        ErrorMessage = "Description cannot exceed 1000 characters.")]
    public string? Description { get; set; }

    [Required(ErrorMessage = "Start date is required.")]
    [Display(Name = "Start Date")]
    [DataType(DataType.Date)]
    public DateTime? StartDate { get; set; }

    [Required(ErrorMessage = "Start time is required.")]
    [Display(Name = "Start Time")]
    [DataType(DataType.Time)]
    public TimeSpan? StartTime { get; set; }

    [Required(ErrorMessage = "End date is required.")]
    [Display(Name = "End Date")]
    [DataType(DataType.Date)]
    public DateTime? EndDate { get; set; }

    [Required(ErrorMessage = "End time is required.")]
    [Display(Name = "End Time")]
    [DataType(DataType.Time)]
    public TimeSpan? EndTime { get; set; }

    [Display(Name = "Notes")]
    [StringLength(
        2000,
        ErrorMessage = "Notes cannot exceed 2000 characters.")]
    public string? Notes { get; set; }

    public string? Status { get; set; }

    public bool? ManagerConfirmed { get; set; }

    public bool? AlternativeConfirmed { get; set; }

    public int? AddedBy { get; set; }

    public List<SelectListItem> Employees { get; set; } = new();

    public IEnumerable<ValidationResult> Validate(
        ValidationContext validationContext)
    {
        if (StartDate.HasValue &&
            EndDate.HasValue &&
            EndDate.Value.Date < StartDate.Value.Date)
        {
            yield return new ValidationResult(
                "End Date cannot be before Start Date.",
                new[]
                {
                    nameof(EndDate)
                });
        }

        if (StartDate.HasValue &&
            EndDate.HasValue &&
            StartTime.HasValue &&
            EndTime.HasValue &&
            StartDate.Value.Date == EndDate.Value.Date &&
            EndTime.Value <= StartTime.Value)
        {
            yield return new ValidationResult(
                "End Time must be after Start Time for a same-day mission.",
                new[]
                {
                    nameof(EndTime)
                });
        }
    }
}


public class MissionRowViewModel
{
    public decimal MissionId { get; set; }

    public int EmployeeCode { get; set; }

    public string EmployeeName { get; set; } = "";

    public string DepartmentName { get; set; } = "";

    public string Description { get; set; } = "";

    public DateTime? StartDate { get; set; }

    public TimeSpan? StartTime { get; set; }

    public DateTime? EndDate { get; set; }

    public TimeSpan? EndTime { get; set; }

    public string? Notes { get; set; }

    public string? Status { get; set; }

    public bool? ManagerConfirmed { get; set; }

    public bool? AlternativeConfirmed { get; set; }

    public int? AddedBy { get; set; }

    public string StartText
    {
        get
        {
            string date =
                StartDate?.ToString("dd/MM/yyyy") ?? "-";

            string time =
                StartTime?.ToString(@"hh\:mm") ?? "";

            return $"{date} {time}".Trim();
        }
    }

    public string EndText
    {
        get
        {
            string date =
                EndDate?.ToString("dd/MM/yyyy") ?? "-";

            string time =
                EndTime?.ToString(@"hh\:mm") ?? "";

            return $"{date} {time}".Trim();
        }
    }

    public string StatusText
    {
        get
        {
            if (IsApproved)
            {
                return "Approved";
            }

            if (IsRejected)
            {
                return "Rejected";
            }

            return "Pending";
        }
    }

    public bool IsApproved =>
        string.Equals(
            Status?.Trim(),
            "Y",
            StringComparison.OrdinalIgnoreCase)
        ||
        (
            ManagerConfirmed == true &&
            AlternativeConfirmed == true
        );
    public bool IsRejected =>
        string.Equals(
            Status?.Trim(),
            "N",
            StringComparison.OrdinalIgnoreCase)
        ||
        ManagerConfirmed == false
        ||
        AlternativeConfirmed == false;
    public string StatusBadgeClass
    {
        get
        {
            if (IsApproved)
            {
                return "bg-success";
            }

            if (IsRejected)
            {
                return "bg-danger";
            }

            return "bg-warning text-dark";
        }
    }

    public string RowClass
    {
        get
        {
            if (IsApproved)
            {
                return "table-success";
            }

            if (IsRejected)
            {
                return "table-danger";
            }

            return "";
        }
    }
}


public class MissionListViewModel
{
    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public int? EmployeeCode { get; set; }

    public string Status { get; set; } = "All";

    public List<SelectListItem> Employees { get; set; } = new();

    public List<MissionRowViewModel> Records { get; set; } = new();

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public int TotalRecords { get; set; }

    public int TotalPages =>
        TotalRecords == 0
            ? 1
            : (int)Math.Ceiling(
                TotalRecords /
                (double)PageSize);

    public bool HasPreviousPage =>
        Page > 1;

    public bool HasNextPage =>
        Page < TotalPages;
}













public class MissionDetailsViewModel
{
    public decimal MissionId { get; set; }

    public int EmployeeCode { get; set; }

    public string EmployeeName { get; set; } = "";

    public string DepartmentName { get; set; } = "";

    public string Description { get; set; } = "";

    public DateTime? StartDate { get; set; }

    public TimeSpan? StartTime { get; set; }

    public DateTime? EndDate { get; set; }

    public TimeSpan? EndTime { get; set; }

    public string? Notes { get; set; }

    public string? Status { get; set; }

    public bool? ManagerConfirmed { get; set; }

    public bool? AlternativeConfirmed { get; set; }

    public int? AddedBy { get; set; }


    // =====================================================
    // DISPLAY START DATE/TIME
    // =====================================================

    public string StartText
    {
        get
        {
            string date =
                StartDate?.ToString("dd/MM/yyyy") ?? "-";

            string time =
                StartTime?.ToString(@"hh\:mm") ?? "";

            return $"{date} {time}".Trim();
        }
    }


    // =====================================================
    // DISPLAY END DATE/TIME
    // =====================================================

    public string EndText
    {
        get
        {
            string date =
                EndDate?.ToString("dd/MM/yyyy") ?? "-";

            string time =
                EndTime?.ToString(@"hh\:mm") ?? "";

            return $"{date} {time}".Trim();
        }
    }


    // =====================================================
    // APPROVED
    // =====================================================

    public bool IsApproved =>
        string.Equals(
            Status?.Trim(),
            "Y",
            StringComparison.OrdinalIgnoreCase)
        ||
        (
            ManagerConfirmed == true &&
            AlternativeConfirmed == true
        );


    // =====================================================
    // REJECTED
    // =====================================================

    public bool IsRejected =>
        string.Equals(
            Status?.Trim(),
            "N",
            StringComparison.OrdinalIgnoreCase)
        ||
        ManagerConfirmed == false
        ||
        AlternativeConfirmed == false;


    // =====================================================
    // PENDING
    // =====================================================

    public bool IsPending =>
        !IsApproved &&
        !IsRejected;


    // =====================================================
    // STATUS TEXT
    // =====================================================

    public string StatusText
    {
        get
        {
            if (IsApproved)
            {
                return "Approved";
            }

            if (IsRejected)
            {
                return "Rejected";
            }

            return "Pending";
        }
    }


    // =====================================================
    // STATUS COLOR
    // =====================================================

    public string StatusBadgeClass
    {
        get
        {
            if (IsApproved)
            {
                return "bg-success";
            }

            if (IsRejected)
            {
                return "bg-danger";
            }

            return "bg-warning text-dark";
        }
    }


    // =====================================================
    // ROW COLOR
    // =====================================================

    public string RowClass
    {
        get
        {
            if (IsApproved)
            {
                return "table-success";
            }

            if (IsRejected)
            {
                return "table-danger";
            }

            return "";
        }
    }
}
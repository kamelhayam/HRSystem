using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRSystem.Web.ViewModels;

public class MissionApprovalViewModel
{
    // =====================================================
    // FILTERS
    // =====================================================

    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public int? EmployeeCode { get; set; }

    public string ApprovalStatus { get; set; } = "ALL";
    public int? ManagerId { get; set; }

    public string ManagerName { get; set; } = "";

    // =====================================================
    // FILTER LISTS
    // =====================================================

    public List<SelectListItem> Employees { get; set; } = new();
    public List<SelectListItem> Managers { get; set; } = new();


    // =====================================================
    // RECORDS
    // =====================================================

    public List<MissionApprovalRowViewModel> Records { get; set; } = new();


    // =====================================================
    // PAGINATION
    // =====================================================

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 10;

    public int TotalRecords { get; set; }


    public int TotalPages =>
        TotalRecords == 0
            ? 1
            : (int)Math.Ceiling(
                TotalRecords / (double)PageSize);


    public bool HasPreviousPage =>
        Page > 1;


    public bool HasNextPage =>
        Page < TotalPages;
}



public class MissionApprovalRowViewModel
{
    // =====================================================
    // MISSION
    // =====================================================
    public string ApprovalStatus { get; set; } = "ALL";
    public int Duration { get; set; }
    public DateTime? RequestDate { get; set; }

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

    public int? AddedBy { get; set; }


    // =====================================================
    // APPROVAL DATABASE VALUES
    // =====================================================

    public string? Status { get; set; }

    public bool? ManagerConfirmed { get; set; }

    public bool? AlternativeConfirmed { get; set; }


    // =====================================================
    // MANAGER
    //
    // These must be mapped from your actual database data.
    // =====================================================

    public int? ManagerId { get; set; }

    public string ManagerName { get; set; } = "";


    // =====================================================
    // ALTERNATIVE EMPLOYEE
    // =====================================================

    public int? AlternativeEmployeeCode { get; set; }

    public string AlternativeEmployeeName { get; set; } = "";


    // =====================================================
    // LOGGED-IN USER ROLE
    // =====================================================

    public bool IsCurrentUserManager { get; set; }

    public bool IsCurrentUserAlternative { get; set; }


    // =====================================================
    // DISPLAY START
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
    // DISPLAY END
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
    // FINAL APPROVAL STATUS
    // =====================================================

    public bool IsApproved =>
        string.Equals(
            Status?.Trim(),
            "Y",
            StringComparison.OrdinalIgnoreCase)
        ||
        (
            ManagerConfirmed == true &&
            (
                !AlternativeEmployeeCode.HasValue ||
                AlternativeConfirmed == true
            )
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


    public bool IsPending =>
        !IsApproved &&
        !IsRejected;


    // =====================================================
    // ALTERNATIVE EMPLOYEE CAN APPROVE
    // =====================================================

    public bool CanAlternativeApprove =>
        IsCurrentUserAlternative &&
        IsPending &&
        AlternativeConfirmed == null;
    /// <summary>
    /// /change Descidion
    /// 
    public bool CanChangeDecision =>
     StartDate.HasValue &&
     DateTime.Today <= StartDate.Value.Date;
    /////////////////////////
    /// 
    /// </summary>

    // =====================================================
    // MANAGER CAN APPROVE
    // =====================================================

    public bool CanManagerApprove =>
        IsCurrentUserManager &&
        IsPending &&
        ManagerConfirmed == null &&
        (
            !AlternativeEmployeeCode.HasValue ||
            AlternativeConfirmed == true
        );


    // =====================================================
    // CURRENT USER CAN APPROVE
    // =====================================================

    public bool CanApprove =>
        CanAlternativeApprove ||
        CanManagerApprove;


    // =====================================================
    // CURRENT USER ROLE
    // =====================================================

    public string ApprovalRole
    {
        get
        {
            if (IsCurrentUserManager &&
                IsCurrentUserAlternative)
            {
                return "Manager / Alternative";
            }

            if (IsCurrentUserManager)
            {
                return "Manager";
            }

            if (IsCurrentUserAlternative)
            {
                return "Alternative Employee";
            }

            return "";
        }
    }


    // =====================================================
    // CURRENT USER STATUS
    // =====================================================

    public string MyApprovalStatus
    {
        get
        {
            if (IsCurrentUserAlternative)
            {
                if (AlternativeConfirmed == true)
                {
                    return "Approved";
                }

                if (AlternativeConfirmed == false)
                {
                    return "Rejected";
                }

                return "Pending";
            }


            if (IsCurrentUserManager)
            {
                if (ManagerConfirmed == true)
                {
                    return "Approved";
                }

                if (ManagerConfirmed == false)
                {
                    return "Rejected";
                }

                if (AlternativeEmployeeCode.HasValue &&
                    AlternativeConfirmed == null)
                {
                    return "Waiting Alternative";
                }

                if (AlternativeEmployeeCode.HasValue &&
                    AlternativeConfirmed == false)
                {
                    return "Alternative Rejected";
                }

                return "Pending";
            }


            return "";
        }
    }


    // =====================================================
    // GENERAL STATUS TEXT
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

            if (AlternativeEmployeeCode.HasValue &&
                AlternativeConfirmed == null)
            {
                return "Waiting Alternative";
            }

            if (ManagerConfirmed == null)
            {
                return "Waiting Manager";
            }

            return "Pending";
        }
    }


    // =====================================================
    // STATUS BADGE COLOR
    // =====================================================

    public string StatusBadgeClass
    {
        get
        {
            // APPROVED = GREEN
            if (IsApproved)
            {
                return "bg-success";
            }

            // REJECTED = RED
            if (IsRejected)
            {
                return "bg-danger";
            }

            // PENDING = YELLOW BADGE
            if (IsPending)
            {
                return "bg-warning text-dark";
            }

            return "bg-secondary";
        }
    }

    // =====================================================
    // ROW COLOR
    // =====================================================

    public string RowClass
    {
        get
        {
            // APPROVED = GREEN
            if (IsApproved)
            {
                return "table-success";
            }

            // REJECTED = RED
            if (IsRejected)
            {
                return "table-danger";
            }

            // PENDING / WAITING / NO ACTION = WHITE
            return "";
        }
    }
}
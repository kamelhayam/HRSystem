using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRSystem.Web.ViewModels;

public class LeaveApprovalViewModel
{
    public DateTime? FromDate { get; set; }

    public DateTime? ToDate { get; set; }

    public int? EmployeeCode { get; set; }

    public int? ManagerId { get; set; }

    public decimal? LeaveTypeId { get; set; }

    public string ApprovalStatus { get; set; } = "Pending";

    public List<SelectListItem> Employees { get; set; } = new();

    public List<SelectListItem> Managers { get; set; } = new();

    public List<SelectListItem> LeaveTypes { get; set; } = new();

    public List<LeaveApprovalRowViewModel> Records { get; set; } = new();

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


public class LeaveApprovalRowViewModel
{
    public decimal Id { get; set; }

    public int EmployeeCode { get; set; }

    public string EmployeeName { get; set; } = "";

    public string DepartmentName { get; set; } = "";

    public decimal? LeaveTypeId { get; set; }

    public string LeaveTypeName { get; set; } = "";

    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    public int Duration { get; set; }

    public int? ManagerId { get; set; }

    public string ManagerName { get; set; } = "";

    public int? AlternativeEmployeeCode { get; set; }

    public string AlternativeEmployeeName { get; set; } = "";

    public bool? AlternativeEmployeeConfirmed { get; set; }

    public bool? ManagerConfirmed { get; set; }

    public bool? Status { get; set; }

    public DateTime? RequestDate { get; set; }

    public string? Notes { get; set; }


    // =====================================================
    // CURRENT LOGGED-IN USER ROLE
    // =====================================================

    public bool IsCurrentUserManager { get; set; }

    public bool IsCurrentUserAlternative { get; set; }


    // =====================================================
    // CAN CHANGE DECISION?
    //
    // Allowed only BEFORE vacation StartDate.
    // =====================================================

    public bool CanChangeDecision =>
        StartDate.HasValue &&
        DateTime.Today <= StartDate.Value.Date;


    // =====================================================
    // CURRENT USER APPROVED?
    // =====================================================

    public bool CurrentUserApproved =>
        (IsCurrentUserManager &&
         ManagerConfirmed == true)
        ||
        (IsCurrentUserAlternative &&
         AlternativeEmployeeConfirmed == true);


    // =====================================================
    // CURRENT USER REJECTED?
    // =====================================================

    public bool CurrentUserRejected =>
        (IsCurrentUserManager &&
         ManagerConfirmed == false)
        ||
        (IsCurrentUserAlternative &&
         AlternativeEmployeeConfirmed == false);


    // =====================================================
    // MANAGER CAN APPROVE
    // =====================================================

    public bool CanManagerApprove =>
        IsCurrentUserManager &&
        CanChangeDecision &&
        ManagerConfirmed != true &&
        (
            !AlternativeEmployeeCode.HasValue ||
            AlternativeEmployeeConfirmed == true
        );


    // =====================================================
    // MANAGER CAN REJECT
    // =====================================================

    public bool CanManagerReject =>
        IsCurrentUserManager &&
        CanChangeDecision &&
        ManagerConfirmed != false;


    // =====================================================
    // ALTERNATIVE CAN APPROVE
    // =====================================================

    public bool CanAlternativeApprove =>
        IsCurrentUserAlternative &&
        CanChangeDecision &&
        AlternativeEmployeeConfirmed != true;


    // =====================================================
    // ALTERNATIVE CAN REJECT
    // =====================================================

    public bool CanAlternativeReject =>
        IsCurrentUserAlternative &&
        CanChangeDecision &&
        AlternativeEmployeeConfirmed != false;


    // =====================================================
    // CURRENT USER CAN TAKE ACTION
    // =====================================================

    public bool CanApprove =>
        CanManagerApprove ||
        CanAlternativeApprove;


    // =====================================================
    // DISPLAY ROLE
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
    // CURRENT USER APPROVAL STATUS
    // =====================================================

    public string MyApprovalStatus
    {
        get
        {
            // Alternative employee
            if (IsCurrentUserAlternative)
            {
                if (AlternativeEmployeeConfirmed == true)
                {
                    return "Approved";
                }

                if (AlternativeEmployeeConfirmed == false)
                {
                    return "Rejected";
                }

                return "Pending";
            }


            // Manager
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
                    AlternativeEmployeeConfirmed != true)
                {
                    return "Waiting Alternative";
                }

                return "Pending";
            }

            return "";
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
            if (MyApprovalStatus == "Approved")
            {
                return "bg-success";
            }

            // REJECTED = RED
            if (MyApprovalStatus == "Rejected")
            {
                return "bg-danger";
            }

            // Waiting = Yellow
            if (MyApprovalStatus == "Waiting Alternative")
            {
                return "bg-warning text-dark";
            }

            // Pending = no blue
            if (MyApprovalStatus == "Pending")
            {
                return "bg-warning text-dark";
            }

            return "bg-secondary";
        }
    }


    // =====================================================
    // ROW COLOR
    //
    // Approved = GREEN
    // Rejected = RED
    // Pending = NORMAL
    // Waiting = NORMAL
    // =====================================================

    public string RowClass
    {
        get
        {
            if (CurrentUserApproved)
            {
                return "table-success";
            }

            if (CurrentUserRejected)
            {
                return "table-danger";
            }

            // DO NOT color pending
            // DO NOT color waiting alternative
            return "";
        }
    }
}






using System;

namespace HRSystem.Web.ViewModels.Permissions
{
    public class PermissionApprovalViewModel
    {
        public decimal ReqId { get; set; }

        public decimal EmpCode { get; set; }

        public string EmployeeName { get; set; } = "";

        public string StartDate { get; set; } = "";

        public string EndDate { get; set; } = "";

        public string StartTime { get; set; } = "";

        public string EndTime { get; set; } = "";

        public string? Description { get; set; }

        public string? Comments { get; set; }

        public bool? Paied { get; set; }

        public string? Status { get; set; }

        public bool? MgrConfirm { get; set; }

        public bool? AltEmpConfirm { get; set; }


        // Identify why the current user can approve
        public bool IsCurrentUserManager { get; set; }

        public bool IsCurrentUserAlternative { get; set; }


        public string StatusText
        {
            get
            {
                return Status?.Trim().ToUpper() switch
                {
                    "Y" => "Approved",
                    "N" => "Rejected",
                    _ => "Pending"
                };
            }
        }


        public string StatusCssClass
        {
            get
            {
                return Status?.Trim().ToUpper() switch
                {
                    "Y" => "table-success",
                    "N" => "table-danger",
                    _ => ""
                };
            }
        }


        public bool IsPending =>
            string.IsNullOrWhiteSpace(Status);


        public bool IsApproved =>
            Status?.Trim().Equals(
                "Y",
                StringComparison.OrdinalIgnoreCase) == true;


        public bool IsRejected =>
            Status?.Trim().Equals(
                "N",
                StringComparison.OrdinalIgnoreCase) == true;


        public bool CanApprove =>
            IsCurrentUserManager ||
            IsCurrentUserAlternative;


        public bool CanReject =>
            IsCurrentUserManager ||
            IsCurrentUserAlternative;
    }
}
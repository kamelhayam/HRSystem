using System;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
namespace HRSystem.Web.ViewModels.Permissions
{
    public class PermissionFormViewModel
    {
        public List<SelectListItem> Employees { get; set; } = new();
        public decimal? ReqId { get; set; }

        public decimal? EmpCode { get; set; }

        public string? EmployeeName { get; set; }


        [Required(ErrorMessage = "Permission date is required.")]
        [Display(Name = "Permission Date")]
        [DataType(DataType.Date)]
        public DateTime? PermissionDate { get; set; }


        [Required(ErrorMessage = "Start time is required.")]
        [Display(Name = "From Time")]
        [DataType(DataType.Time)]
        public TimeSpan? StartTime { get; set; }


        [Required(ErrorMessage = "End time is required.")]
        [Display(Name = "To Time")]
        [DataType(DataType.Time)]
        public TimeSpan? EndTime { get; set; }


        [Required(ErrorMessage = "Reason is required.")]
        [Display(Name = "Reason")]
        [StringLength(255)]
        public string? Description { get; set; }


        [Display(Name = "Comments")]
        [StringLength(255)]
        public string? Comments { get; set; }


        [Display(Name = "Paid Permission")]
        public bool Paied { get; set; }


        public string? Status { get; set; }

        public bool? MgrConfirm { get; set; }

        public bool? AltEmpConfirm { get; set; }

        public int? AddBy { get; set; }
    }
}
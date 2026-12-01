using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace HRSystem.Web.ViewModels;

public class LeaveRequestViewModel
{
    public decimal? Id { get; set; }

    [Required]
    [Display(Name = "Employee")]
    public int? EmployeeCode { get; set; }

    [Required]
    [Display(Name = "Leave Type")]
    public decimal? LeaveTypeId { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "Start Date")]
    public DateTime? StartDate { get; set; }

    [Required]
    [DataType(DataType.Date)]
    [Display(Name = "End Date")]
    public DateTime? EndDate { get; set; }

    [Display(Name = "Alternative Employee")]
    public int? AlternativeEmployeeCode { get; set; }

    [StringLength(255)]
    public string? Notes { get; set; }

    public List<SelectListItem> Employees { get; set; } = new();

    public List<SelectListItem> LeaveTypes { get; set; } = new();
}
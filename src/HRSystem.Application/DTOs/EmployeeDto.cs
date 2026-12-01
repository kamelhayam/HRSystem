using System.ComponentModel.DataAnnotations;

namespace HRSystem.Application.DTOs;

public class EmployeeDto
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Employee number is required.")]
    [Display(Name = "Employee Number")]
    public string EmployeeNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Employee name is required.")]
    [Display(Name = "Arabic Name")]
    public string FullNameAr { get; set; } = string.Empty;

    [Display(Name = "English Name")]
    public string FullNameEn { get; set; } = string.Empty;

    [EmailAddress]
    [Display(Name = "Work Email")]
    public string? WorkEmail { get; set; }

    [Display(Name = "Mobile")]
    public string? Mobile { get; set; }

    [Display(Name = "Hiring Date")]
    [DataType(DataType.Date)]
    public DateTime? HiringDate { get; set; }

    [Display(Name = "Status")]
    public int? Status { get; set; }

    [Display(Name = "Department")]
    public int? DepartmentId { get; set; }

    [Display(Name = "Job Title")]
    public int? JobTitleId { get; set; }

    [Display(Name = "Manager")]
    public int? ManagerId { get; set; }

    public string? DepartmentName { get; set; }

    public string? JobTitleName { get; set; }

    public string? StatusName { get; set; }

    public string? Active { get; set; }
}
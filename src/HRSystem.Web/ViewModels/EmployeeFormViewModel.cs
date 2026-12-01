using HRSystem.Application.DTOs;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace HRSystem.Web.ViewModels;

public class EmployeeFormViewModel
{
    public EmployeeDto Employee { get; set; } = new();

    public List<SelectListItem> Departments { get; set; } = new();

    public List<SelectListItem> JobTitles { get; set; } = new();

    public List<SelectListItem> Managers { get; set; } = new();
}
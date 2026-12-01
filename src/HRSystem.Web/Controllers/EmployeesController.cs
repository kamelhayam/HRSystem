using HRSystem.Application.DTOs;
using HRSystem.Application.Interfaces;
using HRSystem.Infrastructure.Data;
using HRSystem.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace HRSystem.Web.Controllers;

[Authorize(Roles = "SuperAdmin,HRAdmin,HRManager")]
public class EmployeesController : Controller
{
    private readonly IEmployeeService _employeeService;
    private readonly AradositeDbContext _db;

    public EmployeesController(
        IEmployeeService employeeService,
        AradositeDbContext db)
    {
        _employeeService = employeeService;
        _db = db;
    }

    // ============================================================
    // INDEX
    // ============================================================

    [HttpGet]
    public async Task<IActionResult> Index(
    string? search,
    int page = 1)
    {
        const int pageSize = 10;

        if (page < 1)
        {
            page = 1;
        }

        // Total employees matching the search
        var totalEmployees =
            await _employeeService.GetCountAsync(search);

        var totalPages =
            (int)Math.Ceiling(
                totalEmployees / (double)pageSize);

        if (totalPages > 0 && page > totalPages)
        {
            page = totalPages;
        }

        var employees =
            await _employeeService.GetAllAsync(
                search,
                page,
                pageSize);

        ViewBag.Search = search;
        ViewBag.CurrentPage = page;
        ViewBag.TotalPages = totalPages;
        ViewBag.TotalEmployees = totalEmployees;

        return View(employees);
    }


    // ============================================================
    // CREATE - GET
    // ============================================================

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var viewModel =
            await BuildEmployeeFormViewModelAsync(
                new EmployeeDto());

        return View("Form", viewModel);
    }

    // ============================================================
    // CREATE - POST
    // ============================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        EmployeeFormViewModel viewModel)
    {
        if (!ModelState.IsValid)
        {
            viewModel =
                await BuildEmployeeFormViewModelAsync(
                    viewModel.Employee);

            return View("Form", viewModel);
        }

        try
        {
            await _employeeService.CreateAsync(
                viewModel.Employee,
                User.Identity?.Name);

            TempData["Success"] =
                "Employee created successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(
                "Employee.EmployeeNumber",
                ex.Message);

            viewModel =
                await BuildEmployeeFormViewModelAsync(
                    viewModel.Employee);

            return View("Form", viewModel);
        }
    }

    // ============================================================
    // EDIT - GET
    // ============================================================

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var employee =
            await _employeeService.GetByIdAsync(id);

        if (employee == null)
        {
            return NotFound();
        }

        var viewModel =
            await BuildEmployeeFormViewModelAsync(
                employee);

        return View("Form", viewModel);
    }

    // ============================================================
    // EDIT - POST
    // ============================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        EmployeeFormViewModel viewModel)
    {
        if (!ModelState.IsValid)
        {
            viewModel =
                await BuildEmployeeFormViewModelAsync(
                    viewModel.Employee);

            return View("Form", viewModel);
        }

        try
        {
            await _employeeService.UpdateAsync(
                viewModel.Employee,
                User.Identity?.Name);

            TempData["Success"] =
                "Employee updated successfully.";

            return RedirectToAction(nameof(Index));
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    // ============================================================
    // DELETE
    // ============================================================

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _employeeService.DeleteAsync(
                id,
                User.Identity?.Name);

            TempData["Success"] =
                "Employee deleted successfully.";
        }
        catch (KeyNotFoundException)
        {
            TempData["Error"] =
                "Employee was not found.";
        }

        return RedirectToAction(nameof(Index));
    }

    // ============================================================
    // BUILD FORM VIEW MODEL
    // ============================================================

    private async Task<EmployeeFormViewModel>
        BuildEmployeeFormViewModelAsync(
            EmployeeDto employee)
    {
        // ========================================================
        // DEPARTMENTS - IntranetDepts
        // ========================================================

        var departments =
            await _db.IntranetDepts
                .AsNoTracking()
                .OrderBy(x => x.DeptNameConf)
                .Select(x => new SelectListItem
                {
                    Value = x.DeptId.ToString(),
                    Text = x.DeptNameConf ?? ""
                })
                .ToListAsync();

        // ========================================================
        // JOB TITLES - IntranetTitles
        // ========================================================

        var jobTitles =
            await _db.IntranetTitles
                .AsNoTracking()
                .OrderBy(x => x.TitleLable)
                .Select(x => new SelectListItem
                {
                    Value = x.TitleId.ToString(),
                    Text = x.TitleLable ?? ""
                })
                .ToListAsync();

        // ========================================================
        // MANAGERS - IntranetEmployees
        // ========================================================

        var managers =
            await _db.IntranetEmployees
                .AsNoTracking()
                .Where(x =>
                    employee.Id == 0 ||
                    x.Empcode != employee.Id)
                .OrderBy(x => x.Fullname)
                .Select(x => new SelectListItem
                {
                    Value = x.Empcode.ToString(),

                    Text =
                        x.Empcode.ToString() +
                        " - " +
                        (x.Fullname ?? "")
                })
                .ToListAsync();

        // ========================================================
        // RETURN VIEW MODEL
        // ========================================================

        return new EmployeeFormViewModel
        {
            Employee = employee,
            Departments = departments,
            JobTitles = jobTitles,
            Managers = managers
        };
    }
}
using HRSystem.Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HRSystem.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly AradositeDbContext _db;

    public HomeController(AradositeDbContext db)
    {
        _db = db;
    }

    // ============================================================
    // DASHBOARD
    // ============================================================

    public async Task<IActionResult> Index()
    {
        // Total employees
        ViewBag.Employees =
            await _db.IntranetEmployees
                .AsNoTracking()
                .CountAsync();

        // Total departments
        ViewBag.Departments =
            await _db.IntranetDepts
                .AsNoTracking()
                .CountAsync();

        // Leave / vacation requests
        ViewBag.PendingLeave =
            await _db.TblEmpVacs
                .AsNoTracking()
                .CountAsync();

        return View();
    }

    // ============================================================
    // ERROR
    // ============================================================

    [AllowAnonymous]
    public IActionResult Error()
    {
        return View();
    }
}
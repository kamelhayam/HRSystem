using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HRSystem.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,SuperAdmin")]
    public class DashboardController : Controller
    {
        // =========================================================
        // ADMIN DASHBOARD
        // GET: /Admin/Dashboard
        // =========================================================

        [HttpGet]
        public IActionResult Index()
        {
            // Current logged-in username
            ViewBag.CurrentUserName =
                User.Identity?.Name ?? "Administrator";


            // =====================================================
            // CURRENT USER ROLE
            // =====================================================

            if (User.IsInRole("SuperAdmin"))
            {
                ViewBag.CurrentRole = "SuperAdmin";
            }
            else if (User.IsInRole("Admin"))
            {
                ViewBag.CurrentRole = "Admin";
            }
            else if (User.IsInRole("Manager"))
            {
                ViewBag.CurrentRole = "Manager";
            }
            else if (User.IsInRole("Employee"))
            {
                ViewBag.CurrentRole = "Employee";
            }
            else
            {
                ViewBag.CurrentRole = "User";
            }


            // =====================================================
            // ROLE ACCESS FLAGS
            // =====================================================

            ViewBag.IsSuperAdmin =
                User.IsInRole("SuperAdmin");

            ViewBag.IsAdmin =
                User.IsInRole("Admin");

            ViewBag.IsManager =
                User.IsInRole("Manager");

            ViewBag.IsEmployee =
                User.IsInRole("Employee");


            // =====================================================
            // RETURN DASHBOARD VIEW
            // =====================================================

            return View();
        }
    }
}
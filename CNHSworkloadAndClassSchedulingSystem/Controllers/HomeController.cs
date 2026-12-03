
using CNHSworkloadAndClassSchedulingSystem.Data;
using CNHSworkloadAndClassSchedulingSystem.Models;
using CNHSworkloadAndClassSchedulingSystem.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace CNHSworkloadAndClassSchedulingSystem.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // ==============================
            // SUBJECTS
            // ==============================

            // Count distinct JHS Subjects
            ViewBag.JhsSubjects = await _context.SubjectOfferings
                .Where(o => o.ClassSection.Department == Models.Enums.Department.JHS)
                .Select(o => o.SubjectID)
                .Distinct()
                .CountAsync();

            // Count distinct SHS Subjects
            ViewBag.ShsSubjects = await _context.SubjectOfferings
                .Where(o => o.ClassSection.Department == Models.Enums.Department.SHS)
                .Select(o => o.SubjectID)
                .Distinct()
                .CountAsync();

            // Count all registered Subjects
            ViewBag.TotalSubjects = await _context.Subjects
                .CountAsync();


            // ==============================
            // CLASSES
            // ==============================

            // Count JHS Classes
            ViewBag.JhsClasses = await _context.ClassSections
                .CountAsync(c => c.Department == Models.Enums.Department.JHS);

            // Count SHS Classes
            ViewBag.ShsClasses = await _context.ClassSections
                .CountAsync(c => c.Department == Models.Enums.Department.SHS);

            // Total Classes
            ViewBag.TotalClasses =
                ViewBag.JhsClasses + ViewBag.ShsClasses;


            // ==============================
            // TEACHERS
            // ==============================

            ViewBag.TotalTeachers =
                await _context.Teachers.CountAsync();


            // ==============================
            // USERS
            // ==============================

            ViewBag.TotalUsers =
                await _context.ApplicationUsers.CountAsync();


            return View();
        }


        // ==============================
        // PRIVACY
        // ==============================

        public IActionResult Privacy()
        {
            return View();
        }


        // ==============================
        // ERROR
        // ==============================

        [ResponseCache(
            Duration = 0,
            Location = ResponseCacheLocation.None,
            NoStore = true)]
        public IActionResult Error()
        {
            return View(
                new ErrorViewModel
                {
                    RequestId =
                        Activity.Current?.Id ??
                        HttpContext.TraceIdentifier
                });
        }
    }
}


using CNHSworkloadAndClassSchedulingSystem.Data;
using CNHSworkloadAndClassSchedulingSystem.Models.Domain;
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;
using CNHSworkloadAndClassSchedulingSystem.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CNHSworkloadAndClassSchedulingSystem.Controllers
{
    public class TermController : Controller
    {
        private readonly ApplicationDbContext _context;

        public TermController(ApplicationDbContext context)
        {
            _context = context;
        }


        [HttpGet]
        public async Task<IActionResult> Index()
        {
            // Get the currently active school year.
            var activeSchoolYear = await _context.SchoolYears
                .AsNoTracking()
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            // If there is no active school year, display an empty list.
            if (activeSchoolYear == null)
            {
                ViewBag.HasActiveSchoolYear = false;
                ViewBag.ActiveSchoolYearLabel = null;

                ViewBag.TermsWithSubjectOfferings = new List<int>();
                ViewBag.TermsWithScheduleAssignments = new List<int>();

                return View(new List<Term>());
            }

            // Display only terms belonging to the active school year.
            var terms = await _context.Terms
                .AsNoTracking()
                .Where(t =>
                    t.SchoolYearID == activeSchoolYear.SchoolYearId)
                .OrderBy(t => t.TermNumber)
                .ToListAsync();

            ViewBag.HasActiveSchoolYear = true;
            ViewBag.ActiveSchoolYearLabel = activeSchoolYear.YearLabel;

            // Identify terms that already have subject offerings.
            ViewBag.TermsWithSubjectOfferings = await _context.SubjectOfferings
                .AsNoTracking()
                .Where(so => so.Term.SchoolYearID ==
                             activeSchoolYear.SchoolYearId)
                .Select(so => so.TermID)
                .Distinct()
                .ToListAsync();

            // Identify terms assigned to class-section schedules.
            ViewBag.TermsWithScheduleAssignments =
                await _context.ClassSectionSchedules
                    .AsNoTracking()
                    .Where(cs => cs.Term.SchoolYearID ==
                                 activeSchoolYear.SchoolYearId)
                    .Select(cs => cs.TermID)
                    .Distinct()
                    .ToListAsync();

            return View(terms);
        }


        [HttpGet]
        public async Task<IActionResult> AddTerm()
        {
            var currentSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (currentSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "Please set a current school year first.";

                return RedirectToAction("Index", "SchoolYear");
            }

            int nextTermNumber = (await _context.Terms
                .Where(t => t.SchoolYearID ==
                            currentSchoolYear.SchoolYearId)
                .Select(t => (int?)t.TermNumber)
                .MaxAsync() ?? 0) + 1;

            var viewModel = new AddTermViewModel
            {
                SchoolYearLabel = currentSchoolYear.YearLabel,
                TermNumber = nextTermNumber
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTerm(
            AddTermViewModel viewModel)
        {
            var currentSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (currentSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "Please set a current school year first.";

                return RedirectToAction("Index", "SchoolYear");
            }

            bool termExists = await _context.Terms.AnyAsync(t =>
                t.SchoolYearID == currentSchoolYear.SchoolYearId &&
                t.TermNumber == viewModel.TermNumber);

            if (termExists)
            {
                ModelState.AddModelError(
                    nameof(viewModel.TermNumber),
                    "This term number already exists for the current school year.");
            }

            if (!ModelState.IsValid)
            {
                viewModel.SchoolYearLabel =
                    currentSchoolYear.YearLabel;

                return View(viewModel);
            }

            var term = new Term
            {
                SchoolYearID = currentSchoolYear.SchoolYearId,
                TermNumber = viewModel.TermNumber,
                InstructionalDays = viewModel.InstructionalDays
            };

            _context.Terms.Add(term);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"Term {term.TermNumber} was added successfully.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> EditTerm(int id)
        {
            var term = await _context.Terms
                .Include(t => t.SchoolYear)
                .FirstOrDefaultAsync(t => t.TermID == id);

            if (term == null)
            {
                return NotFound();
            }

            var viewModel = new AddTermViewModel
            {
                SchoolYearLabel = term.SchoolYear.YearLabel,
                TermNumber = term.TermNumber,
                InstructionalDays = term.InstructionalDays
            };

            ViewBag.TermID = term.TermID;

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTerm(
            int id,
            AddTermViewModel viewModel)
        {
            var term = await _context.Terms
                .FirstOrDefaultAsync(t => t.TermID == id);

            if (term == null)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                ViewBag.TermID = id;
                return View(viewModel);
            }

            term.InstructionalDays = viewModel.InstructionalDays;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Term updated successfully.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteTerm(int id)
        {
            // Find the term.
            var term = await _context.Terms
                .FirstOrDefaultAsync(t => t.TermID == id);

            if (term == null)
            {
                return NotFound();
            }

            // Prevent deletion if subject offerings already exist.
            bool hasSubjectOfferings = await _context.SubjectOfferings
                .AnyAsync(so => so.TermID == id);

            if (hasSubjectOfferings)
            {
                TempData["ErrorMessage"] =
                    "This term cannot be deleted because it already has subject offerings.";

                return RedirectToAction(nameof(Index));
            }

            // Prevent deletion if the term is assigned to class-section schedules.
            bool hasScheduleAssignments = await _context.ClassSectionSchedules
                .AnyAsync(cs => cs.TermID == id);

            if (hasScheduleAssignments)
            {
                TempData["ErrorMessage"] =
                    "This term cannot be deleted because it is already assigned to class-section schedules.";

                return RedirectToAction(nameof(Index));
            }

            // Delete the term.
            _context.Terms.Remove(term);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"Term {term.TermNumber} was deleted successfully.";

            return RedirectToAction(nameof(Index));
        }

    }
}

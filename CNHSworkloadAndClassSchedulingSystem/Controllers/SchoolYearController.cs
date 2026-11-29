
using CNHSworkloadAndClassSchedulingSystem.Data;
using CNHSworkloadAndClassSchedulingSystem.Models.Domain;
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;
using CNHSworkloadAndClassSchedulingSystem.Models.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CNHSworkloadAndClassSchedulingSystem.Controllers
{
    public class SchoolYearController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SchoolYearController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var schoolYears = await _context.SchoolYears
                .OrderByDescending(s => s.SchoolYearId)
                .ToListAsync();

            return View(schoolYears);
        }

        [HttpGet]
        public IActionResult AddSchoolYear()
        {
            var viewModel = new AddSchoolYearViewModel
            {
                StartYear = DateTime.Now.Year,
                EndYear = DateTime.Now.Year + 1,
                Status = SchoolYearStatus.Setup
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddSchoolYear(
            AddSchoolYearViewModel viewModel)
        {
            if (viewModel.EndYear != viewModel.StartYear + 1)
            {
                ModelState.AddModelError(
                    nameof(viewModel.EndYear),
                    "The end year must be exactly one year after the start year.");
            }

            string yearLabel =
                $"{viewModel.StartYear}-{viewModel.EndYear}";

            if (await _context.SchoolYears
                .AnyAsync(s => s.YearLabel == yearLabel))
            {
                ModelState.AddModelError(
                    nameof(viewModel.StartYear),
                    "This school year already exists.");
            }

            if (!ModelState.IsValid)
            {
                return View(viewModel);
            }

            var schoolYear = new SchoolYear
            {
                YearLabel = yearLabel,
                Status = SchoolYearStatus.Setup
            };

            _context.SchoolYears.Add(schoolYear);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }


        [HttpGet]
        public async Task<IActionResult> SetupClassSections(int id)
        {
            // Retrieve the school year being prepared
            var schoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy => sy.SchoolYearId == id);

            if (schoolYear == null)
            {
                return NotFound();
            }

            // Only Setup school years can undergo section preparation
            if (schoolYear.Status != SchoolYearStatus.Setup)
            {
                TempData["ErrorMessage"] =
                    "Only school years with Setup status can prepare class sections.";

                return RedirectToAction(nameof(Index));
            }

            // Determine the immediately preceding school year
            int? previousSchoolYearID = null;
            string? previousSchoolYearLabel = null;

            var previousSections = new List<PreviousClassSectionOptionViewModel>();

            string[] years = schoolYear.YearLabel!.Split('-');

            if (years.Length == 2 &&
                int.TryParse(years[0], out int startYear))
            {
                string previousYearLabel =
                    $"{startYear - 1}-{startYear}";

                var previousSchoolYear = await _context.SchoolYears
                    .FirstOrDefaultAsync(sy =>
                        sy.YearLabel == previousYearLabel);

                if (previousSchoolYear != null)
                {
                    previousSchoolYearID = previousSchoolYear.SchoolYearId;
                    previousSchoolYearLabel = previousSchoolYear.YearLabel;

                    previousSections = await _context.ClassSections
                        .Where(cs =>
                            cs.SchoolYearID == previousSchoolYear.SchoolYearId)
                        .OrderBy(cs => cs.Department)
                        .ThenBy(cs => cs.GradeLevel)
                        .ThenBy(cs => cs.SectionName)
                        .Select(cs => new PreviousClassSectionOptionViewModel
                        {
                            ClassSectionID = cs.ClassSectionID,
                            Department = cs.Department,
                            GradeLevel = cs.GradeLevel,
                            SectionName = cs.SectionName,
                            IsSelected = false
                        })
                        .ToListAsync();
                }
            }

            var model = new SchoolYearClassSectionSetupViewModel
            {
                SchoolYearID = schoolYear.SchoolYearId,
                SchoolYearLabel = schoolYear.YearLabel ?? string.Empty,
                PreviousSchoolYearID = previousSchoolYearID,
                PreviousSchoolYearLabel = previousSchoolYearLabel,
                PreviousClassSections = previousSections
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveClassSections(
            SchoolYearClassSectionSetupViewModel model)
        {
            // Retrieve the target school year
            var schoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.SchoolYearId == model.SchoolYearID);

            if (schoolYear == null)
            {
                return NotFound();
            }

            // Only Setup school years can prepare class sections
            if (schoolYear.Status != SchoolYearStatus.Setup)
            {
                TempData["ErrorMessage"] =
                    "Only school years with Setup status can prepare class sections.";

                return RedirectToAction(nameof(Index));
            }

            // Prevent duplicate creation if sections already exist
            bool hasExistingSections = await _context.ClassSections
                .AnyAsync(cs => cs.SchoolYearID == schoolYear.SchoolYearId);

            if (hasExistingSections)
            {
                TempData["ErrorMessage"] =
                    "Class sections have already been created for this school year.";

                return RedirectToAction(
                    nameof(SetupClassSections),
                    new { id = schoolYear.SchoolYearId });
            }

            // Determine the immediately preceding school year
            string[] years = (schoolYear.YearLabel ?? string.Empty).Split('-');

            if (years.Length != 2 ||
                !int.TryParse(years[0], out int startYear))
            {
                TempData["ErrorMessage"] =
                    "The school year label is invalid.";

                return RedirectToAction(nameof(Index));
            }

            string previousYearLabel = $"{startYear - 1}-{startYear}";

            var previousSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.YearLabel == previousYearLabel);

            // Get only the sections explicitly selected by the admin
            var selectedIDs = model.PreviousClassSections
                .Where(s => s.IsSelected)
                .Select(s => s.ClassSectionID)
                .Distinct()
                .ToList();

            var sourceSections = new List<ClassSection>();

            if (selectedIDs.Any())
            {
                if (previousSchoolYear == null)
                {
                    TempData["ErrorMessage"] =
                        "The previous school year could not be found.";

                    return RedirectToAction(
                        nameof(SetupClassSections),
                        new { id = schoolYear.SchoolYearId });
                }

                sourceSections = await _context.ClassSections
                    .Where(cs =>
                        cs.SchoolYearID == previousSchoolYear.SchoolYearId &&
                        selectedIDs.Contains(cs.ClassSectionID))
                    .ToListAsync();

                // Ensure every selected section belongs to the previous year
                if (sourceSections.Count != selectedIDs.Count)
                {
                    TempData["ErrorMessage"] =
                        "Some selected class sections are invalid.";

                    return RedirectToAction(
                        nameof(SetupClassSections),
                        new { id = schoolYear.SchoolYearId });
                }
            }

            // Create new section records
            using var transaction = await _context.Database
                .BeginTransactionAsync();

            try
            {
                foreach (var source in sourceSections)
                {
                    var newSection = new ClassSection
                    {
                        Department = source.Department,
                        GradeLevel = source.GradeLevel,
                        SectionName = source.SectionName,

                        SchoolYearID = schoolYear.SchoolYearId,

                        // Link to the source section
                        PreviousClassSectionID = source.ClassSectionID,

                        // These are intentionally not copied
                        AdviserID = null
                    };

                    _context.ClassSections.Add(newSection);
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    $"{sourceSections.Count} class section(s) successfully prepared for {schoolYear.YearLabel}.";
            }
            catch
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] =
                    "An error occurred while preparing class sections.";

                return RedirectToAction(
                    nameof(SetupClassSections),
                    new { id = schoolYear.SchoolYearId });
            }

            return RedirectToAction(nameof(Index));
        }


        [HttpGet]
        public async Task<IActionResult> EditSchoolYear(int id)
        {
            var schoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(s => s.SchoolYearId == id);

            if (schoolYear == null)
            {
                return NotFound();
            }

            var years = schoolYear.YearLabel!.Split('-');

            var viewModel = new AddSchoolYearViewModel
            {
                StartYear = int.Parse(years[0]),
                EndYear = int.Parse(years[1]),
                Status = schoolYear.Status
            };

            ViewBag.SchoolYearId = schoolYear.SchoolYearId;

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditSchoolYear(
            int id,
            AddSchoolYearViewModel viewModel)
        {
            if (viewModel.EndYear != viewModel.StartYear + 1)
            {
                ModelState.AddModelError(
                    nameof(viewModel.EndYear),
                    "The end year must be exactly one year after the start year.");
            }

            string yearLabel =
                $"{viewModel.StartYear}-{viewModel.EndYear}";

            if (await _context.SchoolYears
                .AnyAsync(s =>
                    s.YearLabel == yearLabel &&
                    s.SchoolYearId != id))
            {
                ModelState.AddModelError(
                    nameof(viewModel.StartYear),
                    "This school year already exists.");
            }

            if (!ModelState.IsValid)
            {
                ViewBag.SchoolYearId = id;
                return View(viewModel);
            }

            var schoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(s => s.SchoolYearId == id);

            if (schoolYear == null)
            {
                return NotFound();
            }

            schoolYear.YearLabel = yearLabel;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }
    }
}

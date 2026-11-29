
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using CNHSworkloadAndClassSchedulingSystem.Data;
using CNHSworkloadAndClassSchedulingSystem.Models.Domain;
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;
using CNHSworkloadAndClassSchedulingSystem.Models.ViewModels;

namespace CNHSworkloadAndClassSchedulingSystem.Controllers
{
    public class SubjectOfferingController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SubjectOfferingController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: SubjectOffering
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var activeSchoolYear = await _context.SchoolYears
                .AsNoTracking()
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "There is no active school year.";

                return View(new List<SubjectOffering>());
            }

            var offerings = await _context.SubjectOfferings
                .AsNoTracking()
                .Include(so => so.Subject)
                .Include(so => so.ClassSection)
                .Include(so => so.Term)
                .Where(so =>
                    so.Term.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !so.ClassSection.IsArchived)
                .OrderBy(so => so.ClassSection.Department)
                .ThenBy(so => so.ClassSection.GradeLevel)
                .ThenBy(so => so.ClassSection.SectionName)
                .ThenBy(so => so.Term.TermNumber)
                .ThenBy(so => so.Subject.SubjectName)
                .ToListAsync();

            ViewBag.ActiveSchoolYear = activeSchoolYear.YearLabel;

            return View(offerings);
        }

        // GET: SubjectOffering/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var viewModel = new SubjectOfferingViewModel();

            await LoadDropdowns(viewModel);

            return View(viewModel);
        }

        // POST: SubjectOffering/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            SubjectOfferingViewModel viewModel)
        {
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "There is no active school year.";

                return RedirectToAction(nameof(Index));
            }

            if (ModelState.IsValid)
            {
                var classSection = await _context.ClassSections
                    .FirstOrDefaultAsync(cs =>
                        cs.ClassSectionID == viewModel.ClassSectionID &&
                        cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                        !cs.IsArchived);

                var term = await _context.Terms
                    .FirstOrDefaultAsync(t =>
                        t.TermID == viewModel.TermID &&
                        t.SchoolYearID == activeSchoolYear.SchoolYearId);

                var subject = await _context.Subjects
                    .FirstOrDefaultAsync(s =>
                        s.SubjectID == viewModel.SubjectID &&
                        s.IsActive);

                if (classSection == null ||
                    term == null ||
                    subject == null)
                {
                    ModelState.AddModelError("",
                        "The selected section, term, or subject is invalid.");
                }
                else if (classSection.Department != viewModel.Department ||
                         classSection.GradeLevel != viewModel.GradeLevel)
                {
                    ModelState.AddModelError("ClassSectionID",
                        "The selected class section does not match the department and grade level.");
                }
                else if (subject.GradeLevel != viewModel.GradeLevel)
                {
                    ModelState.AddModelError("SubjectID",
                        "The selected subject does not match the selected grade level.");
                }
                else
                {
                    var duplicateExists =
                        await _context.SubjectOfferings.AnyAsync(so =>
                            so.SubjectID == viewModel.SubjectID &&
                            so.ClassSectionID == viewModel.ClassSectionID &&
                            so.TermID == viewModel.TermID);

                    if (duplicateExists)
                    {
                        ModelState.AddModelError("SubjectID",
                            "This subject is already assigned to the selected class section and term.");
                    }
                }

                if (ModelState.IsValid)
                {
                    var offering = new SubjectOffering
                    {
                        SubjectID = viewModel.SubjectID!.Value,
                        ClassSectionID = viewModel.ClassSectionID!.Value,
                        TermID = viewModel.TermID!.Value,
                        RequiredMinutesPerWeek =
                            viewModel.RequiredMinutesPerWeek
                    };

                    _context.SubjectOfferings.Add(offering);

                    await _context.SaveChangesAsync();

                    TempData["SuccessMessage"] =
                        "Subject offering added successfully.";

                    return RedirectToAction(nameof(Index));
                }
            }

            await LoadDropdowns(viewModel);

            return View(viewModel);
        }

        // GET: SubjectOffering/BulkCreate
        [HttpGet]
        public async Task<IActionResult> BulkCreate()
        {
            var viewModel = new BulkSubjectOfferingViewModel();

            await LoadBulkDropdowns(viewModel);

            return View(viewModel);
        }

        // POST: SubjectOffering/BulkCreate

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BulkCreate(
            BulkSubjectOfferingViewModel viewModel)
        {
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "There is no active school year.";

                return RedirectToAction(nameof(Index));
            }

            var selectedSectionIDs = viewModel.SelectedClassSectionIDs
                .Distinct()
                .ToList();

            var selectedSubjects = viewModel.Subjects
                ?? new List<BulkSubjectOfferingItemViewModel>();

            // Check for duplicate subjects in the submitted list.
            var duplicateSubjectIDs = selectedSubjects
                .Where(s => s.SubjectID.HasValue)
                .GroupBy(s => s.SubjectID)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicateSubjectIDs.Any())
            {
                ModelState.AddModelError(
                    "Subjects",
                    "A subject cannot be added more than once.");
            }

            if (ModelState.IsValid)
            {
                var term = await _context.Terms
                    .FirstOrDefaultAsync(t =>
                        t.TermID == viewModel.TermID &&
                        t.SchoolYearID == activeSchoolYear.SchoolYearId);

                var sections = await _context.ClassSections
                    .Where(cs =>
                        selectedSectionIDs.Contains(cs.ClassSectionID) &&
                        cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                        cs.Department == viewModel.Department &&
                        cs.GradeLevel == viewModel.GradeLevel &&
                        !cs.IsArchived)
                    .ToListAsync();

                var subjectIDs = selectedSubjects
                    .Where(s => s.SubjectID.HasValue)
                    .Select(s => s.SubjectID!.Value)
                    .Distinct()
                    .ToList();

                var subjects = await _context.Subjects
                    .Where(s =>
                        subjectIDs.Contains(s.SubjectID) &&
                        s.IsActive &&
                        s.GradeLevel == viewModel.GradeLevel)
                    .ToListAsync();

                if (term == null)
                {
                    ModelState.AddModelError(
                        "TermID",
                        "The selected term is invalid.");
                }

                if (sections.Count != selectedSectionIDs.Count)
                {
                    ModelState.AddModelError(
                        "SelectedClassSectionIDs",
                        "One or more selected class sections are invalid or do not match the selected department and grade level.");
                }

                if (subjects.Count != subjectIDs.Count)
                {
                    ModelState.AddModelError(
                        "Subjects",
                        "One or more selected subjects are invalid, inactive, or do not match the selected grade level.");
                }

                if (ModelState.IsValid)
                {
                    var existingOfferings = await _context.SubjectOfferings
                        .Where(so =>
                            so.TermID == viewModel.TermID &&
                            selectedSectionIDs.Contains(so.ClassSectionID) &&
                            subjectIDs.Contains(so.SubjectID))
                        .Select(so => new
                        {
                            so.SubjectID,
                            so.ClassSectionID
                        })
                        .ToListAsync();

                    var existingPairs = existingOfferings
                        .Select(x => (x.SubjectID, x.ClassSectionID))
                        .ToHashSet();

                    var newOfferings = new List<SubjectOffering>();

                    foreach (var section in sections)
                    {
                        foreach (var subjectItem in selectedSubjects)
                        {
                            if (!subjectItem.SubjectID.HasValue)
                                continue;

                            int subjectID = subjectItem.SubjectID.Value;

                            if (existingPairs.Contains((subjectID, section.ClassSectionID)))
                                continue;

                            newOfferings.Add(new SubjectOffering
                            {
                                SubjectID = subjectID,
                                ClassSectionID = section.ClassSectionID,
                                TermID = viewModel.TermID!.Value,
                                RequiredMinutesPerWeek =
                                    subjectItem.RequiredMinutesPerWeek
                            });
                        }
                    }

                    if (newOfferings.Any())
                    {
                        await using var transaction =
                            await _context.Database.BeginTransactionAsync();

                        try
                        {
                            _context.SubjectOfferings.AddRange(newOfferings);

                            await _context.SaveChangesAsync();

                            await transaction.CommitAsync();
                        }
                        catch
                        {
                            await transaction.RollbackAsync();
                            throw;
                        }
                    }

                    int addedCount = newOfferings.Count;
                    int skippedCount = existingPairs.Count;

                    if (addedCount > 0 && skippedCount > 0)
                    {
                        TempData["SuccessMessage"] =
                            $"{addedCount} subject offering(s) added successfully. " +
                            $"{skippedCount} existing assignment(s) were skipped.";
                    }
                    else if (addedCount > 0)
                    {
                        TempData["SuccessMessage"] =
                            $"{addedCount} subject offering(s) added successfully.";
                    }
                    else
                    {
                        TempData["ErrorMessage"] =
                            "No subject offerings were added because all selected subject and section combinations already exist.";
                    }

                    return RedirectToAction(nameof(Index));
                }
            }

            await LoadBulkDropdowns(viewModel);

            return View(viewModel);
        }


        // GET: SubjectOffering/GetClassSections
        [HttpGet]
        public async Task<IActionResult> GetClassSections(
            Department? department,
            int? gradeLevel)
        {
            var activeSchoolYear = await _context.SchoolYears
                .AsNoTracking()
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null ||
                department == null ||
                gradeLevel == null)
            {
                return Json(new List<object>());
            }

            var sections = await _context.ClassSections
                .AsNoTracking()
                .Where(cs =>
                    cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    cs.Department == department &&
                    cs.GradeLevel == gradeLevel &&
                    !cs.IsArchived)
                .OrderBy(cs => cs.SectionName)
                .Select(cs => new
                {
                    id = cs.ClassSectionID,
                    text = cs.SectionName
                })
                .ToListAsync();

            return Json(sections);
        }
        // GET: SubjectOffering/GetSubjects
        [HttpGet]
        public async Task<IActionResult> GetSubjects(int? gradeLevel)
        {
            if (gradeLevel == null)
            {
                return Json(new List<object>());
            }

            var subjects = await _context.Subjects
                .AsNoTracking()
                .Where(s =>
                    s.IsActive &&
                    s.GradeLevel == gradeLevel)
                .OrderBy(s => s.SubjectName)
                .Select(s => new
                {
                    id = s.SubjectID,
                    text = s.SubjectName
                })
                .ToListAsync();

            return Json(subjects);
        }

        // Loads dropdown options for Bulk Subject Offering.
        private async Task LoadBulkDropdowns(
            BulkSubjectOfferingViewModel viewModel)
        {
            var activeSchoolYear = await _context.SchoolYears
                .AsNoTracking()
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            viewModel.Departments = Enum.GetValues<Department>()
                .Select(d => new SelectListItem
                {
                    Value = d.ToString(),
                    Text = d.ToString()
                })
                .ToList();

            viewModel.GradeLevels = Enumerable.Range(7, 6)
                .Select(g => new SelectListItem
                {
                    Value = g.ToString(),
                    Text = $"Grade {g}"
                })
                .ToList();

            if (activeSchoolYear == null)
            {
                return;
            }

            viewModel.Terms = await _context.Terms
                .AsNoTracking()
                .Where(t =>
                    t.SchoolYearID == activeSchoolYear.SchoolYearId)
                .OrderBy(t => t.TermNumber)
                .Select(t => new SelectListItem
                {
                    Value = t.TermID.ToString(),
                    Text = $"Term {t.TermNumber}"
                })
                .ToListAsync();

            viewModel.ClassSections = await _context.ClassSections
                .AsNoTracking()
                .Where(cs =>
                    cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !cs.IsArchived)
                .OrderBy(cs => cs.Department)
                .ThenBy(cs => cs.GradeLevel)
                .ThenBy(cs => cs.SectionName)
                .Select(cs => new SelectListItem
                {
                    Value = cs.ClassSectionID.ToString(),
                    Text = $"{cs.Department} - Grade {cs.GradeLevel} - {cs.SectionName}"
                })
                .ToListAsync();

            viewModel.AvailableSubjects = await _context.Subjects
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.SubjectName)
                .Select(s => new SelectListItem
                {
                    Value = s.SubjectID.ToString(),
                    Text = s.SubjectName
                })
                .ToListAsync();
        }

        // Loads dropdown options for the Create and Edit views.
        private async Task LoadDropdowns(
            SubjectOfferingViewModel viewModel)
        {
            var activeSchoolYear = await _context.SchoolYears
                .AsNoTracking()
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            viewModel.Departments = Enum.GetValues<Department>()
                .Select(d => new SelectListItem
                {
                    Value = d.ToString(),
                    Text = d.ToString()
                })
                .ToList();

            viewModel.GradeLevels = Enumerable.Range(7, 6)
                .Select(g => new SelectListItem
                {
                    Value = g.ToString(),
                    Text = $"Grade {g}"
                })
                .ToList();

            if (activeSchoolYear == null)
            {
                return;
            }

            viewModel.Terms = await _context.Terms
                .AsNoTracking()
                .Where(t =>
                    t.SchoolYearID == activeSchoolYear.SchoolYearId)
                .OrderBy(t => t.TermNumber)
                .Select(t => new SelectListItem
                {
                    Value = t.TermID.ToString(),
                    Text = $"Term {t.TermNumber}"
                })
                .ToListAsync();

            viewModel.ClassSections = await _context.ClassSections
                .AsNoTracking()
                .Where(cs =>
                    cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !cs.IsArchived)
                .OrderBy(cs => cs.Department)
                .ThenBy(cs => cs.GradeLevel)
                .ThenBy(cs => cs.SectionName)
                .Select(cs => new SelectListItem
                {
                    Value = cs.ClassSectionID.ToString(),
                    Text = $"{cs.Department} - Grade {cs.GradeLevel} - {cs.SectionName}"
                })
                .ToListAsync();

            viewModel.Subjects = await _context.Subjects
                .AsNoTracking()
                .Where(s => s.IsActive)
                .OrderBy(s => s.SubjectName)
                .Select(s => new SelectListItem
                {
                    Value = s.SubjectID.ToString(),
                    Text = s.SubjectName
                })
                .ToListAsync();
        }
    }
}

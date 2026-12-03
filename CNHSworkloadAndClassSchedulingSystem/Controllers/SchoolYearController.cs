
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

        // ==========================================
        // INDEX
        // ==========================================

        public async Task<IActionResult> Index()
        {
            var schoolYears = await _context.SchoolYears
                .OrderByDescending(s => s.SchoolYearId)
                .ToListAsync();

            var blockedIds = new List<int>();

            foreach (var schoolYear in schoolYears)
            {
                if (schoolYear.Status != SchoolYearStatus.Setup)
                    continue;

                if (!TryParseSchoolYear(
                    schoolYear.YearLabel,
                    out int startYear,
                    out int endYear))
                {
                    blockedIds.Add(schoolYear.SchoolYearId);
                    continue;
                }

                // Find the earliest valid school year.
                var allStartYears = schoolYears
                    .Select(sy => GetStartYear(sy.YearLabel))
                    .Where(y => y.HasValue)
                    .Select(y => y!.Value)
                    .ToList();

                int earliestYear = allStartYears.Min();

                // Every preceding school year must exist
                // and be Completed.
                bool sequenceValid = true;

                for (int year = earliestYear; year < startYear; year++)
                {
                    string requiredLabel = $"{year}-{year + 1}";

                    var requiredYear = schoolYears.FirstOrDefault(sy =>
                        sy.YearLabel == requiredLabel);

                    if (requiredYear == null ||
                        requiredYear.Status != SchoolYearStatus.Completed)
                    {
                        sequenceValid = false;
                        break;
                    }
                }

                if (!sequenceValid)
                {
                    blockedIds.Add(schoolYear.SchoolYearId);
                    continue;
                }

                // Only one school year can be Active.
                bool anotherActiveYearExists = schoolYears.Any(sy =>
                    sy.Status == SchoolYearStatus.Active);

                if (anotherActiveYearExists)
                {
                    blockedIds.Add(schoolYear.SchoolYearId);
                }
            }

            ViewBag.ActivationBlockedIds = blockedIds;

            return View(schoolYears);
        }

        // ==========================================
        // HELPER METHODS
        // ==========================================

        private int? GetStartYear(string? yearLabel)
        {
            if (TryParseSchoolYear(
                yearLabel,
                out int startYear,
                out int endYear))
            {
                return startYear;
            }

            return null;
        }

        private bool TryParseSchoolYear(
            string? yearLabel,
            out int startYear,
            out int endYear)
        {
            startYear = 0;
            endYear = 0;

            if (string.IsNullOrWhiteSpace(yearLabel))
                return false;

            string[] years = yearLabel.Split('-');

            if (years.Length != 2)
                return false;

            if (!int.TryParse(years[0], out startYear))
                return false;

            if (!int.TryParse(years[1], out endYear))
                return false;

            return endYear == startYear + 1;
        }

        // ==========================================
        // ADD SCHOOL YEAR
        // ==========================================

        [HttpGet]
        public IActionResult AddSchoolYear()
        {
            // Get all existing school year labels.
            var existingSchoolYears = _context.SchoolYears
                .Select(sy => sy.YearLabel)
                .ToList();

            // Default starting year if no school year exists yet.
            int nextStartYear = DateTime.Now.Year;

            // Extract the starting year from valid school year labels.
            var existingStartYears = existingSchoolYears
                .Select(label =>
                {
                    if (TryParseSchoolYear(
                        label,
                        out int startYear,
                        out int endYear))
                    {
                        return startYear;
                    }

                    return 0;
                })
                .Where(year => year > 0)
                .ToList();

            // Get the year after the latest existing school year.
            if (existingStartYears.Any())
            {
                nextStartYear = existingStartYears.Max() + 1;
            }

            var viewModel = new AddSchoolYearViewModel
            {
                StartYear = nextStartYear,
                EndYear = nextStartYear + 1,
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
                return View(viewModel);

            var schoolYear = new SchoolYear
            {
                YearLabel = yearLabel,
                Status = SchoolYearStatus.Setup
            };

            _context.SchoolYears.Add(schoolYear);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }


        // ==========================================
        // SET UP CLASS SECTIONS
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> SetupClassSections(int id)
        {
            var schoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy => sy.SchoolYearId == id);

            if (schoolYear == null)
                return NotFound();

            if (schoolYear.Status != SchoolYearStatus.Setup)
            {
                TempData["ErrorMessage"] =
                    "Only school years with Setup status can prepare class sections.";

                return RedirectToAction(nameof(Index));
            }

            int? previousSchoolYearID = null;
            string? previousSchoolYearLabel = null;

            var previousSections =
                new List<PreviousClassSectionOptionViewModel>();

            if (TryParseSchoolYear(
                schoolYear.YearLabel,
                out int startYear,
                out int endYear))
            {
                string previousYearLabel =
                    $"{startYear - 1}-{startYear}";

                var previousSchoolYear = await _context.SchoolYears
                    .FirstOrDefaultAsync(sy =>
                        sy.YearLabel == previousYearLabel);

                if (previousSchoolYear != null)
                {
                    previousSchoolYearID =
                        previousSchoolYear.SchoolYearId;

                    previousSchoolYearLabel =
                        previousSchoolYear.YearLabel;

                    previousSections = await _context.ClassSections
                        .Where(cs =>
                            cs.SchoolYearID ==
                            previousSchoolYear.SchoolYearId)
                        .OrderBy(cs => cs.Department)
                        .ThenBy(cs => cs.GradeLevel)
                        .ThenBy(cs => cs.SectionName)
                        .Select(cs =>
                            new PreviousClassSectionOptionViewModel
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
            var schoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.SchoolYearId == model.SchoolYearID);

            if (schoolYear == null)
                return NotFound();

            if (schoolYear.Status != SchoolYearStatus.Setup)
            {
                TempData["ErrorMessage"] =
                    "Only school years with Setup status can prepare class sections.";

                return RedirectToAction(nameof(Index));
            }

            bool hasExistingSections = await _context.ClassSections
                .AnyAsync(cs =>
                    cs.SchoolYearID == schoolYear.SchoolYearId);

            if (hasExistingSections)
            {
                TempData["ErrorMessage"] =
                    "Class sections have already been created for this school year.";

                return RedirectToAction(
                    nameof(SetupClassSections),
                    new { id = schoolYear.SchoolYearId });
            }

            if (!TryParseSchoolYear(
                schoolYear.YearLabel,
                out int startYear,
                out int endYear))
            {
                TempData["ErrorMessage"] =
                    "The school year label is invalid.";

                return RedirectToAction(nameof(Index));
            }

            string previousYearLabel =
                $"{startYear - 1}-{startYear}";

            var previousSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.YearLabel == previousYearLabel);

            var selectedIDs = model.PreviousClassSections?
                .Where(s => s.IsSelected)
                .Select(s => s.ClassSectionID)
                .Distinct()
                .ToList() ?? new List<int>();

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
                        cs.SchoolYearID ==
                        previousSchoolYear.SchoolYearId &&
                        selectedIDs.Contains(cs.ClassSectionID))
                    .ToListAsync();

                if (sourceSections.Count != selectedIDs.Count)
                {
                    TempData["ErrorMessage"] =
                        "Some selected class sections are invalid.";

                    return RedirectToAction(
                        nameof(SetupClassSections),
                        new { id = schoolYear.SchoolYearId });
                }
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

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
                        PreviousClassSectionID = source.ClassSectionID,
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

        // ==========================================
        // EDIT SCHOOL YEAR
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> EditSchoolYear(int id)
        {
            var schoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(s => s.SchoolYearId == id);

            if (schoolYear == null)
                return NotFound();

            if (!TryParseSchoolYear(
                schoolYear.YearLabel,
                out int startYear,
                out int endYear))
            {
                return BadRequest("Invalid school year label.");
            }

            var viewModel = new AddSchoolYearViewModel
            {
                StartYear = startYear,
                EndYear = endYear,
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

            if (await _context.SchoolYears.AnyAsync(s =>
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
                return NotFound();

            schoolYear.YearLabel = yearLabel;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // ACTIVATE SCHOOL YEAR
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActivateSchoolYear(int id)
        {
            var schoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.SchoolYearId == id);

            if (schoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "School year not found.";

                return RedirectToAction(nameof(Index));
            }

            if (schoolYear.Status != SchoolYearStatus.Setup)
            {
                TempData["ErrorMessage"] =
                    "Only school years with Setup status can be activated.";

                return RedirectToAction(nameof(Index));
            }

            if (!TryParseSchoolYear(
                schoolYear.YearLabel,
                out int startYear,
                out int endYear))
            {
                TempData["ErrorMessage"] =
                    "The school year label is invalid.";

                return RedirectToAction(nameof(Index));
            }

            // Get all school years.
            var allSchoolYears = await _context.SchoolYears
                .Where(sy => sy.SchoolYearId != id)
                .ToListAsync();

            // Find the earliest valid school year.
            var validStartYears = allSchoolYears
                .Select(sy => GetStartYear(sy.YearLabel))
                .Where(y => y.HasValue)
                .Select(y => y!.Value)
                .ToList();

            int earliestYear = validStartYears.Any()
                ? Math.Min(startYear, validStartYears.Min())
                : startYear;

            // Every preceding year must exist and be Completed.
            for (int year = earliestYear; year < startYear; year++)
            {
                string requiredLabel = $"{year}-{year + 1}";

                var requiredYear = allSchoolYears
                    .FirstOrDefault(sy =>
                        sy.YearLabel == requiredLabel);

                if (requiredYear == null)
                {
                    TempData["ErrorMessage"] =
                        $"Activation not allowed! The preceding school year " +
                        $"{requiredLabel} must be created first.";

                    return RedirectToAction(nameof(Index));
                }

                if (requiredYear.Status != SchoolYearStatus.Completed)
                {
                    TempData["ErrorMessage"] =
                        $"Activation not allowed! {requiredLabel} " +
                        "must be marked as Completed first.";

                    return RedirectToAction(nameof(Index));
                }
            }

            // Prevent another active school year.
            bool anotherActiveYearExists = allSchoolYears.Any(sy =>
                sy.Status == SchoolYearStatus.Active);

            if (anotherActiveYearExists)
            {
                TempData["ErrorMessage"] =
                    "Another school year is currently Active. Complete it before activating another school year.";

                return RedirectToAction(nameof(Index));
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                bool activeYearExists = await _context.SchoolYears
                    .AnyAsync(sy =>
                        sy.Status == SchoolYearStatus.Active);

                if (activeYearExists)
                {
                    await transaction.RollbackAsync();

                    TempData["ErrorMessage"] =
                        "Another school year is already Active.";

                    return RedirectToAction(nameof(Index));
                }

                schoolYear.Status = SchoolYearStatus.Active;

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    $"{schoolYear.YearLabel} has been activated successfully.";
            }
            catch
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] =
                    "An error occurred while activating the school year.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // COMPLETE SCHOOL YEAR
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteSchoolYear(int id)
        {
            var schoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.SchoolYearId == id);

            if (schoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "School year not found.";

                return RedirectToAction(nameof(Index));
            }

            if (schoolYear.Status != SchoolYearStatus.Active)
            {
                TempData["ErrorMessage"] =
                    "Only an Active school year can be marked as Completed.";

                return RedirectToAction(nameof(Index));
            }

            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                schoolYear.Status = SchoolYearStatus.Completed;

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    $"{schoolYear.YearLabel} has been marked as Completed successfully.";
            }
            catch
            {
                await transaction.RollbackAsync();

                TempData["ErrorMessage"] =
                    "An error occurred while completing the school year.";
            }

            return RedirectToAction(nameof(Index));
        }

        // ==========================================
        // SCHEDULE HISTORY
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> ScheduleHistory()
        {
            var completedSchoolYears = await _context.SchoolYears
                .Where(sy =>
                    sy.Status == SchoolYearStatus.Completed)
                .OrderByDescending(sy => sy.SchoolYearId)
                .ToListAsync();

            return View(completedSchoolYears);
        }

        // ==========================================
        // VIEW SCHEDULE HISTORY
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> ViewScheduleHistory(
            int schoolYearId)
        {
            var schoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.SchoolYearId == schoolYearId &&
                    sy.Status == SchoolYearStatus.Completed);

            if (schoolYear == null)
                return NotFound();

            var terms = await _context.Terms
                .Where(t => t.SchoolYearID == schoolYearId)
                .OrderBy(t => t.TermNumber)
                .Select(t => new
                {
                    t.TermID,
                    t.TermNumber
                })
                .ToListAsync();

            var termIDs = terms
                .Select(t => t.TermID)
                .ToList();

            var sectionAssignments =
                await _context.ClassSectionSchedules
                    .Where(a => termIDs.Contains(a.TermID))
                    .Select(a => new
                    {
                        a.TermID,
                        ClassSectionID =
                            a.ClassSection.ClassSectionID,
                        Department =
                            a.ClassSection.Department,
                        GradeLevel =
                            a.ClassSection.GradeLevel,
                        SectionName =
                            a.ClassSection.SectionName
                    })
                    .ToListAsync();

            var viewModel = new ScheduleHistoryViewModel
            {
                SchoolYearID = schoolYear.SchoolYearId,
                SchoolYearLabel =
                    schoolYear.YearLabel ?? string.Empty,

                Terms = terms.Select(t =>
                    new TermScheduleHistoryViewModel
                    {
                        TermID = t.TermID,
                        TermNumber = t.TermNumber,

                        ClassSections = sectionAssignments
                            .Where(a => a.TermID == t.TermID)
                            .GroupBy(a => a.ClassSectionID)
                            .Select(g => g.First())
                            .Select(a =>
                                new ClassSectionHistoryViewModel
                                {
                                    ClassSectionID =
                                        a.ClassSectionID,
                                    Department =
                                        a.Department.ToString(),
                                    GradeLevel =
                                        a.GradeLevel,
                                    SectionName =
                                        a.SectionName
                                })
                            .OrderBy(s => s.Department)
                            .ThenBy(s => s.GradeLevel)
                            .ThenBy(s => s.SectionName)
                            .ToList()
                    }).ToList()
            };

            return View(viewModel);
        }

        // ==========================================
        // VIEW HISTORICAL TIMETABLE
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> ViewHistoricalTimetable(
            int classSectionId,
            int termId)
        {
            var classSection = await _context.ClassSections
                .Include(cs => cs.SchoolYear)
                .FirstOrDefaultAsync(cs =>
                    cs.ClassSectionID == classSectionId &&
                    cs.SchoolYear.Status ==
                    SchoolYearStatus.Completed);

            if (classSection == null)
                return NotFound("Historical class section not found.");

            var term = await _context.Terms
                .FirstOrDefaultAsync(t =>
                    t.TermID == termId &&
                    t.SchoolYearID == classSection.SchoolYearID);

            if (term == null)
                return NotFound("Historical term not found.");

            var assignment = await _context.ClassSectionSchedules
                .Include(css => css.TimeSchedule)
                    .ThenInclude(ts => ts.TimePeriods)
                .FirstOrDefaultAsync(css =>
                    css.ClassSectionID == classSectionId &&
                    css.TermID == termId);

            if (assignment == null)
            {
                return NotFound(
                    "No time schedule was assigned to this class section for the selected term.");
            }

            var timePeriods = assignment.TimeSchedule.TimePeriods
                .OrderBy(tp => tp.PeriodNumber)
                .ToList();

            var periodIDs = timePeriods
                .Select(tp => tp.TimePeriodId)
                .ToList();

            var schedules = await _context.Schedules
                .Where(s =>
                    s.SubjectOffering.ClassSectionID ==
                        classSectionId &&
                    s.SubjectOffering.TermID == termId &&
                    periodIDs.Contains(s.TimePeriodID))
                .Select(s => new
                {
                    s.TimePeriodID,
                    s.DayOfWeek,
                    SubjectName =
                        s.SubjectOffering.Subject.SubjectName,
                    TeacherName =
                        s.Teacher.FirstName + " " +
                        s.Teacher.LastName
                })
                .ToListAsync();

            var days = new[]
            {
                DayOfWeek.Monday,
                DayOfWeek.Tuesday,
                DayOfWeek.Wednesday,
                DayOfWeek.Thursday,
                DayOfWeek.Friday
            };

            var viewModel = new HistoricalTimetableViewModel
            {
                SchoolYearLabel =
                    classSection.SchoolYear.YearLabel ?? string.Empty,

                TermNumber = term.TermNumber,

                Department =
                    classSection.Department.ToString(),

                GradeLevel = classSection.GradeLevel,
                SectionName = classSection.SectionName,
                SchoolYearID = classSection.SchoolYearID,

                TimeScheduleName =
                    assignment.TimeSchedule.ScheduleName,

                TimeScheduleVersion =
                    assignment.TimeSchedule.VersionNumber,

                Periods = timePeriods.Select(period =>
                    new HistoricalTimetablePeriodViewModel
                    {
                        TimePeriodID = period.TimePeriodId,
                        PeriodNumber = period.PeriodNumber,
                        StartTime = period.StartTime,
                        EndTime = period.EndTime,
                        IsBreak = period.IsBreak,

                        Cells = days.Select(day =>
                            new HistoricalTimetableCellViewModel
                            {
                                Day = day.ToString(),

                                Entries = schedules
                                    .Where(s =>
                                        s.TimePeriodID ==
                                            period.TimePeriodId &&
                                        s.DayOfWeek == day)
                                    .Select(s =>
                                        new HistoricalTimetableEntryViewModel
                                        {
                                            SubjectName =
                                                s.SubjectName,
                                            TeacherName =
                                                s.TeacherName
                                        })
                                    .ToList()
                            })
                            .ToList()
                    })
                    .ToList()
            };

            return View(viewModel);
        }
    }
}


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
        // POST: SchoolYear/ActivateSchoolYear/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActivateSchoolYear(int id)
        {
            var schoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy => sy.SchoolYearId == id);

            if (schoolYear == null)
            {
                TempData["ErrorMessage"] = "School year not found.";
                return RedirectToAction(nameof(Index));
            }

            // Only Setup school years can be activated.
            if (schoolYear.Status != SchoolYearStatus.Setup)
            {
                TempData["ErrorMessage"] =
                    "Only school years with Setup status can be activated.";

                return RedirectToAction(nameof(Index));
            }

            // Prevent activation if another school year is already Active.
            bool anotherActiveYearExists = await _context.SchoolYears
                .AnyAsync(sy => sy.Status == SchoolYearStatus.Active);

            if (anotherActiveYearExists)
            {
                TempData["ErrorMessage"] =
                    "Another school year is currently Active. Complete it before activating another school year.";

                return RedirectToAction(nameof(Index));
            }

            // Validate the school year label.
            string[] years = (schoolYear.YearLabel ?? string.Empty).Split('-');

            if (years.Length != 2 ||
                !int.TryParse(years[0], out int startYear) ||
                !int.TryParse(years[1], out int endYear) ||
                endYear != startYear + 1)
            {
                TempData["ErrorMessage"] =
                    "The school year label is invalid.";

                return RedirectToAction(nameof(Index));
            }

            // Find the immediately preceding school year.
            string previousYearLabel = $"{startYear - 1}-{startYear}";

            var previousSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.YearLabel == previousYearLabel);

            if (previousSchoolYear != null)
            {
                // The previous school year must be Completed.
                if (previousSchoolYear.Status != SchoolYearStatus.Completed)
                {
                    TempData["ErrorMessage"] =
                        $"Cannot activate {schoolYear.YearLabel}. " +
                        $"{previousSchoolYear.YearLabel} must be marked Completed first.";

                    return RedirectToAction(nameof(Index));
                }
            }
            else
            {
                // If an earlier school year exists but the immediately
                // preceding year is missing, do not allow skipping it.
                var earlierSchoolYearExists = await _context.SchoolYears
                    .AnyAsync(sy =>
                        sy.SchoolYearId != schoolYear.SchoolYearId &&
                        sy.YearLabel != null &&
                        sy.YearLabel.CompareTo(previousYearLabel) < 0);

                if (earlierSchoolYearExists)
                {
                    TempData["ErrorMessage"] =
                        $"Cannot activate {schoolYear.YearLabel}. " +
                        $"The preceding school year ({previousYearLabel}) must be created first.";

                    return RedirectToAction(nameof(Index));
                }
            }

            // Activate the selected school year.
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // Recheck inside the transaction.
                bool activeYearExists = await _context.SchoolYears
                    .AnyAsync(sy => sy.Status == SchoolYearStatus.Active);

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
        // POST: SchoolYear/CompleteSchoolYear/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CompleteSchoolYear(int id)
        {
            var schoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy => sy.SchoolYearId == id);

            if (schoolYear == null)
            {
                TempData["ErrorMessage"] = "School year not found.";
                return RedirectToAction(nameof(Index));
            }

            // Only Active school years can be completed.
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
        [HttpGet]
        public async Task<IActionResult> ScheduleHistory()
        {
            var completedSchoolYears = await _context.SchoolYears
                .Where(sy => sy.Status == SchoolYearStatus.Completed)
                .OrderByDescending(sy => sy.SchoolYearId)
                .ToListAsync();

            return View(completedSchoolYears);
        }


        [HttpGet]
        public async Task<IActionResult> ViewScheduleHistory(int schoolYearId)
        {
            // Retrieve the completed school year
            var schoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.SchoolYearId == schoolYearId &&
                    sy.Status == SchoolYearStatus.Completed);

            if (schoolYear == null)
            {
                return NotFound();
            }

            // Retrieve the terms for this school year
            var terms = await _context.Terms
                .Where(t => t.SchoolYearID == schoolYearId)
                .OrderBy(t => t.TermNumber)
                .Select(t => new
                {
                    t.TermID,
                    t.TermNumber
                })
                .ToListAsync();

            // Get the term IDs
            var termIDs = terms
                .Select(t => t.TermID)
                .ToList();

            // Retrieve all class section schedule assignments separately
            var sectionAssignments = await _context.ClassSectionSchedules
                .Where(a => termIDs.Contains(a.TermID))
                .Select(a => new
                {
                    a.TermID,
                    ClassSectionID = a.ClassSection.ClassSectionID,
                    Department = a.ClassSection.Department,
                    GradeLevel = a.ClassSection.GradeLevel,
                    SectionName = a.ClassSection.SectionName
                })
                .ToListAsync();

            // Build the ViewModel in memory
            var viewModel = new ScheduleHistoryViewModel
            {
                SchoolYearID = schoolYear.SchoolYearId,
                SchoolYearLabel = schoolYear.YearLabel ?? string.Empty,

                Terms = terms.Select(t => new TermScheduleHistoryViewModel
                {
                    TermID = t.TermID,
                    TermNumber = t.TermNumber,

                    ClassSections = sectionAssignments
                        .Where(a => a.TermID == t.TermID)
                        .GroupBy(a => a.ClassSectionID)
                        .Select(g => g.First())
                        .Select(a => new ClassSectionHistoryViewModel
                        {
                            ClassSectionID = a.ClassSectionID,
                            Department = a.Department.ToString(),
                            GradeLevel = a.GradeLevel,
                            SectionName = a.SectionName
                        })
                        .OrderBy(s => s.Department)
                        .ThenBy(s => s.GradeLevel)
                        .ThenBy(s => s.SectionName)
                        .ToList()

                }).ToList()
            };

            return View(viewModel);
        }
        [HttpGet]
        public async Task<IActionResult> ViewHistoricalTimetable(
    int classSectionId,
    int termId)
        {
            // 1. Retrieve the class section and verify that it
            // belongs to a Completed school year.
            var classSection = await _context.ClassSections
                .Include(cs => cs.SchoolYear)
                .FirstOrDefaultAsync(cs =>
                    cs.ClassSectionID == classSectionId &&
                    cs.SchoolYear.Status == SchoolYearStatus.Completed);

            if (classSection == null)
                return NotFound("Historical class section not found.");

            // 2. Verify that the selected term belongs to
            // the same school year as the class section.
            var term = await _context.Terms
                .FirstOrDefaultAsync(t =>
                    t.TermID == termId &&
                    t.SchoolYearID == classSection.SchoolYearID);

            if (term == null)
                return NotFound("Historical term not found.");

            // 3. Retrieve the exact time schedule assigned
            // to this class section and term.
            var assignment = await _context.ClassSectionSchedules
                .Include(css => css.TimeSchedule)
                    .ThenInclude(ts => ts.TimePeriods)
                .FirstOrDefaultAsync(css =>
                    css.ClassSectionID == classSectionId &&
                    css.TermID == termId);

            if (assignment == null)
                return NotFound(
                    "No time schedule was assigned to this class section for the selected term.");

            // 4. Retrieve periods from the assigned time schedule version.
            var timePeriods = assignment.TimeSchedule.TimePeriods
                .OrderBy(tp => tp.PeriodNumber)
                .ToList();

            var periodIDs = timePeriods
                .Select(tp => tp.TimePeriodId)
                .ToList();

            // 5. Retrieve historical schedule entries.
            // Do not filter archived teachers or archived sections.
            var schedules = await _context.Schedules
                .Where(s =>
                    s.SubjectOffering.ClassSectionID == classSectionId &&
                    s.SubjectOffering.TermID == termId &&
                    periodIDs.Contains(s.TimePeriodID))
                .Select(s => new
                {
                    s.TimePeriodID,
                    s.DayOfWeek,
                    SubjectName = s.SubjectOffering.Subject.SubjectName,
                    TeacherName = s.Teacher.FirstName + " " + s.Teacher.LastName
                })
                .ToListAsync();

            // 6. Build the historical timetable.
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
                SchoolYearLabel = classSection.SchoolYear.YearLabel ?? string.Empty,
                TermNumber = term.TermNumber,

                Department = classSection.Department.ToString(),
                GradeLevel = classSection.GradeLevel,
                SectionName = classSection.SectionName,
                SchoolYearID = classSection.SchoolYearID,
                TimeScheduleName = assignment.TimeSchedule.ScheduleName,
                TimeScheduleVersion = assignment.TimeSchedule.VersionNumber,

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
                                        s.TimePeriodID == period.TimePeriodId &&
                                        s.DayOfWeek == day)
                                    .Select(s =>
                                        new HistoricalTimetableEntryViewModel
                                        {
                                            SubjectName = s.SubjectName,
                                            TeacherName = s.TeacherName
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

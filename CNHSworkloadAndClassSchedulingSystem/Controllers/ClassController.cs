using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CNHSworkloadAndClassSchedulingSystem.Data;
using CNHSworkloadAndClassSchedulingSystem.Models.Domain;
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;
using CNHSworkloadAndClassSchedulingSystem.Models.ViewModels;

namespace CNHSworkloadAndClassSchedulingSystem.Controllers
{
    public class Class : Controller
    {
        private readonly ApplicationDbContext _context;

        public Class(ApplicationDbContext context)
        {
            _context = context;
        }

        // POPULATE CLASS DROPDOWNS

        private async Task PopulateClassDropdowns(ClassViewModel model)
        {
            // Active School Year
            model.SchoolYears = await _context.SchoolYears
                .Where(sy => sy.Status == SchoolYearStatus.Active)
                .Select(sy => new SelectListItem
                {
                    Value = sy.SchoolYearId.ToString(),
                    Text = sy.YearLabel
                })
                .ToListAsync();
            // School Years
            model.Advisers = await _context.Teachers
                .Where(t => !t.IsArchived &&
                    t.SchoolYearAssignments.Any(a =>
                        a.SchoolYearID == model.SchoolYearID))
                .OrderBy(t => t.LastName)
                .ThenBy(t => t.FirstName)
                .Select(t => new SelectListItem
                {
                    Value = t.TeacherID.ToString(),
                    Text = t.LastName + ", " + t.FirstName
                })
                .ToListAsync();
            // Active Time Schedule Templates
            model.AvailableTimeSchedules = await _context.TimeSchedules
                .Where(ts => !ts.IsArchived)
                .OrderBy(ts => ts.ScheduleName)
                .ThenByDescending(ts => ts.VersionNumber)
                .Select(ts => new SelectListItem
                {
                    Value = ts.TimeScheduleId.ToString(),
                    Text = $"{ts.ScheduleName} - Version {ts.VersionNumber}"
                })
                .ToListAsync();
            // Terms belonging to the selected school year
            model.Terms = await _context.Terms
                .Where(t => t.SchoolYearID == model.SchoolYearID)
                .OrderBy(t => t.TermNumber)
                .Select(t => new SelectListItem
                {
                    Value = t.TermID.ToString(),
                    Text = $"Term {t.TermNumber}"
                })
                .ToListAsync();

            // Departments
            // Use enum names as dropdown values
            model.Departments = Enum.GetValues<Department>()
                .Select(d => new SelectListItem
                {
                    Value = d.ToString(),
                    Text = d.ToString()
                })
                .ToList();

            // Grade Levels
            model.GradeLevels = Enumerable.Range(7, 6)
                .Select(grade => new SelectListItem
                {
                    Value = grade.ToString(),
                    Text = $"Grade {grade}"
                })
                .ToList();

            // Teachers already assigned as JHS advisers
           
            var assignedJhsAdviserIds = await _context.ClassSections
                .Where(cs =>
                    cs.SchoolYearID == model.SchoolYearID &&
                    cs.Department == Department.JHS &&
                    cs.AdviserID.HasValue)
                .Select(cs => cs.AdviserID!.Value)
                .Distinct()
                .ToListAsync();

            // Only teachers with "Class Adviser" ancillary duty
            model.Advisers = await _context.Teachers
                .Where(t =>
                    !t.IsArchived &&
                    t.SchoolYearAssignments.Any(a =>
                        a.SchoolYearID == model.SchoolYearID &&
                        a.AncillaryDuties.Any(d =>
                            d.AncillaryDuty.DutyName == "Class Adviser")))
                .Where(t =>

                    // SHS teachers can always appear
                    t.SchoolYearAssignments.Any(a =>
                        a.SchoolYearID == model.SchoolYearID &&
                        a.Department == Department.SHS)

                    ||

                    // JHS teachers appear only if not yet assigned
                    (
                        t.SchoolYearAssignments.Any(a =>
                            a.SchoolYearID == model.SchoolYearID &&
                            a.Department == Department.JHS)
                        &&
                        !assignedJhsAdviserIds.Contains(t.TeacherID)
                    )
                )
                .OrderBy(t => t.LastName)
                .ThenBy(t => t.FirstName)
                .Select(t => new SelectListItem
                {
                    Value = t.TeacherID.ToString(),
                    Text = $"{t.LastName}, {t.FirstName}"
                })
                .ToListAsync();

        }

        private async Task PopulateAssignTimeScheduleDropdowns(
            AssignClassTimeScheduleViewModel model)
        {
            // School Years
            model.AvailableSchoolYears = await _context.SchoolYears
                .OrderByDescending(sy => sy.YearLabel)
                .Select(sy => new SelectListItem
                {
                    Value = sy.SchoolYearId.ToString(),
                    Text = sy.YearLabel
                })
                .ToListAsync();

            // Active (non-archived) Time Schedule Templates
            model.AvailableTimeSchedules = await _context.TimeSchedules
                .Where(ts => !ts.IsArchived)
                .OrderBy(ts => ts.ScheduleName)
                .ThenByDescending(ts => ts.VersionNumber)
                .Select(ts => new SelectListItem
                {
                    Value = ts.TimeScheduleId.ToString(),
                    Text = $"{ts.ScheduleName} - Version {ts.VersionNumber}"
                })
                .ToListAsync();

            // Available Class Sections based on selected School Year
            // and Department
            model.AvailableClassSections = new List<ClassSectionOptionViewModel>();

            if (model.SchoolYearID.HasValue &&
                model.Department.HasValue)
            {

                // Available Class Sections based on selected School Year
                // and Department
                model.AvailableClassSections =
                    new List<ClassSectionOptionViewModel>();

                if (model.SchoolYearID.HasValue &&
                    model.Department.HasValue)
                {
                    var classSections = await _context.ClassSections
                        .Where(cs =>
                            cs.SchoolYearID == model.SchoolYearID.Value &&
                            cs.Department == model.Department.Value)
                        .Include(cs => cs.ScheduleAssignments)
                            .ThenInclude(css => css.TimeSchedule)
                        .OrderBy(cs => cs.GradeLevel)
                        .ThenBy(cs => cs.SectionName)
                        .ToListAsync();

                    model.AvailableClassSections = classSections
                        .Select(cs => new ClassSectionOptionViewModel
                        {
                            ClassSectionID = cs.ClassSectionID,
                            GradeLevel = cs.GradeLevel,
                            SectionName = cs.SectionName,

                            AssignedTimeScheduleName = string.Join(", ",
                                cs.ScheduleAssignments
                                    .Where(a => a.TimeSchedule != null)
                                    .Select(a =>
                                        $"{a.TimeSchedule.ScheduleName} (V{a.TimeSchedule.VersionNumber})")
                                    .Distinct())
                        })
                        .ToList();
                }
            }
        }


        [HttpGet]
        public async Task<IActionResult> AssignClassTimeSchedule(
            Department? department)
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

            var model = new AssignClassTimeScheduleViewModel
            {
                SchoolYearID = activeSchoolYear.SchoolYearId,
                Department = department
            };

            await PopulateAssignTimeScheduleDropdowns(model);

            return View(model);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignClassTimeSchedule(
            AssignClassTimeScheduleViewModel model)
        {
            // Get the active school year
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "There is no active school year.";

                return RedirectToAction(nameof(Index));
            }

            // Always use the active school year from the database
            model.SchoolYearID = activeSchoolYear.SchoolYearId;

            // Validate department
            if (!model.Department.HasValue)
            {
                ModelState.AddModelError(
                    nameof(model.Department),
                    "Please select a department.");
            }

            // Validate time schedule selection
            var timeSchedule = await _context.TimeSchedules
                .FirstOrDefaultAsync(ts =>
                    ts.TimeScheduleId == model.TimeScheduleId &&
                    !ts.IsArchived);

            if (timeSchedule == null)
            {
                ModelState.AddModelError(
                    nameof(model.TimeScheduleId),
                    "Please select a valid, active time schedule.");
            }

            // Validate selected classes
            if (model.SelectedClassSectionIDs == null ||
                !model.SelectedClassSectionIDs.Any())
            {
                ModelState.AddModelError(
                    nameof(model.SelectedClassSectionIDs),
                    "Please select at least one class section.");
            }

            List<ClassSection> selectedClasses = new();

            if (model.Department.HasValue &&
                model.SelectedClassSectionIDs != null &&
                model.SelectedClassSectionIDs.Any())
            {
                // Remove duplicate IDs
                var selectedIDs = model.SelectedClassSectionIDs
                    .Distinct()
                    .ToList();

                selectedClasses = await _context.ClassSections
                    .Where(cs =>
                        selectedIDs.Contains(cs.ClassSectionID) &&
                        cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                        cs.Department == model.Department.Value)
                    .ToListAsync();

                // Ensure every selected class belongs to the
                // active school year and selected department
                if (selectedClasses.Count != selectedIDs.Count)
                {
                    ModelState.AddModelError(
                        nameof(model.SelectedClassSectionIDs),
                        "One or more selected classes are invalid or do not belong to the selected department and active school year.");
                }
            }

            // Get all terms belonging to the active school year
            var terms = await _context.Terms
                .Where(t => t.SchoolYearID == activeSchoolYear.SchoolYearId)
                .OrderBy(t => t.TermNumber)
                .ToListAsync();

            if (!terms.Any())
            {
                ModelState.AddModelError(
                    "",
                    "No terms have been configured for the active school year.");
            }

            // Stop if validation fails
            if (!ModelState.IsValid)
            {
                await PopulateAssignTimeScheduleDropdowns(model);
                return View(model);
            }

            using var transaction =
                await _context.Database.BeginTransactionAsync();
            try
            {
                int createdCount = 0;
                int updatedCount = 0;

                foreach (var classSection in selectedClasses)
                {
                    foreach (var term in terms)
                    {
                        // Check for an existing assignment
                        var existingAssignment =
                            await _context.ClassSectionSchedules
                                .FirstOrDefaultAsync(css =>
                                    css.ClassSectionID == classSection.ClassSectionID &&
                                    css.TermID == term.TermID);

                        if (existingAssignment != null)
                        {
                            // Update the existing assignment
                            existingAssignment.TimeScheduleId =
                                timeSchedule!.TimeScheduleId;

                            updatedCount++;
                        }
                        else
                        {
                            // Create a new assignment
                            var newAssignment = new ClassSectionSchedule
                            {
                                ClassSectionID = classSection.ClassSectionID,
                                TimeScheduleId = timeSchedule!.TimeScheduleId,
                                TermID = term.TermID
                            };

                            _context.ClassSectionSchedules.Add(newAssignment);

                            createdCount++;
                        }
                    }
                }

                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    $"Time schedule successfully assigned/updated for " +
                    $"{selectedClasses.Count} class section(s) across {terms.Count} term(s).";

                return RedirectToAction(nameof(Index));
            }
            catch
            {
                await transaction.RollbackAsync();

                ModelState.AddModelError(
                    "",
                    "An error occurred while assigning or updating the time schedule. No changes were saved.");

                await PopulateAssignTimeScheduleDropdowns(model);

                return View(model);
            }
        }



        // =========================================
        // GET PREVIOUS CLASS SECTION
        // =========================================

        private async Task<ClassSection?> GetPreviousClassSection(
            ClassViewModel model,
            SchoolYear activeSchoolYear)
        {
            // Extract the starting year
            string[] years = activeSchoolYear.YearLabel!.Split('-');

            if (years.Length != 2 ||
                !int.TryParse(years[0], out int currentStartYear))
            {
                return null;
            }

            // Determine the previous school year
            string previousYearLabel =
                $"{currentStartYear - 1}-{currentStartYear}";

            // Find the previous school year
            var previousSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.YearLabel == previousYearLabel);

            if (previousSchoolYear == null)
                return null;

            // Find the matching previous class section
            return await _context.ClassSections
                .Include(cs => cs.Adviser)
                .FirstOrDefaultAsync(cs =>
                    cs.SchoolYearID == previousSchoolYear.SchoolYearId &&
                    !cs.IsArchived &&
                    cs.Department == model.Department &&
                    cs.GradeLevel == model.GradeLevel &&
                    cs.SectionName == model.SectionName);
                    }

        // =========================================
        // INDEX
        // =========================================

        public async Task<IActionResult> Index()
        {
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "There is no active school year.";

                return View(new List<ClassSection>());
            }


            var classes = await _context.ClassSections
                .Include(cs => cs.Adviser)
                .Include(cs => cs.SchoolYear)
                .Include(cs => cs.ScheduleAssignments)
                    .ThenInclude(css => css.TimeSchedule)
                .Where(cs =>
                    cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !cs.IsArchived)
                .OrderBy(cs => cs.Department)
                .ThenBy(cs => cs.GradeLevel)
                .ThenBy(cs => cs.SectionName)
                .ToListAsync();


            ViewBag.ActiveSchoolYear = activeSchoolYear.YearLabel;

            return View(classes);
        }

        // =========================================
        // GET PREVIOUS ADVISER
        // =========================================

        [HttpGet]
        public async Task<IActionResult> GetPreviousAdviser(
            Department department,
            int gradeLevel,
            string sectionName)
        {
            if (string.IsNullOrWhiteSpace(sectionName))
                return Json(new { found = false });

            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null ||
                string.IsNullOrWhiteSpace(activeSchoolYear.YearLabel))
            {
                return Json(new { found = false });
            }

            string[] years = activeSchoolYear.YearLabel.Split('-');

            if (years.Length != 2 ||
                !int.TryParse(years[0], out int currentStartYear))
            {
                return Json(new { found = false });
            }

            string previousYearLabel =
                $"{currentStartYear - 1}-{currentStartYear}";

            var previousSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.YearLabel == previousYearLabel);

            if (previousSchoolYear == null)
                return Json(new { found = false });

            var previousClass = await _context.ClassSections
                .Include(cs => cs.Adviser)
                .FirstOrDefaultAsync(cs =>
                    cs.SchoolYearID == previousSchoolYear.SchoolYearId &&
                    !cs.IsArchived &&
                    cs.Department == department &&
                    cs.GradeLevel == gradeLevel &&
                    cs.SectionName == sectionName.Trim());

            if (previousClass?.Adviser == null)
                return Json(new { found = false });

            return Json(new
            {
                found = true,
                adviserID = previousClass.AdviserID,
                adviserName =
                    $"{previousClass.Adviser.FirstName} {previousClass.Adviser.LastName}",
                previousSectionID = previousClass.ClassSectionID,
                previousYear = previousSchoolYear.YearLabel
            });
        }

        // =========================================
        // ADD CLASS - GET
        // =========================================

        [HttpGet]
        public async Task<IActionResult> AddClass()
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

            var model = new ClassViewModel
            {
                SchoolYearID = activeSchoolYear.SchoolYearId
            };

            await PopulateClassDropdowns(model);

            return View(model);
        }

        // =========================================
        // ADD CLASS - POST
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddClass(ClassViewModel model)
        {
            // Get the active school year
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "There is no active school year.";

                return RedirectToAction(nameof(Index));
            }

            // Only allow adding classes to the active school year
            model.SchoolYearID = activeSchoolYear.SchoolYearId;

            // Validate department and grade level
            if (model.Department.HasValue)
            {
                string department = model.Department.Value.ToString();

                if (department == "JHS" &&
                    (model.GradeLevel < 7 || model.GradeLevel > 10))
                {
                    ModelState.AddModelError(
                        "GradeLevel",
                        "JHS only allows Grade 7 to Grade 10.");
                }
                else if (department == "SHS" &&
                         (model.GradeLevel < 11 || model.GradeLevel > 12))
                {
                    ModelState.AddModelError(
                        "GradeLevel",
                        "SHS only allows Grade 11 and Grade 12.");
                }
            }

            // Validate adviser
            if (model.AdviserID.HasValue)
            {
                var adviserExists = await _context.Teachers
                    .AnyAsync(t =>
                        t.TeacherID == model.AdviserID.Value &&
                        !t.IsArchived &&
                        t.SchoolYearAssignments.Any(a =>
                            a.SchoolYearID == activeSchoolYear.SchoolYearId));

                if (!adviserExists)
                {
                    ModelState.AddModelError(
                        "AdviserID",
                        "Please select a valid adviser for the active school year.");
                }

                // JHS teachers can only advise one class
                if (model.Department == Department.JHS)
                {
                    bool alreadyAssigned = await _context.ClassSections
                        .AnyAsync(cs =>
                            cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                            cs.Department == Department.JHS &&
                            cs.AdviserID == model.AdviserID.Value);

                    if (alreadyAssigned)
                    {
                        ModelState.AddModelError(
                            "AdviserID",
                            "This teacher is already assigned as adviser to another JHS class.");
                    }
                }
            }

            // Validate optional time schedule
            if (model.TimeScheduleId.HasValue)
            {
                bool timeScheduleExists = await _context.TimeSchedules
                    .AnyAsync(ts =>
                        ts.TimeScheduleId == model.TimeScheduleId.Value &&
                        !ts.IsArchived);

                if (!timeScheduleExists)
                {
                    ModelState.AddModelError(
                        "TimeScheduleId",
                        "Please select a valid active time schedule.");
                }
                else
                {
                    // A schedule can only be assigned if the school year has terms
                    bool hasTerms = await _context.Terms
                        .AnyAsync(t =>
                            t.SchoolYearID == activeSchoolYear.SchoolYearId);

                    if (!hasTerms)
                    {
                        ModelState.AddModelError(
                            "TimeScheduleId",
                            "No terms have been configured for the active school year.");
                    }
                }
            }

            // Check for an existing class section
            ClassSection? existingClassSection = null;

            if (ModelState.IsValid)
            {
                string sectionName = model.SectionName.Trim();

                existingClassSection = await _context.ClassSections
                    .FirstOrDefaultAsync(cs =>
                        cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                        cs.Department == model.Department &&
                        cs.GradeLevel == model.GradeLevel &&
                        cs.SectionName.ToLower() == sectionName.ToLower());

                // Only active sections should trigger a duplicate warning
                if (existingClassSection != null &&
                    !existingClassSection.IsArchived)
                {
                    ModelState.AddModelError(
                        "SectionName",
                        "This section already exists for the selected grade level and department.");
                }
            }

            // If validation fails, reload dropdowns
            if (!ModelState.IsValid)
            {
                await PopulateClassDropdowns(model);
                return View(model);
            }

            // Get previous class section
            var previousClass = await GetPreviousClassSection(
                model,
                activeSchoolYear);

            // Retrieve all terms belonging to the active school year
            var terms = new List<Term>();

            if (model.TimeScheduleId.HasValue)
            {
                terms = await _context.Terms
                    .Where(t =>
                        t.SchoolYearID == activeSchoolYear.SchoolYearId)
                    .OrderBy(t => t.TermNumber)
                    .ToListAsync();
            }

            // Create class and optional schedule assignments in one transaction
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // Reactivate an archived class section if a matching record exists
                ClassSection classSection;

                if (existingClassSection != null &&
                    existingClassSection.IsArchived)
                {
                    classSection = existingClassSection;

                    classSection.IsArchived = false;
                    classSection.AdviserID = model.AdviserID;
                }
                else
                {
                    // Create a new class section
                    classSection = new ClassSection
                    {
                        Department = model.Department.Value,
                        GradeLevel = model.GradeLevel,
                        SectionName = model.SectionName.Trim(),
                        AdviserID = model.AdviserID,
                        SchoolYearID = activeSchoolYear.SchoolYearId,
                        PreviousClassSectionID = previousClass?.ClassSectionID
                    };

                    _context.ClassSections.Add(classSection);
                }

                // Save first to generate ClassSectionID
                await _context.SaveChangesAsync();

                // Assign or update the selected time schedule for every term
                if (model.TimeScheduleId.HasValue)
                {
                    foreach (var term in terms)
                    {
                        var existingAssignment = await _context.ClassSectionSchedules
                            .FirstOrDefaultAsync(css =>
                                css.ClassSectionID == classSection.ClassSectionID &&
                                css.TermID == term.TermID);

                        if (existingAssignment != null)
                        {
                            // Update the existing assignment
                            existingAssignment.TimeScheduleId =
                                model.TimeScheduleId.Value;
                        }
                        else
                        {
                            // Create an assignment if none exists
                            var assignment = new ClassSectionSchedule
                            {
                                ClassSectionID = classSection.ClassSectionID,
                                TimeScheduleId = model.TimeScheduleId.Value,
                                TermID = term.TermID
                            };

                            _context.ClassSectionSchedules.Add(assignment);
                        }
                    }

                    await _context.SaveChangesAsync();
                }

                await transaction.CommitAsync();

                TempData["SuccessMessage"] =
                    model.TimeScheduleId.HasValue
                        ? "Class section successfully added with its time schedule assigned to all terms."
                        : "Class section successfully added.";
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            return RedirectToAction(nameof(Index));
        }

        // =========================================
        // EDIT CLASS - GET
        // =========================================

        [HttpGet]
        public async Task<IActionResult> EditClass(int id)
        {
            // Get the active school year
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "There is no active school year.";

                return RedirectToAction(nameof(Index));
            }

            // Retrieve only the selected class section
            var classSection = await _context.ClassSections
                .FirstOrDefaultAsync(cs =>
                    cs.ClassSectionID == id);

            if (classSection == null)
            {
                return NotFound();
            }

            // Prevent editing classes from previous school years
            if (classSection.SchoolYearID != activeSchoolYear.SchoolYearId)
            {
                TempData["ErrorMessage"] =
                    "Only class sections belonging to the active school year can be edited.";

                return RedirectToAction(nameof(Index));
            }

            // Transfer existing class information to the ViewModel
            var model = new ClassViewModel
            {
                ClassSectionID = classSection.ClassSectionID,
                SchoolYearID = classSection.SchoolYearID,
                Department = classSection.Department,
                GradeLevel = classSection.GradeLevel,
                SectionName = classSection.SectionName,
                AdviserID = classSection.AdviserID
            };

            // Populate dropdowns
            await PopulateClassDropdowns(model);

            return View(model);
        }

        // =========================================
        // EDIT CLASS - POST
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditClass(ClassViewModel model)
        {
            // Get the active school year
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "There is no active school year.";

                return RedirectToAction(nameof(Index));
            }

            // Retrieve only the selected class record
            var classSection = await _context.ClassSections
                .FirstOrDefaultAsync(cs =>
                    cs.ClassSectionID == model.ClassSectionID);

            if (classSection == null)
            {
                return NotFound();
            }

            // Prevent editing historical records
            if (classSection.SchoolYearID != activeSchoolYear.SchoolYearId)
            {
                TempData["ErrorMessage"] =
                    "Only classes belonging to the active school year can be edited.";

                return RedirectToAction(nameof(Index));
            }

            model.SchoolYearID = classSection.SchoolYearID;

            // Validate department and grade level
            if (model.Department.HasValue)
            {
                string department = model.Department.Value.ToString();

                if (department == "JHS" &&
                    (model.GradeLevel < 7 || model.GradeLevel > 10))
                {
                    ModelState.AddModelError(
                        "GradeLevel",
                        "JHS only allows Grade 7 to Grade 10.");
                }
                else if (department == "SHS" &&
                         (model.GradeLevel < 11 || model.GradeLevel > 12))
                {
                    ModelState.AddModelError(
                        "GradeLevel",
                        "SHS only allows Grade 11 and Grade 12.");
                }
            }

            // Validate adviser if one is selected
            if (model.AdviserID.HasValue)
            {
                bool adviserExists = await _context.Teachers
                    .AnyAsync(t =>
                        t.TeacherID == model.AdviserID.Value &&
                        t.SchoolYearAssignments.Any(a =>
                            a.SchoolYearID == classSection.SchoolYearID));

                if (!adviserExists)
                {
                    ModelState.AddModelError(
                        "AdviserID",
                        "The selected adviser is not valid for this school year.");
                }

                // JHS teachers can only advise one JHS class
                if (model.Department == Department.JHS)
                {
                    bool alreadyAssigned = await _context.ClassSections
                        .AnyAsync(cs =>
                            cs.ClassSectionID != model.ClassSectionID &&
                            cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                            cs.Department == Department.JHS &&
                            cs.AdviserID == model.AdviserID.Value);

                    if (alreadyAssigned)
                    {
                        ModelState.AddModelError(
                            "AdviserID",
                            "This teacher is already assigned as adviser to another JHS class.");
                    }
                }
            }
            // Check for duplicate class sections
            if (ModelState.IsValid)
            {
                string sectionName = model.SectionName.Trim();

                bool duplicateExists = await _context.ClassSections
                    .AnyAsync(cs =>
                        cs.ClassSectionID != model.ClassSectionID &&
                        cs.SchoolYearID == classSection.SchoolYearID &&
                        cs.Department == model.Department &&
                        cs.GradeLevel == model.GradeLevel &&
                        cs.SectionName.ToLower() == sectionName.ToLower());

                if (duplicateExists)
                {
                    ModelState.AddModelError(
                        "SectionName",
                        "This class section already exists.");
                }
            }

            // Return the form if validation fails
            if (!ModelState.IsValid)
            {
                await PopulateClassDropdowns(model);
                await PopulateClassDropdowns(model);
                return View(model);
            }

            // Update only the selected class record
            classSection.Department = model.Department.Value;
            classSection.GradeLevel = model.GradeLevel;
            classSection.SectionName = model.SectionName.Trim();
            classSection.AdviserID = model.AdviserID;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Class section successfully updated.";

            return RedirectToAction(nameof(Index));
        }
        // =========================================
        // ARCHIVE CLASS SECTION
        // =========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ArchiveClass(int id)
        {
            // Get the active school year
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "There is no active school year.";

                return RedirectToAction(nameof(Index));
            }

            // Find the selected class section
            var classSection = await _context.ClassSections
                .FirstOrDefaultAsync(cs =>
                    cs.ClassSectionID == id);

            if (classSection == null)
            {
                return NotFound();
            }

            // Only allow archiving sections in the active school year
            if (classSection.SchoolYearID != activeSchoolYear.SchoolYearId)
            {
                TempData["ErrorMessage"] =
                    "Only class sections belonging to the active school year can be archived.";

                return RedirectToAction(nameof(Index));
            }

            // Prevent archiving an already archived section
            if (classSection.IsArchived)
            {
                TempData["ErrorMessage"] =
                    "This class section is already archived.";

                return RedirectToAction(nameof(Index));
            }

            // Archive instead of deleting
            classSection.IsArchived = true;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Class section successfully archived.";

            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RestoreClass(int id)
        {
            var classSection = await _context.ClassSections
                .FirstOrDefaultAsync(cs => cs.ClassSectionID == id);

            if (classSection == null)
            {
                return NotFound();
            }

            if (!classSection.IsArchived)
            {
                TempData["ErrorMessage"] =
                    "This class section is not archived.";

                return RedirectToAction(nameof(ArchivedClassSections));
            }

            // Check if another active record has the same section details
            bool duplicateExists = await _context.ClassSections
                .AnyAsync(cs =>
                    cs.ClassSectionID != id &&
                    cs.SchoolYearID == classSection.SchoolYearID &&
                    cs.Department == classSection.Department &&
                    cs.GradeLevel == classSection.GradeLevel &&
                    cs.SectionName.ToLower() ==
                        classSection.SectionName.ToLower() &&
                    !cs.IsArchived);

            if (duplicateExists)
            {
                TempData["ErrorMessage"] =
                    "Cannot restore this class section because an active section with the same details already exists.";

                return RedirectToAction(nameof(ArchivedClassSections));
            }

            classSection.IsArchived = false;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Class section successfully restored.";

            return RedirectToAction(nameof(ArchivedClassSections));
        }
        // =========================================
        // ARCHIVED CLASS SECTIONS
        // =========================================

        [HttpGet]
        public async Task<IActionResult> ArchivedClassSections()
        {
            var archivedClasses = await _context.ClassSections
                .Include(cs => cs.SchoolYear)
                .Include(cs => cs.Adviser)
                .Where(cs => cs.IsArchived)
                .OrderByDescending(cs => cs.SchoolYear.YearLabel)
                .ThenBy(cs => cs.Department)
                .ThenBy(cs => cs.GradeLevel)
                .ThenBy(cs => cs.SectionName)
                .ToListAsync();

            return View(archivedClasses);
        }
    }
}

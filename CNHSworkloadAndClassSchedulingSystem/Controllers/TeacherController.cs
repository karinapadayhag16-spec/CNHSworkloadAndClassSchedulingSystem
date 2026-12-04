using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CNHSworkloadAndClassSchedulingSystem.Data;
using CNHSworkloadAndClassSchedulingSystem.Models.Domain;
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;
using CNHSworkloadAndClassSchedulingSystem.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;

namespace CNHSworkloadAndClassSchedulingSystem.Controllers
{
    public class TeacherController : Controller
    {
        private readonly ApplicationDbContext _context;
        public TeacherController(ApplicationDbContext context)
        {
            _context = context;
        }
        private void PopulateTeacherDropdowns(TeacherViewModel model)
        {
            model.Departments = Enum.GetValues<Department>()
                .Select(department => new SelectListItem
                {
                    Value = ((int)department).ToString(),
                    Text = department.ToString()
                })
                .ToList();
        }
        private async Task PopulateSubjectAreaCheckboxes(TeacherViewModel model)
        {
            model.AvailableSubjectAreas = await _context.SubjectAreas
                .AsNoTracking()
                .Where(sa => sa.IsActive)
                .OrderBy(sa => sa.SubjectAreaName)
                .Select(sa => new SelectListItem
                {
                    Value = sa.SubjectAreaID.ToString(),
                    Text = sa.SubjectAreaName,
                    Selected = model.SelectedSubjectAreaIDs
                        .Contains(sa.SubjectAreaID)
                })
                .ToListAsync();
        }


        // GET: Teacher
        public async Task<IActionResult> Index(int? termId)
        {
            var pageModel = new TeacherIndexPageViewModel();

            // 1. Get the currently active school year.
            var activeSchoolYear = await _context.SchoolYears
                .AsNoTracking()
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            // 2. Retrieve ALL master Teacher records.
            // Each Teacher record appears only once.
            var teachers = await _context.Teachers
                .AsNoTracking()
                .Include(t => t.SchoolYearAssignments)
                    .ThenInclude(a => a.AncillaryDuties)
                        .ThenInclude(d => d.AncillaryDuty)
                .Include(t => t.SubjectExpertise)
                    .ThenInclude(te => te.SubjectArea)
                .OrderBy(t => t.LastName)
                .ThenBy(t => t.FirstName)
                .ToListAsync();
            var activeSchoolYearID = activeSchoolYear?.SchoolYearId;

            var teacherIDsWithSchedules = await _context.Schedules
                .AsNoTracking()
                .Select(s => s.TeacherID)
                .Distinct()
                .ToListAsync();

            var teacherIDsWithPreviousAssignments = activeSchoolYearID.HasValue
                ? await _context.TeacherSchoolYearAssignments
                    .AsNoTracking()
                    .Where(a => a.SchoolYearID != activeSchoolYearID.Value)
                    .Select(a => a.TeacherID)
                    .Distinct()
                    .ToListAsync()
                : await _context.TeacherSchoolYearAssignments
                    .AsNoTracking()
                    .Select(a => a.TeacherID)
                    .Distinct()
                    .ToListAsync();

            var teacherIDsWithAncillaryDuties = await _context.TeacherAncillaryDuties
                .AsNoTracking()
                .Select(d => d.TeacherAssignment.TeacherID)
                .Distinct()
                .ToListAsync();

            var teacherIDsWhoAreAdvisers = await _context.ClassSections
                .AsNoTracking()
                .Where(cs => cs.AdviserID != null)
                .Select(cs => cs.AdviserID)
                .Distinct()
                .ToListAsync();

            var teacherIDsWhoArePreferredTeachers = await _context.PreferredSubjectTeachers
                .AsNoTracking()
                .Select(p => p.TeacherID)
                .Distinct()
                .ToListAsync();

            // 3. Retrieve terms belonging to the active school year.
            var terms = new List<Term>();

            if (activeSchoolYear != null)
            {
                pageModel.ActiveSchoolYear = activeSchoolYear.YearLabel;

                terms = await _context.Terms
                    .AsNoTracking()
                    .Where(t =>
                        t.SchoolYearID == activeSchoolYear.SchoolYearId)
                    .OrderBy(t => t.TermNumber)
                    .ToListAsync();
            }
            else
            {
                pageModel.ActiveSchoolYear = "No Active School Year";
            }

            pageModel.Terms = terms.Select(t => new SelectListItem
            {
                Value = t.TermID.ToString(),
                Text = $"Term {t.TermNumber}"
            }).ToList();

            // 4. Select the requested term, or default to the first term.
            var selectedTerm = terms.FirstOrDefault(t =>
                t.TermID == termId);

            selectedTerm ??= terms.FirstOrDefault();

            if (selectedTerm != null)
            {
                pageModel.SelectedTermID = selectedTerm.TermID;
            }

            // 5. Retrieve teaching schedules for the active school year
            // and selected term only. Exclude break periods.
            var teachingMinutesByTeacher = new Dictionary<int, int>();

            if (activeSchoolYear != null && selectedTerm != null)
            {
                var schedules = await _context.Schedules
                    .AsNoTracking()
                    .Where(s =>
                        s.SubjectOffering.TermID == selectedTerm.TermID &&
                        !s.TimePeriod.IsBreak)
                    .Select(s => new
                    {
                        s.TeacherID,
                        s.TimePeriod.StartTime,
                        s.TimePeriod.EndTime
                    })
                    .ToListAsync();

                teachingMinutesByTeacher = schedules
                    .GroupBy(s => s.TeacherID)
                    .ToDictionary(
                        group => group.Key,
                        group => group.Sum(s =>
                            (int)(s.EndTime - s.StartTime).TotalMinutes)
                    );
            }

            // 6. Build one row for each master Teacher record.
            pageModel.Teachers = teachers.Select(teacher =>
            {
                
                // Find the teacher's assignment for the active school year.
                var assignment = activeSchoolYear == null
                    ? null
                    : teacher.SchoolYearAssignments
                        .FirstOrDefault(a =>
                            a.SchoolYearID == activeSchoolYear.SchoolYearId);

                // Get permanent subject expertise.
                var expertise = string.Join(", ",
                    teacher.SubjectExpertise
                        .Select(te => te.SubjectArea.SubjectAreaName)
                        .Distinct()
                        .OrderBy(name => name));

                // Retrieve ancillary duties only from the active-year
                // assignment and selected term.
                var assignedDuties = assignment == null || selectedTerm == null
                    ? new List<AssignedAncillaryDutyViewModel>()
                    : assignment.AncillaryDuties
                        .Where(d =>
                            d.TermID == selectedTerm.TermID &&
                            d.IsActive)
                        .Select(d => new AssignedAncillaryDutyViewModel
                        {
                            TeacherAncillaryDutyID = d.TeacherAncillaryDutyID,
                            DutyName = d.AncillaryDuty.DutyName,
                            WeeklyMinutes = d.WeeklyMinutes,
                            CountsTowardWorkload = d.CountsTowardWorkload
                        })
                        .OrderBy(d => d.DutyName)
                        .ToList();

                return new TeacherIndexViewModel
                {
                    TeacherID = teacher.TeacherID,
                    FirstName = teacher.FirstName,
                    LastName = teacher.LastName,

                    Department = assignment?.Department ?? default,

                    DepartmentDisplay = assignment == null
                        ? "Not Assigned"
                        : assignment.Department.ToString(),

                    HasActiveSchoolYearAssignment = assignment != null,

                    Expertise = expertise,

                    ActualTeachingMinutes =
                        teachingMinutesByTeacher.TryGetValue(
                            teacher.TeacherID,
                            out var minutes)
                            ? minutes
                            : 0,

                    AncillaryDutyMinutes = assignedDuties
                        .Where(d => d.CountsTowardWorkload)
                        .Sum(d => d.WeeklyMinutes),

                    AssignedAncillaryDuties = assignedDuties,
                    CanDelete =
                    activeSchoolYearID.HasValue &&
                    teacher.SchoolYearAssignments.Any(
                        a => a.SchoolYearID == activeSchoolYearID.Value) &&
                    !teacherIDsWithPreviousAssignments.Contains(teacher.TeacherID) &&
                    !teacherIDsWithSchedules.Contains(teacher.TeacherID) &&
                    !teacherIDsWithAncillaryDuties.Contains(teacher.TeacherID) &&
                    !teacherIDsWhoAreAdvisers.Contains(teacher.TeacherID) &&
                    !teacherIDsWhoArePreferredTeachers.Contains(teacher.TeacherID),
                };
            }).ToList();

            return View(pageModel);
        }


        [HttpGet]
        public async Task<IActionResult> AddTeacher()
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

            var model = new TeacherViewModel
            {
                SchoolYearID = activeSchoolYear.SchoolYearId
            };

            // Pass the active school year label to the view
            ViewBag.ActiveSchoolYear = activeSchoolYear.YearLabel;

            PopulateTeacherDropdowns(model);
            await PopulateSubjectAreaCheckboxes(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTeacher(TeacherViewModel model)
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

            // Validate the selected department
            if (!model.Department.HasValue ||
                !Enum.IsDefined(typeof(Department), model.Department.Value))
            {
                ModelState.AddModelError(
                    nameof(model.Department),
                    "Please select a valid department.");
            }
            // Validate selected subject areas
            var selectedSubjectAreaIDs = (model.SelectedSubjectAreaIDs ?? new List<int>())
                .Distinct()
                .ToList();

            var selectedSubjectAreas = await _context.SubjectAreas
                .Where(sa => sa.IsActive &&
                             selectedSubjectAreaIDs.Contains(sa.SubjectAreaID))
                .ToListAsync();

            if (selectedSubjectAreas.Count != selectedSubjectAreaIDs.Count)
            {
                ModelState.AddModelError(
                    nameof(model.SelectedSubjectAreaIDs),
                    "One or more selected subject areas are invalid or inactive.");
            }
            if (!ModelState.IsValid)
            {
                model.SchoolYearID = activeSchoolYear.SchoolYearId;

                ViewBag.ActiveSchoolYear = activeSchoolYear.YearLabel;

                PopulateTeacherDropdowns(model);
                await PopulateSubjectAreaCheckboxes(model);
                return View(model);
            }
            // Normalize names by removing extra spaces and ignoring casing.
            string NormalizeName(string value)
            {
                return string.Join(
                    " ",
                    value.Trim().Split(
                        ' ',
                        StringSplitOptions.RemoveEmptyEntries
                    )
                ).ToUpperInvariant();
            }

            var normalizedFirstName = NormalizeName(model.FirstName);
            var normalizedLastName = NormalizeName(model.LastName);

            // Retrieve existing master teacher names.
            var existingTeachers = await _context.Teachers
                .AsNoTracking()
                .Select(t => new
                {
                    t.FirstName,
                    t.LastName
                })
                .ToListAsync();

            // Find possible name matches.
            var possibleDuplicates = existingTeachers
                .Where(t =>
                    NormalizeName(t.FirstName) == normalizedFirstName &&
                    NormalizeName(t.LastName) == normalizedLastName)
                .Select(t => $"{t.FirstName} {t.LastName}")
                .Distinct()
                .ToList();

            // If matches exist, require explicit confirmation.
            if (possibleDuplicates.Any() && !model.ConfirmPossibleDuplicate)
            {
                ViewBag.PossibleDuplicateTeachers = possibleDuplicates;
                ViewBag.ShowDuplicateConfirmation = true;

                model.SchoolYearID = activeSchoolYear.SchoolYearId;
                ViewBag.ActiveSchoolYear = activeSchoolYear.YearLabel;

                PopulateTeacherDropdowns(model);
                await PopulateSubjectAreaCheckboxes(model);

                return View(model);
            }
            // Create the permanent teacher record
            var teacher = new Teacher
            {
                FirstName = model.FirstName.Trim(),
                LastName = model.LastName.Trim(),

                SubjectExpertise = selectedSubjectAreas
                    .Select(sa => new TeacherExpertise
                    {
                        SubjectAreaID = sa.SubjectAreaID
                    })
                    .ToList()
            };

            // Create the teacher's assignment for the active school year
            var assignment = new TeacherSchoolYearAssignment
            {
                Teacher = teacher,
                SchoolYearID = activeSchoolYear.SchoolYearId,
                Department = model.Department.Value
            };

            _context.Teachers.Add(teacher);
            _context.TeacherSchoolYearAssignments.Add(assignment);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Teacher added successfully.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignTeacherToSchoolYear(int id)
        {
            // 1. Get the currently active school year.
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "There is no active school year.";

                return RedirectToAction(nameof(Index));
            }

            // 2. Retrieve the existing master Teacher record.
            var teacher = await _context.Teachers
                .FirstOrDefaultAsync(t => t.TeacherID == id);

            if (teacher == null)
            {
                return NotFound();
            }

            // 3. Prevent duplicate assignment for the active school year.
            var alreadyAssigned = await _context.TeacherSchoolYearAssignments
                .AnyAsync(a =>
                    a.TeacherID == id &&
                    a.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (alreadyAssigned)
            {
                TempData["ErrorMessage"] =
                    "This teacher is already assigned to the active school year.";

                return RedirectToAction(nameof(Index));
            }

            // 4. Retrieve the teacher's most recent previous assignment.
            var previousAssignment = await _context.TeacherSchoolYearAssignments
                .Where(a => a.TeacherID == id)
                .OrderByDescending(a => a.SchoolYearID)
                .FirstOrDefaultAsync();

            if (previousAssignment == null)
            {
                TempData["ErrorMessage"] =
                    "This teacher has no previous department assignment. " +
                    "A department must be assigned manually.";

                return RedirectToAction(nameof(Index));
            }

            // 5. Create a new assignment using the previous department.
            var newAssignment = new TeacherSchoolYearAssignment
            {
                TeacherID = teacher.TeacherID,
                SchoolYearID = activeSchoolYear.SchoolYearId,
                Department = previousAssignment.Department
            };

            _context.TeacherSchoolYearAssignments.Add(newAssignment);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"{teacher.FirstName} {teacher.LastName} successfully assigned " +
                $"to {activeSchoolYear.YearLabel}.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> EditTeacher(int id)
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

            // Find the teacher's assignment for the active school year
            var assignment = await _context.TeacherSchoolYearAssignments
                .Include(a => a.Teacher)
                    .ThenInclude(t => t.SubjectExpertise)
                .FirstOrDefaultAsync(a =>
                    a.TeacherID == id &&
                    a.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (assignment == null)
            {
                return NotFound();
            }

            // Populate the edit form
            var model = new TeacherViewModel
            {
                TeacherID = assignment.Teacher.TeacherID,
                FirstName = assignment.Teacher.FirstName,
                LastName = assignment.Teacher.LastName,
                Department = assignment.Department,
                SchoolYearID = activeSchoolYear.SchoolYearId,
                SelectedSubjectAreaIDs = assignment.Teacher.SubjectExpertise
                    .Select(te => te.SubjectAreaID)
                    .ToList()
            };

            ViewBag.ActiveSchoolYear = activeSchoolYear.YearLabel;
            PopulateTeacherDropdowns(model);
            await PopulateSubjectAreaCheckboxes(model);
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTeacher(TeacherViewModel model)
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

            // Validate the selected department
            if (model.Department == null ||
                !Enum.IsDefined(typeof(Department), model.Department.Value))
            {
                ModelState.AddModelError(
                    nameof(model.Department),
                    "Please select a valid department.");
            }
            // Validate selected subject areas
            var selectedSubjectAreaIDs = (model.SelectedSubjectAreaIDs ?? new List<int>())
                .Distinct()
                .ToList();

            var selectedSubjectAreas = await _context.SubjectAreas
                .Where(sa => sa.IsActive &&
                             selectedSubjectAreaIDs.Contains(sa.SubjectAreaID))
                .ToListAsync();

            if (selectedSubjectAreas.Count != selectedSubjectAreaIDs.Count)
            {
                ModelState.AddModelError(
                    nameof(model.SelectedSubjectAreaIDs),
                    "One or more selected subject areas are invalid or inactive.");
            }
            // Find the teacher's assignment for the active school year
            var assignment = await _context.TeacherSchoolYearAssignments
                .Include(a => a.Teacher)
                    .ThenInclude(t => t.SubjectExpertise)
                .FirstOrDefaultAsync(a =>
                    a.TeacherID == model.TeacherID &&
                    a.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (assignment == null)
            {
                return NotFound();
            }

            // If validation fails, reload the form data
            if (!ModelState.IsValid)
            {
                ViewBag.ActiveSchoolYear = activeSchoolYear.YearLabel;

                PopulateTeacherDropdowns(model);
                await PopulateSubjectAreaCheckboxes(model);

                return View(model);
            }

            // Update permanent teacher information
            assignment.Teacher.FirstName = model.FirstName.Trim();
            assignment.Teacher.LastName = model.LastName.Trim();

            // Update department for the active school year only
            // Update department for the active school year only
            assignment.Department = model.Department.Value;

            // Update subject areas of expertise
            var existingExpertise = assignment.Teacher.SubjectExpertise
                .ToList();

            // Identify expertise records to remove
            var expertiseToRemove = existingExpertise
                .Where(te => !selectedSubjectAreaIDs.Contains(te.SubjectAreaID))
                .ToList();

            _context.TeacherExpertises.RemoveRange(expertiseToRemove);

            // Identify subject areas to add
            var existingSubjectAreaIDs = existingExpertise
                .Select(te => te.SubjectAreaID)
                .ToList();

            var expertiseToAdd = selectedSubjectAreas
                .Where(sa => !existingSubjectAreaIDs.Contains(sa.SubjectAreaID))
                .Select(sa => new TeacherExpertise
                {
                    TeacherID = assignment.Teacher.TeacherID,
                    SubjectAreaID = sa.SubjectAreaID
                })
                .ToList();

            _context.TeacherExpertises.AddRange(expertiseToAdd);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Teacher information updated successfully.";

            return RedirectToAction(nameof(Index));
        }



        [HttpGet]
        public async Task<IActionResult> AssignAncillaryDuties(
            int id, int? termId)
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

            // Find the teacher's assignment for the active school year
            var assignment = await _context.TeacherSchoolYearAssignments
                .Include(a => a.Teacher)
                .FirstOrDefaultAsync(a =>
                    a.TeacherID == id &&
                    a.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (assignment == null)
            {
                return NotFound();
            }

            // Retrieve terms belonging to the active school year
            var terms = await _context.Terms
                .AsNoTracking()
                .Where(t =>
                    t.SchoolYearID == activeSchoolYear.SchoolYearId)
                .OrderBy(t => t.TermNumber)
                .ToListAsync();

            if (!terms.Any())
            {
                TempData["ErrorMessage"] =
                    "There are no terms configured for the active school year.";

                return RedirectToAction(nameof(Index));
            }

            // Use the selected term, or default to the first term
            var selectedTerm = terms.FirstOrDefault(t =>
                t.TermID == termId) ?? terms.First();

            // Get available ancillary duties
            var duties = await _context.AncillaryDuties
                .AsNoTracking()
                .OrderBy(d => d.DutyName)
                .ToListAsync();

            // Retrieve duties already assigned for the selected term
            var assignedDuties = await _context.TeacherAncillaryDuties
                .AsNoTracking()
                .Include(d => d.AncillaryDuty)
                .Where(d =>
                    d.TeacherAssignmentID == assignment.TeacherAssignmentID &&
                    d.TermID == selectedTerm.TermID &&
                    d.IsActive)
                .OrderBy(d => d.AncillaryDuty.DutyName)
                .Select(d => new AssignedAncillaryDutyViewModel
                {
                    TeacherAncillaryDutyID = d.TeacherAncillaryDutyID,
                    DutyName = d.AncillaryDuty.DutyName,
                    WeeklyMinutes = d.WeeklyMinutes,
                    CountsTowardWorkload = d.CountsTowardWorkload
                })
                .ToListAsync();

            // Prepare the assignment form
            var model = new TeacherAncillaryDutyViewModel
            {
                TeacherID = assignment.TeacherID,
                TeacherAssignmentID = assignment.TeacherAssignmentID,

                TeacherName =
                    $"{assignment.Teacher.FirstName} {assignment.Teacher.LastName}",

                SchoolYearLabel = activeSchoolYear.YearLabel ?? string.Empty,

                TermID = selectedTerm.TermID,

                AvailableTerms = terms.Select(t => new SelectListItem
                {
                    Value = t.TermID.ToString(),
                    Text = $"Term {t.TermNumber}",
                    Selected = t.TermID == selectedTerm.TermID
                }).ToList(),

                AvailableDuties = duties.Select(d => new SelectListItem
                {
                    Value = d.AncillaryDutyID.ToString(),
                    Text = d.FixedWeeklyMinutes.HasValue
                        ? $"{d.DutyName} ({d.FixedWeeklyMinutes.Value} min/week - Fixed)"
                        : $"{d.DutyName} (Flexible minutes)"
                }).ToList(),

                AssignedDuties = assignedDuties
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignAncillaryDuties(
            TeacherAncillaryDutyViewModel model)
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

            // Find the teacher's assignment for the active school year
            var assignment = await _context.TeacherSchoolYearAssignments
                .Include(a => a.Teacher)
                .FirstOrDefaultAsync(a =>
                    a.TeacherID == model.TeacherID &&
                    a.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (assignment == null)
            {
                return NotFound();
            }

            // Verify that the selected term belongs to the active school year
            var selectedTerm = await _context.Terms
                .FirstOrDefaultAsync(t =>
                    t.TermID == model.TermID &&
                    t.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (selectedTerm == null)
            {
                ModelState.AddModelError(
                    nameof(model.TermID),
                    "Please select a valid term.");
            }

            // Get the selected ancillary duty
            var duty = await _context.AncillaryDuties
                .FirstOrDefaultAsync(d =>
                    d.AncillaryDutyID == model.AncillaryDutyID);

            if (duty == null)
            {
                ModelState.AddModelError(
                    nameof(model.AncillaryDutyID),
                    "Please select a valid ancillary duty.");
            }

            // Check for duplicate assignment within the selected term
            if (duty != null && selectedTerm != null)
            {
                var alreadyAssigned = await _context.TeacherAncillaryDuties
                    .AnyAsync(a =>
                        a.TeacherAssignmentID == assignment.TeacherAssignmentID &&
                        a.TermID == selectedTerm.TermID &&
                        a.AncillaryDutyID == duty.AncillaryDutyID &&
                        a.IsActive);

                if (alreadyAssigned)
                {
                    ModelState.AddModelError(
                        nameof(model.AncillaryDutyID),
                        "This ancillary duty is already assigned to this teacher for the selected term.");
                }
            }

            // Validate flexible weekly minutes
            if (duty != null &&
                !duty.FixedWeeklyMinutes.HasValue &&
                (model.WeeklyMinutes < 0 || model.WeeklyMinutes > 1800))
            {
                ModelState.AddModelError(
                    nameof(model.WeeklyMinutes),
                    "Weekly minutes must be between 0 and 1800.");
            }

            // If validation fails, reload the form data
            if (!ModelState.IsValid)
            {
                model.TeacherAssignmentID = assignment.TeacherAssignmentID;

                model.TeacherName =
                    $"{assignment.Teacher.FirstName} {assignment.Teacher.LastName}";

                model.SchoolYearLabel =
                    activeSchoolYear.YearLabel ?? string.Empty;

                var terms = await _context.Terms
                    .AsNoTracking()
                    .Where(t =>
                        t.SchoolYearID == activeSchoolYear.SchoolYearId)
                    .OrderBy(t => t.TermNumber)
                    .ToListAsync();

                model.AvailableTerms = terms.Select(t => new SelectListItem
                {
                    Value = t.TermID.ToString(),
                    Text = $"Term {t.TermNumber}",
                    Selected = t.TermID == model.TermID
                }).ToList();

                var duties = await _context.AncillaryDuties
                    .AsNoTracking()
                    .OrderBy(d => d.DutyName)
                    .ToListAsync();

                model.AvailableDuties = duties.Select(d => new SelectListItem
                {
                    Value = d.AncillaryDutyID.ToString(),
                    Text = d.FixedWeeklyMinutes.HasValue
                        ? $"{d.DutyName} ({d.FixedWeeklyMinutes.Value} min/week - Fixed)"
                        : $"{d.DutyName} (Flexible minutes)"
                }).ToList();

                var assignedDuties = await _context.TeacherAncillaryDuties
                    .AsNoTracking()
                    .Include(d => d.AncillaryDuty)
                    .Where(d =>
                        d.TeacherAssignmentID == assignment.TeacherAssignmentID &&
                        d.TermID == model.TermID)
                    .OrderBy(d => d.AncillaryDuty.DutyName)
                    .Select(d => new AssignedAncillaryDutyViewModel
                    {
                        TeacherAncillaryDutyID = d.TeacherAncillaryDutyID,
                        DutyName = d.AncillaryDuty.DutyName,
                        WeeklyMinutes = d.WeeklyMinutes,
                        CountsTowardWorkload = d.CountsTowardWorkload
                    })
                    .ToListAsync();

                model.AssignedDuties = assignedDuties;

                return View(model);
            }

            // Determine the actual weekly minutes
            // Fixed duties use the catalog value
            // Flexible duties use the value entered by the user
            int assignedMinutes = duty!.FixedWeeklyMinutes
                ?? model.WeeklyMinutes;

            // Create the teacher ancillary duty assignment
            var teacherDuty = new TeacherAncillaryDuty
            {
                TeacherAssignmentID = assignment.TeacherAssignmentID,
                TermID = selectedTerm!.TermID,
                AncillaryDutyID = duty.AncillaryDutyID,
                WeeklyMinutes = assignedMinutes,

                // Save the catalog rule as a historical snapshot
                CountsTowardWorkload = duty.CountsTowardWorkload
            };

            _context.TeacherAncillaryDuties.Add(teacherDuty);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Ancillary duty assigned successfully.";

            return RedirectToAction(
                nameof(AssignAncillaryDuties),
                new
                {
                    id = assignment.TeacherID,
                    termId = selectedTerm.TermID
                });
        }

        [HttpGet]
        public async Task<IActionResult> EditAncillaryDuty(int id)
        {
            var assignedDuty = await _context.TeacherAncillaryDuties
                .Include(d => d.TeacherAssignment)
                    .ThenInclude(a => a.Teacher)
                .Include(d => d.AncillaryDuty)
                .FirstOrDefaultAsync(d =>
                    d.TeacherAncillaryDutyID == id);

            if (assignedDuty == null)
            {
                return NotFound();
            }

            var model = new EditTeacherAncillaryDutyViewModel
            {
                TeacherAncillaryDutyID = assignedDuty.TeacherAncillaryDutyID,

                TeacherID = assignedDuty.TeacherAssignment.TeacherID,

                TermID = assignedDuty.TermID,

                TeacherName =
                    $"{assignedDuty.TeacherAssignment.Teacher.FirstName} " +
                    $"{assignedDuty.TeacherAssignment.Teacher.LastName}",

                DutyName = assignedDuty.AncillaryDuty.DutyName,

                WeeklyMinutes = assignedDuty.WeeklyMinutes,

                IsFixed = assignedDuty.AncillaryDuty.FixedWeeklyMinutes.HasValue,

                FixedWeeklyMinutes =
                    assignedDuty.AncillaryDuty.FixedWeeklyMinutes,

                CountsTowardWorkload = assignedDuty.CountsTowardWorkload
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAncillaryDuty(
            EditTeacherAncillaryDutyViewModel model)
        {
            var assignedDuty = await _context.TeacherAncillaryDuties
                .Include(d => d.TeacherAssignment)
                .Include(d => d.AncillaryDuty)
                .FirstOrDefaultAsync(d =>
                    d.TeacherAncillaryDutyID == model.TeacherAncillaryDutyID);

            if (assignedDuty == null)
            {
                return NotFound();
            }

            // Validate that the submitted teacher and term
            // match the existing assignment.
            if (assignedDuty.TeacherAssignment.TeacherID != model.TeacherID ||
                assignedDuty.TermID != model.TermID)
            {
                return BadRequest();
            }

            // Fixed duties cannot have their minutes changed.
            if (!assignedDuty.AncillaryDuty.FixedWeeklyMinutes.HasValue)
            {
                if (!ModelState.IsValid)
                {
                    model.TeacherName = await _context.Teachers
                        .Where(t => t.TeacherID == model.TeacherID)
                        .Select(t => t.FirstName + " " + t.LastName)
                        .FirstOrDefaultAsync() ?? string.Empty;

                    model.DutyName = assignedDuty.AncillaryDuty.DutyName;

                    model.IsFixed = false;

                    return View(model);
                }

                assignedDuty.WeeklyMinutes = model.WeeklyMinutes;
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Ancillary duty updated successfully.";

            return RedirectToAction(
                nameof(AssignAncillaryDuties),
                new
                {
                    id = model.TeacherID,
                    termId = model.TermID
                });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveAncillaryDuty(int id)
        {
            var assignedDuty = await _context.TeacherAncillaryDuties
                .Include(d => d.TeacherAssignment)
                .Include(d => d.AncillaryDuty)
                .FirstOrDefaultAsync(d =>
                    d.TeacherAncillaryDutyID == id &&
                    d.IsActive);

            if (assignedDuty == null)
            {
                return NotFound();
            }

            // Mark the assignment as inactive.
            // The database record is preserved for historical reference.
            assignedDuty.IsActive = false;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"{assignedDuty.AncillaryDuty.DutyName} removed successfully.";

            return RedirectToAction(
                nameof(AssignAncillaryDuties),
                new
                {
                    id = assignedDuty.TeacherAssignment.TeacherID,
                    termId = assignedDuty.TermID
                });
        }
        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteTeacher(int id)
        {
            // Get the active school year.
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "There is no active school year.";

                return RedirectToAction(nameof(Index));
            }

            // Find the master teacher and all school-year assignments.
            var teacher = await _context.Teachers
                .Include(t => t.SchoolYearAssignments)
                .FirstOrDefaultAsync(t => t.TeacherID == id);

            if (teacher == null)
            {
                return NotFound();
            }

            // Teacher must have an assignment in the active school year.
            bool hasActiveYearAssignment = teacher.SchoolYearAssignments
                .Any(a => a.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (!hasActiveYearAssignment)
            {
                TempData["ErrorMessage"] =
                    "Only teachers assigned to the active school year can be deleted.";

                return RedirectToAction(nameof(Index));
            }

            // Protect teachers with assignments in other school years.
            bool hasOtherSchoolYearAssignments = teacher.SchoolYearAssignments
                .Any(a => a.SchoolYearID != activeSchoolYear.SchoolYearId);

            if (hasOtherSchoolYearAssignments)
            {
                TempData["ErrorMessage"] =
                    "This teacher has records in another school year and cannot be deleted.";

                return RedirectToAction(nameof(Index));
            }

            // Protect teachers with schedules.
            bool hasSchedules = await _context.Schedules
                .AnyAsync(s => s.TeacherID == id);

            // Protect teachers with ancillary duty records, including inactive ones.
            bool hasAncillaryDuties = await _context.TeacherAncillaryDuties
                .AnyAsync(d => d.TeacherAssignment.TeacherID == id);

            // Protect teachers assigned as class advisers.
            bool isAdviser = await _context.ClassSections
                .AnyAsync(cs => cs.AdviserID == id);

            // Protect teachers referenced as preferred subject teachers.
            bool isPreferredTeacher = await _context.PreferredSubjectTeachers
                .AnyAsync(p => p.TeacherID == id);

            if (hasSchedules || hasAncillaryDuties ||
                isAdviser || isPreferredTeacher)
            {
                TempData["ErrorMessage"] =
                    "This teacher has existing records or assignments and cannot be deleted.";

                return RedirectToAction(nameof(Index));
            }

            // Remove the teacher's empty active-year assignment first.
            _context.TeacherSchoolYearAssignments.RemoveRange(
                teacher.SchoolYearAssignments);

            // Remove the master teacher record.
            _context.Teachers.Remove(teacher);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                $"{teacher.FirstName} {teacher.LastName} was deleted successfully.";

            return RedirectToAction(nameof(Index));
        }
    }
}
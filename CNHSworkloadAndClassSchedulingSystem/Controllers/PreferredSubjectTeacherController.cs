
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc.Rendering;
using CNHSworkloadAndClassSchedulingSystem.Data;
using CNHSworkloadAndClassSchedulingSystem.Models.Domain;
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;
using CNHSworkloadAndClassSchedulingSystem.Models.ViewModels;

namespace CNHSworkloadAndClassSchedulingSystem.Controllers
{
    public class PreferredSubjectTeacherController : Controller
    {
        private readonly ApplicationDbContext _context;

        public PreferredSubjectTeacherController(
            ApplicationDbContext context)
        {
            _context = context;
        }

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

                return View(new List<PreferredSubjectTeacher>());
            }

            var assignments = await _context.PreferredSubjectTeachers
                .AsNoTracking()
                .Include(p => p.Subject)
                .Include(p => p.Teacher)
                .Include(p => p.SchoolYear)
                .Where(p => p.SchoolYearID == activeSchoolYear.SchoolYearId
                         && p.IsActive)
                .OrderBy(p => p.Department)
                .ThenBy(p => p.GradeLevel)
                .ThenBy(p => p.Subject.SubjectName)
                .ToListAsync();

            ViewBag.ActiveSchoolYear = activeSchoolYear.YearLabel;

            return View(assignments);
        }

        // GET: SubjectOffering/ByClassSection/5
        [HttpGet]
        public async Task<IActionResult> ByClassSection(int id)
        {
            var activeSchoolYear = await _context.SchoolYears
                .AsNoTracking()
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "There is no active school year.";

                return RedirectToAction(nameof(Index));
            }

            var classSection = await _context.ClassSections
                .AsNoTracking()
                .FirstOrDefaultAsync(cs =>
                    cs.ClassSectionID == id &&
                    cs.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (classSection == null)
            {
                return NotFound();
            }

            var offerings = await _context.SubjectOfferings
                .AsNoTracking()
                .Include(so => so.Subject)
                .Include(so => so.Term)
                .Where(so =>
                    so.ClassSectionID == id &&
                    so.Term.SchoolYearID == activeSchoolYear.SchoolYearId)
                .OrderBy(so => so.Term.TermNumber)
                .ThenBy(so => so.Subject.SubjectName)
                .ToListAsync();

            ViewBag.ClassSection = classSection;
            ViewBag.ActiveSchoolYear = activeSchoolYear.YearLabel;

            return View(offerings);
        }

        [HttpGet]
        public async Task<IActionResult> Inactive()
        {
            var activeSchoolYear = await _context.SchoolYears
                .AsNoTracking()
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "There is no active school year.";

                return View(new List<PreferredSubjectTeacher>());
            }

            var inactiveAssignments = await _context.PreferredSubjectTeachers
                .AsNoTracking()
                .Include(p => p.Subject)
                .Include(p => p.Teacher)
                .Include(p => p.SchoolYear)
                .Where(p =>
                    p.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !p.IsActive)
                .OrderBy(p => p.Department)
                .ThenBy(p => p.GradeLevel)
                .ThenBy(p => p.Subject.SubjectName)
                .ToListAsync();

            ViewBag.ActiveSchoolYear = activeSchoolYear.YearLabel;

            return View(inactiveAssignments);
        }
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var activeSchoolYear = await _context.SchoolYears
                .AsNoTracking()
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                TempData["ErrorMessage"] =
                    "There is no active school year.";

                return RedirectToAction(nameof(Index));
            }

            var model = new PreferredSubjectTeacherViewModel
            {
                SchoolYearID = activeSchoolYear.SchoolYearId,

                AvailableSchoolYears = new List<SelectListItem>
        {
            new SelectListItem
            {
                Value = activeSchoolYear.SchoolYearId.ToString(),
                Text = activeSchoolYear.YearLabel
            }
        },

                AvailableSubjects = new List<SelectListItem>(),

                AvailableTeachers = await _context.TeacherSchoolYearAssignments
                    .AsNoTracking()
                    .Where(a =>
                        a.SchoolYearID == activeSchoolYear.SchoolYearId &&
                        !a.Teacher.IsArchived)
                    .OrderBy(a => a.Teacher.LastName)
                    .ThenBy(a => a.Teacher.FirstName)
                    .Select(a => new SelectListItem
                    {
                        Value = a.TeacherID.ToString(),
                        Text = a.Teacher.FirstName + " " + a.Teacher.LastName
                    })
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            PreferredSubjectTeacherViewModel model)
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

            // Always use the actual active school year.
            model.SchoolYearID = activeSchoolYear.SchoolYearId;

            // Validate department and grade-level combination.
            if (model.Department.HasValue && model.GradeLevel.HasValue)
            {
                bool validCombination =
                    (model.Department == Department.JHS &&
                     model.GradeLevel >= 7 && model.GradeLevel <= 10) ||
                    (model.Department == Department.SHS &&
                     model.GradeLevel >= 11 && model.GradeLevel <= 12);

                if (!validCombination)
                {
                    ModelState.AddModelError(
                        nameof(model.GradeLevel),
                        "The selected grade level does not belong to the selected department.");
                }
            }

            // Validate selected subject.
            var subject = model.SubjectID.HasValue
                ? await _context.Subjects.FirstOrDefaultAsync(s =>
                    s.SubjectID == model.SubjectID.Value &&
                    s.IsActive &&
                    s.GradeLevel == model.GradeLevel)
                : null;

            if (subject == null)
            {
                ModelState.AddModelError(
                    nameof(model.SubjectID),
                    "Please select a valid active subject for the selected grade level.");
            }

            // Validate preferred teacher's school-year assignment.
            var teacherAssignment = model.TeacherID.HasValue
                ? await _context.TeacherSchoolYearAssignments
                    .Include(a => a.Teacher)
                    .FirstOrDefaultAsync(a =>
                        a.TeacherID == model.TeacherID.Value &&
                        a.SchoolYearID == activeSchoolYear.SchoolYearId &&
                        !a.Teacher.IsArchived)
                : null;

            if (teacherAssignment == null)
            {
                ModelState.AddModelError(
                    nameof(model.TeacherID),
                    "Please select an active teacher assigned to the current school year.");
            }

            // Check for an existing preferred teacher assignment.
            if (model.Department.HasValue &&
                model.GradeLevel.HasValue &&
                model.SubjectID.HasValue)
            {
                bool duplicateExists =
                    await _context.PreferredSubjectTeachers.AnyAsync(p =>
                        p.SchoolYearID == activeSchoolYear.SchoolYearId &&
                        p.Department == model.Department.Value &&
                        p.GradeLevel == model.GradeLevel.Value &&
                        p.SubjectID == model.SubjectID.Value &&
                        p.IsActive);

                if (duplicateExists)
                {
                    ModelState.AddModelError(
                        nameof(model.SubjectID),
                        "A preferred teacher has already been assigned to this subject, department, and grade level.");
                }
            }

            if (!ModelState.IsValid)
            {
                model.AvailableSchoolYears = new List<SelectListItem>
        {
            new SelectListItem
            {
                Value = activeSchoolYear.SchoolYearId.ToString(),
                Text = activeSchoolYear.YearLabel
            }
        };

                model.AvailableTeachers = await _context.TeacherSchoolYearAssignments
                    .AsNoTracking()
                    .Where(a =>
                        a.SchoolYearID == activeSchoolYear.SchoolYearId &&
                        !a.Teacher.IsArchived)
                    .OrderBy(a => a.Teacher.LastName)
                    .ThenBy(a => a.Teacher.FirstName)
                    .Select(a => new SelectListItem
                    {
                        Value = a.TeacherID.ToString(),
                        Text = a.Teacher.FirstName + " " + a.Teacher.LastName,
                        Selected = a.TeacherID == model.TeacherID
                    })
                    .ToListAsync();

                if (model.GradeLevel.HasValue)
                {
                    model.AvailableSubjects = await _context.Subjects
                        .AsNoTracking()
                        .Where(s =>
                            s.GradeLevel == model.GradeLevel.Value &&
                            s.IsActive)
                        .OrderBy(s => s.SubjectName)
                        .Select(s => new SelectListItem
                        {
                            Value = s.SubjectID.ToString(),
                            Text = s.SubjectName,
                            Selected = s.SubjectID == model.SubjectID
                        })
                        .ToListAsync();
                }

                ViewBag.ActiveSchoolYear = activeSchoolYear.YearLabel;

                return View(model);
            }

            var preferredTeacher = new PreferredSubjectTeacher
            {
                SchoolYearID = activeSchoolYear.SchoolYearId,
                Department = model.Department!.Value,
                GradeLevel = model.GradeLevel!.Value,
                SubjectID = model.SubjectID!.Value,
                TeacherID = model.TeacherID!.Value
            };

            _context.PreferredSubjectTeachers.Add(preferredTeacher);

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Preferred teacher assigned successfully.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var preferredTeacher = await _context.PreferredSubjectTeachers
                .Include(p => p.SchoolYear)
                .FirstOrDefaultAsync(p =>
                    p.PreferredSubjectTeacherID == id);

            if (preferredTeacher == null)
            {
                return NotFound();
            }

            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null ||
                preferredTeacher.SchoolYearID != activeSchoolYear.SchoolYearId)
            {
                TempData["ErrorMessage"] =
                    "Only preferred teacher assignments for the active school year can be edited.";

                return RedirectToAction(nameof(Index));
            }

            var model = new PreferredSubjectTeacherViewModel
            {
                PreferredSubjectTeacherID =
                    preferredTeacher.PreferredSubjectTeacherID,

                SchoolYearID = preferredTeacher.SchoolYearID,
                Department = preferredTeacher.Department,
                GradeLevel = preferredTeacher.GradeLevel,
                SubjectID = preferredTeacher.SubjectID,
                TeacherID = preferredTeacher.TeacherID,

                AvailableSchoolYears = new List<SelectListItem>
        {
            new SelectListItem
            {
                Value = activeSchoolYear.SchoolYearId.ToString(),
                Text = activeSchoolYear.YearLabel
            }
        },

                AvailableSubjects = await _context.Subjects
                    .AsNoTracking()
                    .Where(s =>
                        s.GradeLevel == preferredTeacher.GradeLevel &&
                        s.IsActive)
                    .OrderBy(s => s.SubjectName)
                    .Select(s => new SelectListItem
                    {
                        Value = s.SubjectID.ToString(),
                        Text = s.SubjectName,
                        Selected = s.SubjectID == preferredTeacher.SubjectID
                    })
                    .ToListAsync(),

                AvailableTeachers = await _context.TeacherSchoolYearAssignments
                    .AsNoTracking()
                    .Where(a =>
                        a.SchoolYearID == activeSchoolYear.SchoolYearId &&
                        !a.Teacher.IsArchived)
                    .OrderBy(a => a.Teacher.LastName)
                    .ThenBy(a => a.Teacher.FirstName)
                    .Select(a => new SelectListItem
                    {
                        Value = a.TeacherID.ToString(),
                        Text = a.Teacher.FirstName + " " + a.Teacher.LastName,
                        Selected = a.TeacherID == preferredTeacher.TeacherID
                    })
                    .ToListAsync()
            };

            ViewBag.ActiveSchoolYear = activeSchoolYear.YearLabel;

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            PreferredSubjectTeacherViewModel model)
        {
            var preferredTeacher = await _context.PreferredSubjectTeachers
                .FirstOrDefaultAsync(p =>
                    p.PreferredSubjectTeacherID ==
                    model.PreferredSubjectTeacherID);

            if (preferredTeacher == null)
            {
                return NotFound();
            }

            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null ||
                preferredTeacher.SchoolYearID != activeSchoolYear.SchoolYearId)
            {
                TempData["ErrorMessage"] =
                    "Only preferred teacher assignments for the active school year can be edited.";

                return RedirectToAction(nameof(Index));
            }

            model.SchoolYearID = activeSchoolYear.SchoolYearId;

            // Validate department and grade-level combination.
            if (model.Department.HasValue &&
                model.GradeLevel.HasValue)
            {
                bool validCombination =
                    (model.Department == Department.JHS &&
                     model.GradeLevel >= 7 && model.GradeLevel <= 10) ||
                    (model.Department == Department.SHS &&
                     model.GradeLevel >= 11 && model.GradeLevel <= 12);

                if (!validCombination)
                {
                    ModelState.AddModelError(
                        nameof(model.GradeLevel),
                        "The selected grade level does not belong to the selected department.");
                }
            }

            // Validate the selected subject.
            var subject = model.SubjectID.HasValue
                ? await _context.Subjects.FirstOrDefaultAsync(s =>
                    s.SubjectID == model.SubjectID.Value &&
                    s.GradeLevel == model.GradeLevel &&
                    (s.IsActive ||
                     s.SubjectID == preferredTeacher.SubjectID))
                : null;

            if (subject == null)
            {
                ModelState.AddModelError(
                    nameof(model.SubjectID),
                    "Please select a valid subject for the selected grade level.");
            }

            // Validate the preferred teacher.
            var teacherAssignment = model.TeacherID.HasValue
                ? await _context.TeacherSchoolYearAssignments
                    .Include(a => a.Teacher)
                    .FirstOrDefaultAsync(a =>
                        a.TeacherID == model.TeacherID.Value &&
                        a.SchoolYearID == activeSchoolYear.SchoolYearId &&
                        !a.Teacher.IsArchived)
                : null;

            if (teacherAssignment == null)
            {
                ModelState.AddModelError(
                    nameof(model.TeacherID),
                    "Please select an active teacher assigned to the current school year.");
            }

            // Prevent duplicate combinations, excluding this record.
            if (model.Department.HasValue &&
                model.GradeLevel.HasValue &&
                model.SubjectID.HasValue)
            {
                bool duplicateExists =
                    await _context.PreferredSubjectTeachers.AnyAsync(p =>
                        p.PreferredSubjectTeacherID !=
                            model.PreferredSubjectTeacherID &&
                        p.SchoolYearID == activeSchoolYear.SchoolYearId &&
                        p.Department == model.Department.Value &&
                        p.GradeLevel == model.GradeLevel.Value &&
                        p.SubjectID == model.SubjectID.Value &&
                        p.IsActive);

                if (duplicateExists)
                {
                    ModelState.AddModelError(
                        nameof(model.SubjectID),
                        "A preferred teacher already exists for this subject, department, and grade level.");
                }
            }

            if (!ModelState.IsValid)
            {
                model.AvailableSchoolYears = new List<SelectListItem>
        {
            new SelectListItem
            {
                Value = activeSchoolYear.SchoolYearId.ToString(),
                Text = activeSchoolYear.YearLabel
            }
        };

                model.AvailableSubjects = await _context.Subjects
                    .AsNoTracking()
                    .Where(s =>
                        s.GradeLevel == model.GradeLevel &&
                        (s.IsActive ||
                         s.SubjectID == preferredTeacher.SubjectID))
                    .OrderBy(s => s.SubjectName)
                    .Select(s => new SelectListItem
                    {
                        Value = s.SubjectID.ToString(),
                        Text = s.SubjectName,
                        Selected = s.SubjectID == model.SubjectID
                    })
                    .ToListAsync();

                model.AvailableTeachers =
                    await _context.TeacherSchoolYearAssignments
                        .AsNoTracking()
                        .Where(a =>
                            a.SchoolYearID == activeSchoolYear.SchoolYearId &&
                            !a.Teacher.IsArchived)
                        .OrderBy(a => a.Teacher.LastName)
                        .ThenBy(a => a.Teacher.FirstName)
                        .Select(a => new SelectListItem
                        {
                            Value = a.TeacherID.ToString(),
                            Text = a.Teacher.FirstName + " " +
                                   a.Teacher.LastName,
                            Selected = a.TeacherID == model.TeacherID
                        })
                        .ToListAsync();

                ViewBag.ActiveSchoolYear = activeSchoolYear.YearLabel;

                return View(model);
            }

            // Update the existing assignment.
            preferredTeacher.Department = model.Department!.Value;
            preferredTeacher.GradeLevel = model.GradeLevel!.Value;
            preferredTeacher.SubjectID = model.SubjectID!.Value;
            preferredTeacher.TeacherID = model.TeacherID!.Value;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Preferred teacher assignment updated successfully.";

            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(int id)
        {
            var preferredTeacher = await _context.PreferredSubjectTeachers
                .FirstOrDefaultAsync(p =>
                    p.PreferredSubjectTeacherID == id);

            if (preferredTeacher == null)
            {
                return NotFound();
            }

            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null ||
                preferredTeacher.SchoolYearID != activeSchoolYear.SchoolYearId)
            {
                TempData["ErrorMessage"] =
                    "Only preferred teacher assignments for the active school year can be deactivated.";

                return RedirectToAction(nameof(Index));
            }

            preferredTeacher.IsActive = false;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Preferred teacher assignment deactivated successfully.";

            return RedirectToAction(nameof(Index));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reactivate(int id)
        {
            var preferredTeacher = await _context.PreferredSubjectTeachers
                .FirstOrDefaultAsync(p =>
                    p.PreferredSubjectTeacherID == id);

            if (preferredTeacher == null)
            {
                return NotFound();
            }

            if (preferredTeacher.IsActive)
            {
                TempData["ErrorMessage"] =
                    "This preferred teacher assignment is already active.";

                return RedirectToAction(nameof(Inactive));
            }

            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null ||
                preferredTeacher.SchoolYearID != activeSchoolYear.SchoolYearId)
            {
                TempData["ErrorMessage"] =
                    "Only assignments for the active school year can be reactivated.";

                return RedirectToAction(nameof(Inactive));
            }

            bool duplicateExists = await _context.PreferredSubjectTeachers
                .AnyAsync(p =>
                    p.IsActive &&
                    p.SchoolYearID == preferredTeacher.SchoolYearID &&
                    p.Department == preferredTeacher.Department &&
                    p.GradeLevel == preferredTeacher.GradeLevel &&
                    p.SubjectID == preferredTeacher.SubjectID);

            if (duplicateExists)
            {
                TempData["ErrorMessage"] =
                    "An active preferred teacher assignment already exists for this subject, department, and grade level.";

                return RedirectToAction(nameof(Inactive));
            }

            preferredTeacher.IsActive = true;

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] =
                "Preferred teacher assignment reactivated successfully.";

            return RedirectToAction(nameof(Index));
        }
        [HttpGet]
        public async Task<IActionResult> GetSubjectsByGradeLevel(int gradeLevel)
        {
            if (gradeLevel < 7 || gradeLevel > 12)
            {
                return BadRequest();
            }

            var subjects = await _context.Subjects
                .AsNoTracking()
                .Where(s =>
                    s.GradeLevel == gradeLevel &&
                    s.IsActive)
                .OrderBy(s => s.SubjectName)
                .Select(s => new
                {
                    value = s.SubjectID,
                    text = s.SubjectName
                })
                .ToListAsync();

            return Json(subjects);
        }

    }
}


using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using CNHSworkloadAndClassSchedulingSystem.Data;
using CNHSworkloadAndClassSchedulingSystem.Models.Domain;
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;
using CNHSworkloadAndClassSchedulingSystem.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;



namespace CNHSworkloadAndClassSchedulingSystem.Controllers
{
    public class ScheduleController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ScheduleController(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var model = new ScheduleManagementViewModel();

            // Load the active school year
            var activeSchoolYear = await _context.SchoolYears
                .Include(sy => sy.Terms)
                .FirstOrDefaultAsync(sy => sy.Status == SchoolYearStatus.Active);

            // Populate department dropdown
            model.Departments = Enum.GetValues<Department>()
                .Select(d => new SelectListItem
                {
                    Value = d.ToString(),
                    Text = d.ToString()
                })
                .ToList();

            // Populate grade level dropdown
            model.GradeLevels = Enumerable.Range(7, 6)
                .Select(grade => new SelectListItem
                {
                    Value = grade.ToString(),
                    Text = $"Grade {grade}"
                })
                .ToList();

            // Populate term dropdown from active school year
            if (activeSchoolYear != null)
            {
                model.Terms = activeSchoolYear.Terms
                    .OrderBy(t => t.TermNumber)
                    .Select(t => new SelectListItem
                    {
                        Value = t.TermID.ToString(),
                        Text = $"Term {t.TermNumber}"
                    })
                    .ToList();
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> GetClassSections(
            Department department,
            int gradeLevel)
        {
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy => sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                return Json(new List<object>());
            }

            var sections = await _context.ClassSections
                .Where(cs =>
                    cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    cs.Department == department &&
                    cs.GradeLevel == gradeLevel &&
                    !cs.IsArchived)
                .OrderBy(cs => cs.SectionName)
                .Select(cs => new
                {
                    id = cs.ClassSectionID,
                    name = cs.SectionName
                })
                .ToListAsync();

            return Json(sections);
        }

        [HttpGet]
        public async Task<IActionResult> GetSubjectOfferings(
            int classSectionID,
            int termID)
        {
            // Verify that the selected section belongs to the active school year
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy => sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                return BadRequest("No active school year found.");
            }

            var validSection = await _context.ClassSections
                .AnyAsync(cs =>
                    cs.ClassSectionID == classSectionID &&
                    cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !cs.IsArchived);

            if (!validSection)
            {
                return BadRequest("Invalid class section.");
            }

            // Verify that the selected term belongs to the active school year
            var validTerm = await _context.Terms
                .AnyAsync(t =>
                    t.TermID == termID &&
                    t.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (!validTerm)
            {
                return BadRequest("Invalid term.");
            }



            // Retrieve subject offerings
            var offerings = await _context.SubjectOfferings
                .Where(so =>
                    so.ClassSectionID == classSectionID &&
                    so.TermID == termID)
                .Select(so => new
                {
                    so.SubjectOfferingID,
                    SubjectName = so.Subject.SubjectName,
                    so.RequiredMinutesPerWeek
                })
                .OrderBy(so => so.SubjectName)
                .ToListAsync();

            // Retrieve actual scheduled time periods
            var scheduledEntries = await _context.Schedules
                .Where(s =>
                    s.SubjectOffering.ClassSectionID == classSectionID &&
                    s.SubjectOffering.TermID == termID)
                .Select(s => new
                {
                    s.SubjectOfferingID,
                    s.TimePeriod.StartTime,
                    s.TimePeriod.EndTime
                })
                .ToListAsync();

            // Calculate scheduled minutes in C#
            var scheduledMinutesByOffering = scheduledEntries
                .GroupBy(s => s.SubjectOfferingID)
                .ToDictionary(
                    group => group.Key,
                    group => group.Sum(s =>
                        (int)(s.EndTime - s.StartTime).TotalMinutes)
                );

            // Prepare the result
            var result = offerings.Select(so =>
            {
                int scheduledMinutes = scheduledMinutesByOffering
                    .GetValueOrDefault(so.SubjectOfferingID, 0);

                string status;

                if (scheduledMinutes == 0)
                {
                    status = "Not Scheduled";
                }
                else if (scheduledMinutes < so.RequiredMinutesPerWeek)
                {
                    status = "Partially Scheduled";
                }
                else if (scheduledMinutes == so.RequiredMinutesPerWeek)
                {
                    status = "Fully Scheduled";
                }
                else
                {
                    status = "Over Scheduled";
                }

                return new ScheduleSubjectOfferingViewModel
                {
                    SubjectOfferingID = so.SubjectOfferingID,
                    SubjectName = so.SubjectName,
                    RequiredMinutesPerWeek = so.RequiredMinutesPerWeek,
                    ScheduledMinutes = scheduledMinutes,
                    SchedulingStatus = status
                };
            }).ToList();

            return Json(result);
        }

        [HttpGet]
        public async Task<IActionResult> GetClassSectionTimeSchedule(
            int classSectionID,
            int termID)
        {
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy => sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                return BadRequest("No active school year found.");
            }

            // Verify section belongs to active school year
            var validSection = await _context.ClassSections
                .AnyAsync(cs =>
                    cs.ClassSectionID == classSectionID &&
                    cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !cs.IsArchived);

            if (!validSection)
            {
                return BadRequest("Invalid class section.");
            }

            // Verify term belongs to active school year
            var validTerm = await _context.Terms
                .AnyAsync(t =>
                    t.TermID == termID &&
                    t.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (!validTerm)
            {
                return BadRequest("Invalid term.");
            }

            // Retrieve assigned time schedule
            var assignment = await _context.ClassSectionSchedules
                .Where(css =>
                    css.ClassSectionID == classSectionID &&
                    css.TermID == termID)
                .Include(css => css.TimeSchedule)
                    .ThenInclude(ts => ts.TimePeriods)
                .Select(css => new
                {
                    css.TimeSchedule.ScheduleName,
                    css.TimeSchedule.VersionNumber,
                    TimePeriods = css.TimeSchedule.TimePeriods
                        .OrderBy(tp => tp.PeriodNumber)
                        .Select(tp => new ScheduleTimePeriodViewModel
                        {
                            TimePeriodId = tp.TimePeriodId,
                            PeriodNumber = tp.PeriodNumber,
                            StartTime = tp.StartTime,
                            EndTime = tp.EndTime,
                            IsBreak = tp.IsBreak
                        })
                        .ToList()
                })
                .FirstOrDefaultAsync();

            if (assignment == null)
            {
                return NotFound("No time schedule has been assigned to this class section and term.");
            }

            return Json(assignment);
        }

        [HttpGet]
        public async Task<IActionResult> GetScheduleEntries(
            int classSectionID,
            int termID)
        {
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy => sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                return BadRequest("No active school year found.");
            }

            // Validate class section
            var validSection = await _context.ClassSections
                .AnyAsync(cs =>
                    cs.ClassSectionID == classSectionID &&
                    cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !cs.IsArchived);

            if (!validSection)
            {
                return BadRequest("Invalid class section.");
            }

            // Validate term
            var validTerm = await _context.Terms
                .AnyAsync(t =>
                    t.TermID == termID &&
                    t.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (!validTerm)
            {
                return BadRequest("Invalid term.");
            }

            var entries = await _context.Schedules
                .Where(s =>
                    s.SubjectOffering.ClassSectionID == classSectionID &&
                    s.SubjectOffering.TermID == termID)
                .Select(s => new ScheduleEntryViewModel
                {
                    ScheduleID = s.ScheduleID,
                    SubjectOfferingID = s.SubjectOfferingID,
                    TimePeriodID = s.TimePeriodID,
                    DayOfWeek = s.DayOfWeek.ToString(),
                    SubjectName = s.SubjectOffering.Subject.SubjectName,
                    TeacherName = s.Teacher.FirstName + " " + s.Teacher.LastName
                })
                .OrderBy(s => s.DayOfWeek)
                .ThenBy(s => s.TimePeriodID)
                .ToListAsync();

            return Json(entries);
        }
        [HttpGet]
        public async Task<IActionResult> GetTeacherBookedSlots(int teacherID)
        {
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy => sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
                return BadRequest("No active school year found.");

            // Verify that the teacher is assigned to the active school year.
            var teacherIsAssigned = await _context.TeacherSchoolYearAssignments
                .AnyAsync(ta =>
                    ta.TeacherID == teacherID &&
                    ta.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !ta.Teacher.IsArchived);

            if (!teacherIsAssigned)
                return BadRequest("Invalid teacher.");

            // Retrieve all existing schedules for this teacher.
            var bookedSlots = await _context.Schedules
                .AsNoTracking()
                .Where(s => s.TeacherID == teacherID)
                .Select(s => new
                {
                    day = (int)s.DayOfWeek,
                    timePeriodID = s.TimePeriodID
                })
                .ToListAsync();

            return Json(bookedSlots);
        }
        public async Task<IActionResult> SetSchedule(int classSectionID, int termID)
        {
            // Get the active school year
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy => sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                return NotFound("No active school year found.");
            }

            // Validate class section
            var classSection = await _context.ClassSections
                .FirstOrDefaultAsync(cs =>
                    cs.ClassSectionID == classSectionID &&
                    cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !cs.IsArchived);

            if (classSection == null)
            {
                return NotFound("Class section not found.");
            }

            // Validate term
            var term = await _context.Terms
                .FirstOrDefaultAsync(t =>
                    t.TermID == termID &&
                    t.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (term == null)
            {
                return NotFound("Term not found.");
            }

            // Get assigned time schedule
            var classSectionSchedule = await _context.ClassSectionSchedules
                .Include(css => css.TimeSchedule)
                .ThenInclude(ts => ts.TimePeriods)
                .FirstOrDefaultAsync(css =>
                    css.ClassSectionID == classSectionID &&
                    css.TermID == termID);

            if (classSectionSchedule == null)
            {
                return NotFound("No time schedule has been assigned to this class section for the selected term.");
            }

            // Get subject offerings
            var subjectOfferings = await _context.SubjectOfferings
                .Include(so => so.Subject)
                .Where(so =>
                    so.ClassSectionID == classSectionID &&
                    so.TermID == termID)
                .OrderBy(so => so.Subject.SubjectName)
                .ToListAsync();

            // Get teachers assigned to the active school year
            var teachers = await _context.TeacherSchoolYearAssignments
                .Where(ta =>
                    ta.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !ta.Teacher.IsArchived)
                .Select(ta => ta.Teacher)
                .Distinct()
                .OrderBy(t => t.LastName)
                .ThenBy(t => t.FirstName)
                .ToListAsync();

            var viewModel = new SetScheduleViewModel
            {
                ClassSectionID = classSection.ClassSectionID,
                TermID = term.TermID,
                ClassSectionName = classSection.SectionName,
                Department = classSection.Department.ToString(),
                GradeLevel = classSection.GradeLevel,
                TermName = $"Term {term.TermNumber}",
                TimeScheduleName = classSectionSchedule.TimeSchedule.ScheduleName,
                TimeScheduleVersion = classSectionSchedule.TimeSchedule.VersionNumber,

                SubjectOfferings = subjectOfferings.Select(so => new SelectListItem
                {
                    Value = so.SubjectOfferingID.ToString(),
                    Text = so.Subject.SubjectName
                }).ToList(),

                Teachers = teachers.Select(t => new SelectListItem
                {
                    Value = t.TeacherID.ToString(),
                    Text = $"{t.LastName}, {t.FirstName}"
                }).ToList(),

                TimePeriods = classSectionSchedule.TimeSchedule.TimePeriods
                .Where(tp => !tp.IsBreak)
                .OrderBy(tp => tp.PeriodNumber)
                .Select(tp => new SelectListItem
                {
                    Value = tp.TimePeriodId.ToString(),
                    Text = $"Period {tp.PeriodNumber} ({tp.StartTime:hh\\:mm} - {tp.EndTime:hh\\:mm})"
                }).ToList(),

                            SubjectRequiredMinutes = subjectOfferings.ToDictionary(
                so => so.SubjectOfferingID,
                so => so.RequiredMinutesPerWeek),

                 TimePeriodDurations = classSectionSchedule.TimeSchedule.TimePeriods
                .Where(tp => !tp.IsBreak)
                .ToDictionary(
                    tp => tp.TimePeriodId,
                    tp => (int)(tp.EndTime - tp.StartTime).TotalMinutes
                )
            };

            return View(viewModel);
        }

        [HttpGet]
        public async Task<IActionResult> GetTeachersForSubject(
            int classSectionID,
            int termID,
            int subjectOfferingID)
        {
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy => sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
                return BadRequest("No active school year found.");

            var classSection = await _context.ClassSections
                .FirstOrDefaultAsync(cs =>
                    cs.ClassSectionID == classSectionID &&
                    cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !cs.IsArchived);

            if (classSection == null)
                return BadRequest("Invalid class section.");

            var subjectOffering = await _context.SubjectOfferings
                .Include(so => so.Subject)
                .FirstOrDefaultAsync(so =>
                    so.SubjectOfferingID == subjectOfferingID &&
                    so.ClassSectionID == classSectionID &&
                    so.TermID == termID);

            if (subjectOffering == null)
                return BadRequest("Invalid subject offering.");

            var validTerm = await _context.Terms.AnyAsync(t =>
                t.TermID == termID &&
                t.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (!validTerm)
                return BadRequest("Invalid term.");

            // Retrieve teachers assigned to the active school year.
            var teacherAssignments = await _context.TeacherSchoolYearAssignments
                .AsNoTracking()
                .Include(a => a.Teacher)
                    .ThenInclude(t => t.SubjectExpertise)
                .Where(a =>
                    a.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !a.Teacher.IsArchived)
                .ToListAsync();

            // Get existing teaching schedules for the selected term.
            var schedules = await _context.Schedules
                .AsNoTracking()
                .Where(s =>
                    s.SubjectOffering.TermID == termID &&
                    !s.TimePeriod.IsBreak)
                .Select(s => new
                {
                    s.TeacherID,
                    s.TimePeriod.StartTime,
                    s.TimePeriod.EndTime
                })
                .ToListAsync();

            var teachingMinutes = schedules
                .GroupBy(s => s.TeacherID)
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(s =>
                        (int)(s.EndTime - s.StartTime).TotalMinutes)
                );

            // Get ancillary duties that count toward workload.
            var ancillaryDuties = await _context.TeacherAncillaryDuties
                .AsNoTracking()
                .Where(d =>
                    d.TermID == termID &&
                    d.IsActive &&
                    d.CountsTowardWorkload &&
                    d.TeacherAssignment.SchoolYearID ==
                        activeSchoolYear.SchoolYearId)
                .Select(d => new
                {
                    d.TeacherAssignment.TeacherID,
                    d.WeeklyMinutes
                })
                .ToListAsync();

            var ancillaryMinutes = ancillaryDuties
                .GroupBy(d => d.TeacherID)
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(d => d.WeeklyMinutes)
                );

            // Find the preferred teacher for this subject and class.
            var preferredTeacherID = await _context.PreferredSubjectTeachers
                .Where(p =>
                    p.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    p.Department == classSection.Department &&
                    p.GradeLevel == classSection.GradeLevel &&
                    p.SubjectID == subjectOffering.SubjectID &&
                    p.IsActive)
                .Select(p => (int?)p.TeacherID)
                .FirstOrDefaultAsync();

            // Build teacher recommendations.
            var result = teacherAssignments.Select(a =>
            {
                var teacher = a.Teacher;

                bool isSubjectExpert = teacher.SubjectExpertise.Any(te =>
                    te.SubjectAreaID == subjectOffering.Subject.SubjectAreaID);

                bool isPreferred = teacher.TeacherID == preferredTeacherID;

                int scheduled = teachingMinutes.GetValueOrDefault(
                    teacher.TeacherID, 0);

                int ancillary = ancillaryMinutes.GetValueOrDefault(
                    teacher.TeacherID, 0);

                int availableMinutes = Math.Max(
                    0, 1800 - scheduled - ancillary);

                return new
                {
                    teacherID = teacher.TeacherID,
                    teacherName = $"{teacher.LastName}, {teacher.FirstName}",
                    isSubjectExpert,
                    isPreferred,
                    scheduledTeachingMinutes = scheduled,
                    ancillaryDutyMinutes = ancillary,
                    availableTeachingMinutes = availableMinutes
                };
            })
            .OrderByDescending(t => t.isPreferred)
            .ThenByDescending(t => t.isSubjectExpert)
            .ThenByDescending(t =>
                teacherAssignments.First(a =>
                    a.Teacher.TeacherID == t.teacherID).Department
                    == classSection.Department)
            .ThenByDescending(t => t.availableTeachingMinutes)
            .ThenBy(t => t.teacherName)
            .ToList();

            return Json(result);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetSchedule(SetScheduleViewModel model)
        {
            // These properties are temporarily retained for compatibility
            // with the existing view but are not used for multiple slot selections.
            ModelState.Remove(nameof(model.TimePeriodID));
            ModelState.Remove(nameof(model.DayOfWeek));

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            if (model.SelectedSlots == null || !model.SelectedSlots.Any())
            {
                ModelState.AddModelError(
                    nameof(model.SelectedSlots),
                    "Please select at least one schedule slot.");

                return BadRequest(ModelState);
            }

            // Validate active school year.
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy => sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
                return BadRequest("No active school year found.");

            // Validate class section.
            var classSection = await _context.ClassSections
                .FirstOrDefaultAsync(cs =>
                    cs.ClassSectionID == model.ClassSectionID &&
                    cs.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !cs.IsArchived);

            if (classSection == null)
                return BadRequest("Invalid class section.");

            // Validate term.
            var term = await _context.Terms
                .FirstOrDefaultAsync(t =>
                    t.TermID == model.TermID &&
                    t.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (term == null)
                return BadRequest("Invalid term.");

            // Validate subject offering.
            var subjectOffering = await _context.SubjectOfferings
                .FirstOrDefaultAsync(so =>
                    so.SubjectOfferingID == model.SubjectOfferingID &&
                    so.ClassSectionID == model.ClassSectionID &&
                    so.TermID == model.TermID);

            if (subjectOffering == null)
                return BadRequest("Invalid subject offering.");

            // Validate teacher assignment for the active school year.
            var teacherIsAssigned = await _context.TeacherSchoolYearAssignments
                .AnyAsync(ta =>
                    ta.TeacherID == model.TeacherID &&
                    ta.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !ta.Teacher.IsArchived);

            if (!teacherIsAssigned)
                return BadRequest("The selected teacher is not assigned to the active school year.");

            // Validate the assigned time schedule.
            var classSectionSchedule = await _context.ClassSectionSchedules
                .Include(css => css.TimeSchedule)
                    .ThenInclude(ts => ts.TimePeriods)
                .FirstOrDefaultAsync(css =>
                    css.ClassSectionID == model.ClassSectionID &&
                    css.TermID == model.TermID);

            if (classSectionSchedule == null)
                return BadRequest("No time schedule is assigned to this class section.");

            // Prevent duplicate day-and-period selections.
            var duplicateSlots = model.SelectedSlots
                .GroupBy(s => new { s.DayOfWeek, s.TimePeriodID })
                .Any(g => g.Count() > 1);

            if (duplicateSlots)
                return BadRequest("Duplicate schedule slots were selected.");

            // Get valid instructional periods from the assigned time schedule.
            var selectedPeriodIDs = model.SelectedSlots
                .Select(s => s.TimePeriodID)
                .Distinct()
                .ToList();

            var selectedPeriods = classSectionSchedule.TimeSchedule.TimePeriods
                .Where(tp =>
                    selectedPeriodIDs.Contains(tp.TimePeriodId) &&
                    !tp.IsBreak)
                .ToList();

            if (selectedPeriods.Count != selectedPeriodIDs.Count)
                return BadRequest("One or more selected time periods are invalid.");

            // Validate the weekly required minutes.
            int selectedMinutes = selectedPeriods.Sum(tp =>
                model.SelectedSlots.Count(s =>
                    s.TimePeriodID == tp.TimePeriodId) *
                (int)(tp.EndTime - tp.StartTime).TotalMinutes);

            if (selectedMinutes != subjectOffering.RequiredMinutesPerWeek)
            {
                return BadRequest(
                    $"The selected slots total {selectedMinutes} minutes. " +
                    $"The subject requires {subjectOffering.RequiredMinutesPerWeek} minutes per week.");
            }
            // Check how many minutes are already scheduled for this subject offering.
            var existingSubjectSlots = await _context.Schedules
                .AsNoTracking()
                .Where(s => s.SubjectOfferingID == subjectOffering.SubjectOfferingID)
                .Select(s => s.TimePeriodID)
                .ToListAsync();

            // Calculate the existing scheduled minutes.
            int alreadyScheduledMinutes = classSectionSchedule.TimeSchedule.TimePeriods
                .Where(tp =>
                    !tp.IsBreak &&
                    existingSubjectSlots.Contains(tp.TimePeriodId))
                .Sum(tp =>
                    existingSubjectSlots.Count(id => id == tp.TimePeriodId) *
                    (int)(tp.EndTime - tp.StartTime).TotalMinutes);

            // Include the newly selected minutes.
            int totalScheduledMinutes = alreadyScheduledMinutes + selectedMinutes;

            // Prevent exceeding the required weekly minutes.
            if (totalScheduledMinutes > subjectOffering.RequiredMinutesPerWeek)
            {
                int remainingMinutes = Math.Max(
                    0,
                    subjectOffering.RequiredMinutesPerWeek - alreadyScheduledMinutes);

                return BadRequest(
                    $"This subject already has {alreadyScheduledMinutes} scheduled minutes " +
                    $"out of {subjectOffering.RequiredMinutesPerWeek} required minutes per week. " +
                    $"Only {remainingMinutes} additional minutes can be scheduled.");
            }
            // Validate day values.
            if (model.SelectedSlots.Any(s =>
                !Enum.IsDefined(typeof(DayOfWeek), s.DayOfWeek) ||
                s.DayOfWeek == DayOfWeek.Sunday ||
                s.DayOfWeek == DayOfWeek.Saturday))
            {
                return BadRequest("Invalid schedule day selected.");
            }

            // Get selected days and periods.
            var selectedDays = model.SelectedSlots
                .Select(s => s.DayOfWeek)
                .Distinct()
                .ToList();

            var selectedPeriodIDsForConflict = model.SelectedSlots
                .Select(s => s.TimePeriodID)
                .Distinct()
                .ToList();

            // Retrieve existing schedules occupying the selected days and periods.
            var existingSchedules = await _context.Schedules
                .Where(s =>
                    selectedDays.Contains(s.DayOfWeek) &&
                    selectedPeriodIDsForConflict.Contains(s.TimePeriodID))
                .Select(s => new
                {
                    s.TeacherID,
                    s.TimePeriodID,
                    s.DayOfWeek,
                    ClassSectionID = s.SubjectOffering.ClassSectionID,
                    TermID = s.SubjectOffering.TermID
                })
                .ToListAsync();

            // Check for teacher and class section conflicts.
            foreach (var slot in model.SelectedSlots)
            {
                bool teacherConflict = existingSchedules.Any(s =>
                    s.TeacherID == model.TeacherID!.Value &&
                    s.TimePeriodID == slot.TimePeriodID &&
                    s.DayOfWeek == slot.DayOfWeek);

                bool sectionConflict = existingSchedules.Any(s =>
                    s.ClassSectionID == model.ClassSectionID &&
                    s.TermID == model.TermID &&
                    s.TimePeriodID == slot.TimePeriodID &&
                    s.DayOfWeek == slot.DayOfWeek);

                // Scenario 1: Both teacher and section are occupied.
                if (teacherConflict && sectionConflict)
                {
                    return BadRequest(
                        $"The selected teacher and class section already have a schedule on {slot.DayOfWeek} during this time period.");
                }

                // Scenario 2: Teacher is occupied in another section.
                if (teacherConflict)
                {
                    return BadRequest(
                        $"This teacher is already assigned to another class section on {slot.DayOfWeek} during this time period.");
                }

                // Scenario 3: Section is occupied by another teacher.
                if (sectionConflict)
                {
                    return BadRequest(
                        $"This class section already has another subject scheduled on {slot.DayOfWeek} during this time period.");
                }
            }

            // Create schedule records.
            var scheduleEntries = model.SelectedSlots.Select(slot =>
                new Schedule
                {
                    SubjectOfferingID = subjectOffering.SubjectOfferingID,
                    TeacherID = model.TeacherID!.Value,
                    TimePeriodID = slot.TimePeriodID,
                    DayOfWeek = slot.DayOfWeek
                }).ToList();

            _context.Schedules.AddRange(scheduleEntries);
     
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Schedule successfully saved.";

            return RedirectToAction(
                nameof(SetSchedule),
                new
                {
                    classSectionID = model.ClassSectionID,
                    termID = model.TermID
                });
        }
    }
}

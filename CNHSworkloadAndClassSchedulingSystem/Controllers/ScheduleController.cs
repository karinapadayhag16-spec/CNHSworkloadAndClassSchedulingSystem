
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
        public async Task<IActionResult> GetTeacherBookedSlots(
            int teacherID,
            int subjectOfferingID)
        {
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
                return BadRequest("No active school year found.");

            var subjectOffering = await _context.SubjectOfferings
                .FirstOrDefaultAsync(so =>
                    so.SubjectOfferingID == subjectOfferingID &&
                    so.ClassSection.SchoolYearID ==
                        activeSchoolYear.SchoolYearId);

            if (subjectOffering == null)
                return BadRequest("Invalid subject offering.");

            var teacherIsAssigned =
                await _context.TeacherSchoolYearAssignments
                    .AnyAsync(ta =>
                        ta.TeacherID == teacherID &&
                        ta.SchoolYearID == activeSchoolYear.SchoolYearId &&
                        !ta.Teacher.IsArchived);

            if (!teacherIsAssigned)
                return BadRequest("Invalid teacher.");

            // Get the teacher's existing schedules in this term,
            // excluding the subject offering currently being edited.
            var existingSchedules = await _context.Schedules
                .AsNoTracking()
                .Where(s =>
                    s.TeacherID == teacherID &&
                    s.SubjectOffering.TermID == subjectOffering.TermID &&
                    s.SubjectOffering.ClassSection.SchoolYearID ==
                        activeSchoolYear.SchoolYearId &&
                    s.SubjectOfferingID != subjectOfferingID &&
                    !s.TimePeriod.IsBreak)
                .Select(s => new
                {
                    day = (int)s.DayOfWeek,
                    timePeriodID = s.TimePeriodID,

                    startTime = s.TimePeriod.StartTime,
                    endTime = s.TimePeriod.EndTime,

                    minutes = (int)(
                        s.TimePeriod.EndTime -
                        s.TimePeriod.StartTime
                    ).TotalMinutes,

                    gradeLevel = s.SubjectOffering.ClassSection.GradeLevel,
                    sectionName = s.SubjectOffering.ClassSection.SectionName
                })
                .ToListAsync();

            return Json(new
            {
                bookedSlots = existingSchedules.Select(s => new
                {
                    s.day,
                    s.timePeriodID,
                    s.startTime,
                    s.endTime,
                    s.gradeLevel,
                    s.sectionName
                }),

                currentTeachingMinutes = existingSchedules.Sum(s => s.minutes)
            });
        }



        [HttpGet]
        public async Task<IActionResult> EditSchedule(int subjectOfferingID)
        {
            // 1. Get the active school year.
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy => sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
            {
                return NotFound("No active school year found.");
            }

            // 2. Retrieve the selected subject offering.
            var subjectOffering = await _context.SubjectOfferings
                .Include(so => so.Subject)
                .Include(so => so.ClassSection)
                .FirstOrDefaultAsync(so =>
                    so.SubjectOfferingID == subjectOfferingID &&
                    so.ClassSection.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !so.ClassSection.IsArchived);

            if (subjectOffering == null)
            {
                return NotFound("Subject offering not found.");
            }

            // 3. Retrieve the term and verify that it belongs
            //    to the active school year.
            var term = await _context.Terms
                .FirstOrDefaultAsync(t =>
                    t.TermID == subjectOffering.TermID &&
                    t.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (term == null)
            {
                return NotFound("Term not found.");
            }

            var classSection = subjectOffering.ClassSection;

            // 4. Retrieve the time schedule assigned to this
            //    class section and term.
            var classSectionSchedule = await _context.ClassSectionSchedules
                .Include(css => css.TimeSchedule)
                    .ThenInclude(ts => ts.TimePeriods)
                .FirstOrDefaultAsync(css =>
                    css.ClassSectionID == classSection.ClassSectionID &&
                    css.TermID == term.TermID);

            if (classSectionSchedule == null)
            {
                return NotFound(
                    "No time schedule is assigned to this class section for the selected term.");
            }

            // 5. Retrieve instructional periods, excluding breaks.
            var timePeriods = classSectionSchedule.TimeSchedule.TimePeriods
                .Where(tp => !tp.IsBreak)
                .OrderBy(tp => tp.PeriodNumber)
                .Select(tp => new ScheduleTimePeriodViewModel
                {
                    TimePeriodId = tp.TimePeriodId,
                    PeriodNumber = tp.PeriodNumber,
                    StartTime = tp.StartTime,
                    EndTime = tp.EndTime,
                    IsBreak = tp.IsBreak
                })
                .ToList();

            // 6. Retrieve teachers assigned to the active school year.
            var teachers = await _context.TeacherSchoolYearAssignments
                .Where(ta =>
                    ta.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !ta.Teacher.IsArchived)
                .Select(ta => ta.Teacher)
                .Distinct()
                .OrderBy(t => t.LastName)
                .ThenBy(t => t.FirstName)
                .ToListAsync();

            // 7. Retrieve ALL existing sessions for this subject offering.
            var existingSessions = await _context.Schedules
                .Where(s => s.SubjectOfferingID == subjectOfferingID)
                .OrderBy(s => s.DayOfWeek)
                .ThenBy(s => s.TimePeriodID)
                .Select(s => new EditScheduleSessionViewModel
                {
                    ScheduleID = s.ScheduleID,
                    TeacherID = s.TeacherID,
                    SelectedDayOfWeek = s.DayOfWeek,
                    SelectedTimePeriodID = s.TimePeriodID,
                    IsDeleted = false,
                    TeacherName = s.Teacher.FirstName + " " + s.Teacher.LastName
                })
                .ToListAsync();

            // 8. Retrieve the complete timetable for the class section
            //    and term. This includes other subject offerings.
            var scheduleEntries = await _context.Schedules
                .Where(s =>
                    s.SubjectOffering.ClassSectionID == classSection.ClassSectionID &&
                    s.SubjectOffering.TermID == term.TermID)
                .Select(s => new ScheduleEntryViewModel
                {
                    ScheduleID = s.ScheduleID,
                    SubjectOfferingID = s.SubjectOfferingID,
                    TimePeriodID = s.TimePeriodID,
                    DayOfWeek = s.DayOfWeek.ToString(),
                    SubjectName = s.SubjectOffering.Subject.SubjectName,
                    TeacherName = s.Teacher.FirstName + " " + s.Teacher.LastName
                })
                .ToListAsync();

            // 9. Calculate the subject's currently scheduled minutes.
            var periodDurations = timePeriods.ToDictionary(
                tp => tp.TimePeriodId,
                tp => (int)(tp.EndTime - tp.StartTime).TotalMinutes
            );

            int scheduledMinutes = existingSessions
                .Where(s => s.SelectedTimePeriodID.HasValue)
                .Sum(s => periodDurations.GetValueOrDefault(
                    s.SelectedTimePeriodID!.Value, 0));

            // 10. Build the view model.
            var viewModel = new EditScheduleViewModel
            {
                SubjectOfferingID = subjectOffering.SubjectOfferingID,

                ClassSectionID = classSection.ClassSectionID,
                TermID = term.TermID,

                ClassSectionName = classSection.SectionName,
                Department = classSection.Department.ToString(),
                GradeLevel = classSection.GradeLevel,
                TermName = $"Term {term.TermNumber}",

                TimeScheduleName =
                    classSectionSchedule.TimeSchedule.ScheduleName,

                TimeScheduleVersion =
                    classSectionSchedule.TimeSchedule.VersionNumber,

                SubjectName = subjectOffering.Subject.SubjectName,
                RequiredMinutesPerWeek =
                    subjectOffering.RequiredMinutesPerWeek,

                ScheduledMinutes = scheduledMinutes,

                Teachers = teachers.Select(t => new SelectListItem
                {
                    Value = t.TeacherID.ToString(),
                    Text = $"{t.LastName}, {t.FirstName}"
                }).ToList(),

                TimePeriods = timePeriods,

                ScheduleEntries = scheduleEntries,

                Sessions = existingSessions
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditSchedule(EditScheduleViewModel model)
        {
            // Deleted rows have disabled dropdowns, so their required
            // fields are not submitted. Remove those validation errors.
            if (model.Sessions != null)
            {
                for (int i = 0; i < model.Sessions.Count; i++)
                {
                    if (model.Sessions[i].IsDeleted)
                    {
                        ModelState.Remove($"Sessions[{i}].TeacherID");
                        ModelState.Remove($"Sessions[{i}].SelectedDayOfWeek");
                        ModelState.Remove($"Sessions[{i}].SelectedTimePeriodID");
                    }
                }
            }

            IActionResult Error(string message)
            {
                return BadRequest(new { message });
            }

            if (!ModelState.IsValid)
                return Error("Some submitted schedule information is invalid.");

            if (model.Sessions == null)
                return Error("No schedule sessions were submitted.");

            // 1. Validate the active school year.
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy => sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
                return Error("No active school year found.");

            // 2. Validate the subject offering and its class section.
            var subjectOffering = await _context.SubjectOfferings
                .Include(so => so.Subject)
                .Include(so => so.ClassSection)
                .FirstOrDefaultAsync(so =>
                    so.SubjectOfferingID == model.SubjectOfferingID &&
                    so.ClassSectionID == model.ClassSectionID &&
                    so.TermID == model.TermID &&
                    so.ClassSection.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !so.ClassSection.IsArchived);

            if (subjectOffering == null)
                return Error("The selected subject offering is invalid.");

            // 3. Validate the term.
            var validTerm = await _context.Terms.AnyAsync(t =>
                t.TermID == model.TermID &&
                t.SchoolYearID == activeSchoolYear.SchoolYearId);

            if (!validTerm)
                return Error("The selected term is invalid.");

            // 4. Retrieve the time schedule assigned to this section and term.
            var classSectionSchedule = await _context.ClassSectionSchedules
                .Include(css => css.TimeSchedule)
                    .ThenInclude(ts => ts.TimePeriods)
                .FirstOrDefaultAsync(css =>
                    css.ClassSectionID == model.ClassSectionID &&
                    css.TermID == model.TermID);

            if (classSectionSchedule == null)
                return Error("No time schedule is assigned to this class section.");

            // Only instructional periods belonging to the assigned version are valid.
            var validPeriods = classSectionSchedule.TimeSchedule.TimePeriods
                .Where(tp => !tp.IsBreak)
                .ToDictionary(tp => tp.TimePeriodId);

            // 5. Retrieve all existing sessions for this subject offering.
            var existingSessions = await _context.Schedules
                .Where(s => s.SubjectOfferingID == model.SubjectOfferingID)
                .ToListAsync();

            var existingIDs = existingSessions
                .Select(s => s.ScheduleID)
                .ToHashSet();

            // Check that submitted existing IDs are unique and belong
            // to this subject offering.
            var submittedIDs = model.Sessions
                .Where(s => s.ScheduleID.HasValue)
                .Select(s => s.ScheduleID!.Value)
                .ToList();

            if (submittedIDs.Count != submittedIDs.Distinct().Count())
                return Error("A schedule session was submitted more than once.");

            if (submittedIDs.Any(id => !existingIDs.Contains(id)))
                return Error("One or more submitted sessions do not belong to this subject.");

            // Ensure the form did not omit an existing session.
            if (!existingIDs.SetEquals(submittedIDs))
                return Error("The submitted schedule is incomplete. Please reload the editor.");

            // 6. Keep only sessions that will remain after editing.
            var activeSessions = model.Sessions
                .Where(s => !s.IsDeleted)
                .ToList();

            if (!activeSessions.Any())
                return Error("At least one schedule session is required.");

            // 7. Validate each active session and prepare its time interval.
            var proposedSessions = new List<(EditScheduleSessionViewModel Session,
                TimeSpan Start, TimeSpan End, int Minutes)>();

            foreach (var session in activeSessions)
            {
                if (!session.TeacherID.HasValue ||
                    !session.SelectedDayOfWeek.HasValue ||
                    !session.SelectedTimePeriodID.HasValue)
                {
                    return Error("Please complete the teacher, day, and time period for every active session.");
                }

                var day = session.SelectedDayOfWeek.Value;

                if (!Enum.IsDefined(typeof(DayOfWeek), day) ||
                    day == DayOfWeek.Saturday ||
                    day == DayOfWeek.Sunday)
                {
                    return Error("Only Monday to Friday can be selected.");
                }

                if (!validPeriods.TryGetValue(
                    session.SelectedTimePeriodID.Value, out var period))
                {
                    return Error("One or more selected periods are invalid or belong to another time schedule.");
                }

                if (period.EndTime <= period.StartTime)
                    return Error("A selected time period has an invalid duration.");

                proposedSessions.Add((
                    session,
                    period.StartTime,
                    period.EndTime,
                    (int)(period.EndTime - period.StartTime).TotalMinutes
                ));
            }

            // 8. Validate all selected teachers.
            var selectedTeacherIDs = proposedSessions
                .Select(s => s.Session.TeacherID!.Value)
                .Distinct()
                .ToList();

            var assignedTeacherIDs = await _context.TeacherSchoolYearAssignments
                .Where(ta =>
                    selectedTeacherIDs.Contains(ta.TeacherID) &&
                    ta.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !ta.Teacher.IsArchived)
                .Select(ta => ta.TeacherID)
                .Distinct()
                .ToListAsync();

            if (selectedTeacherIDs.Any(id => !assignedTeacherIDs.Contains(id)))
                return Error("One or more selected teachers are not assigned to the active school year.");

            // 9. Validate the subject's exact required weekly minutes.
            int proposedSubjectMinutes = proposedSessions.Sum(s => s.Minutes);

            if (proposedSubjectMinutes != subjectOffering.RequiredMinutesPerWeek)
            {
                return Error(
                    $"The selected sessions total {proposedSubjectMinutes} minutes. " +
                    $"This subject requires exactly {subjectOffering.RequiredMinutesPerWeek} minutes per week.");
            }

            // 10. Retrieve schedules from other subject offerings in this term
            //     and active school year. These are excluded from the current edit.
            var otherSchedules = await _context.Schedules
                .AsNoTracking()
                .Where(s =>
                    s.SubjectOffering.TermID == model.TermID &&
                    s.SubjectOffering.ClassSection.SchoolYearID ==
                        activeSchoolYear.SchoolYearId &&
                    s.SubjectOfferingID != model.SubjectOfferingID &&
                    !s.TimePeriod.IsBreak)
                .Select(s => new
                {
                    s.TeacherID,
                    s.DayOfWeek,
                    Start = s.TimePeriod.StartTime,
                    End = s.TimePeriod.EndTime,
                    SectionID = s.SubjectOffering.ClassSectionID,
                    GradeLevel = s.SubjectOffering.ClassSection.GradeLevel,
                    SectionName = s.SubjectOffering.ClassSection.SectionName,
                    SubjectName = s.SubjectOffering.Subject.SubjectName
                })
                .ToListAsync();

            // Two intervals overlap when each starts before the other ends.
            bool Overlaps(TimeSpan start1, TimeSpan end1,
                          TimeSpan start2, TimeSpan end2)
            {
                return start1 < end2 && end1 > start2;
            }

            // 11. Check proposed sessions against each other.
            for (int i = 0; i < proposedSessions.Count; i++)
            {
                var current = proposedSessions[i];
                var currentDay = current.Session.SelectedDayOfWeek!.Value;

                for (int j = i + 1; j < proposedSessions.Count; j++)
                {
                    var other = proposedSessions[j];
                    var otherDay = other.Session.SelectedDayOfWeek!.Value;

                    if (currentDay == otherDay &&
                        Overlaps(current.Start, current.End, other.Start, other.End))
                    {
                        return Error(
                            "Two sessions in this subject overlap. Please choose different days or non-overlapping periods.");
                    }
                }
            }

            // 12. Check class-section conflicts using actual time intervals.
            foreach (var proposed in proposedSessions)
            {
                var day = proposed.Session.SelectedDayOfWeek!.Value;

                var sectionConflict = otherSchedules.FirstOrDefault(s =>
                    s.SectionID == model.ClassSectionID &&
                    s.DayOfWeek == day &&
                    Overlaps(proposed.Start, proposed.End, s.Start, s.End));

                if (sectionConflict != null)
                {
                    return Error(
                        $"Class-section conflict: the selected time overlaps with " +
                        $"{sectionConflict.SubjectName} in Grade {sectionConflict.GradeLevel} - " +
                        $"{sectionConflict.SectionName}.");
                }
            }

            // 13. Check teacher conflicts using actual time intervals.
            foreach (var proposed in proposedSessions)
            {
                var teacherID = proposed.Session.TeacherID!.Value;
                var day = proposed.Session.SelectedDayOfWeek!.Value;

                var teacherConflict = otherSchedules.FirstOrDefault(s =>
                    s.TeacherID == teacherID &&
                    s.DayOfWeek == day &&
                    Overlaps(proposed.Start, proposed.End, s.Start, s.End));

                if (teacherConflict != null)
                {
                    return Error(
                        $"Teacher conflict: the selected teacher is already assigned to " +
                        $"Grade {teacherConflict.GradeLevel} - {teacherConflict.SectionName} " +
                        $"({teacherConflict.SubjectName}) during an overlapping time.");
                }
            }

            // 14. Check each teacher's total teaching workload.
            //     This counts teaching schedules only, not ancillary duties.
            foreach (var teacherID in selectedTeacherIDs)
            {
                int existingTeachingMinutes = otherSchedules
                    .Where(s => s.TeacherID == teacherID)
                    .Sum(s => (int)(s.End - s.Start).TotalMinutes);

                int proposedTeachingMinutes = proposedSessions
                    .Where(s => s.Session.TeacherID == teacherID)
                    .Sum(s => s.Minutes);

                int totalTeachingMinutes =
                    existingTeachingMinutes + proposedTeachingMinutes;

                if (totalTeachingMinutes > 1800)
                {
                    return Error(
                        $"The selected teacher would have {totalTeachingMinutes} teaching minutes per week. " +
                        "The maximum allowed teaching workload is 1,800 minutes.");
                }
            }

            // 15. Save all changes together in one database transaction.
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            try
            {
                // Delete sessions marked for deletion.
                var deletedIDs = model.Sessions
                    .Where(s => s.IsDeleted && s.ScheduleID.HasValue)
                    .Select(s => s.ScheduleID!.Value)
                    .ToHashSet();

                var sessionsToDelete = existingSessions
                    .Where(s => deletedIDs.Contains(s.ScheduleID))
                    .ToList();

                _context.Schedules.RemoveRange(sessionsToDelete);

                // Update existing sessions and add new sessions.
                foreach (var proposed in proposedSessions)
                {
                    var session = proposed.Session;

                    if (session.ScheduleID.HasValue)
                    {
                        var existing = existingSessions.First(s =>
                            s.ScheduleID == session.ScheduleID.Value);

                        existing.TeacherID = session.TeacherID!.Value;
                        existing.DayOfWeek = session.SelectedDayOfWeek!.Value;
                        existing.TimePeriodID = session.SelectedTimePeriodID!.Value;
                    }
                    else
                    {
                        _context.Schedules.Add(new Schedule
                        {
                            SubjectOfferingID = model.SubjectOfferingID,
                            TeacherID = session.TeacherID!.Value,
                            DayOfWeek = session.SelectedDayOfWeek!.Value,
                            TimePeriodID = session.SelectedTimePeriodID!.Value
                        });
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return Json(new
                {
                    success = true,
                    redirectUrl = Url.Action(nameof(Index))
                });
            }
            catch
            {
                await transaction.RollbackAsync();
                return Error("The schedule could not be saved. No changes were applied.");
            }
        }

        [HttpGet]
        public async Task<IActionResult> TeacherProgram(
    int? teacherID,
    int? termID)
        {
            // 1. Get the active school year.
            var activeSchoolYear = await _context.SchoolYears
                .FirstOrDefaultAsync(sy =>
                    sy.Status == SchoolYearStatus.Active);

            if (activeSchoolYear == null)
                return NotFound("No active school year found.");

            // 2. Load teachers assigned to this school year.
            var teachers = await _context.TeacherSchoolYearAssignments
                .Where(ta =>
                    ta.SchoolYearID == activeSchoolYear.SchoolYearId &&
                    !ta.Teacher.IsArchived)
                .Select(ta => ta.Teacher)
                .Distinct()
                .OrderBy(t => t.LastName)
                .ThenBy(t => t.FirstName)
                .ToListAsync();

            // 3. Load the terms of the active school year.
            var terms = await _context.Terms
                .Where(t => t.SchoolYearID == activeSchoolYear.SchoolYearId)
                .OrderBy(t => t.TermNumber)
                .ToListAsync();

            var model = new TeacherProgramViewModel
            {
                TeacherID = teacherID,
                TermID = termID,

                Teachers = teachers.Select(t => new SelectListItem
                {
                    Value = t.TeacherID.ToString(),
                    Text = $"{t.LastName}, {t.FirstName}"
                }).ToList(),

                Terms = terms.Select(t => new SelectListItem
                {
                    Value = t.TermID.ToString(),
                    Text = $"Term {t.TermNumber}"
                }).ToList()
            };

            // 4. Do not load a timetable until both selections are valid.
            if (!teacherID.HasValue || !termID.HasValue)
                return View(model);

            bool validTeacher = teachers.Any(t =>
                t.TeacherID == teacherID.Value);

            bool validTerm = terms.Any(t =>
                t.TermID == termID.Value);

            if (!validTeacher || !validTerm)
                return BadRequest("Invalid teacher or term selection.");

            var selectedTeacher = teachers.First(t =>
                t.TeacherID == teacherID.Value);

            model.TeacherName =
                $"{selectedTeacher.FirstName} {selectedTeacher.LastName}";

            // 5. Retrieve this teacher's schedules for the selected term.
            var schedules = await _context.Schedules
                .Where(s =>
                    s.TeacherID == teacherID.Value &&
                    s.SubjectOffering.TermID == termID.Value &&
                    s.SubjectOffering.ClassSection.SchoolYearID ==
                        activeSchoolYear.SchoolYearId &&
                    !s.TimePeriod.IsBreak)
                .Select(s => new
                {
                    s.DayOfWeek,
                    s.TimePeriod.StartTime,
                    s.TimePeriod.EndTime,

                    SubjectName = s.SubjectOffering.Subject.SubjectName,

                    SectionName = s.SubjectOffering.ClassSection.SectionName,
                    Department = s.SubjectOffering.ClassSection.Department,
                    GradeLevel = s.SubjectOffering.ClassSection.GradeLevel
                })
                .ToListAsync();

            // 6. Retrieve all periods from the time schedules
            // assigned to sections for this term.
            var assignedPeriods = await _context.ClassSectionSchedules
                .Where(css =>
                    css.TermID == termID.Value &&
                    css.ClassSection.SchoolYearID ==
                        activeSchoolYear.SchoolYearId)
                .SelectMany(css => css.TimeSchedule.TimePeriods)
                .Where(tp => !tp.IsBreak)
                .Select(tp => new
                {
                    tp.StartTime,
                    tp.EndTime
                })
                .Distinct()
                .OrderBy(tp => tp.StartTime)
                .ToListAsync();

            // 7. Build a grid using the actual time intervals.
            var days = new[]
            {
        DayOfWeek.Monday,
        DayOfWeek.Tuesday,
        DayOfWeek.Wednesday,
        DayOfWeek.Thursday,
        DayOfWeek.Friday
    };

            model.Periods = assignedPeriods.Select(period =>
                new TeacherProgramPeriodViewModel
                {
                    StartTime = period.StartTime,
                    EndTime = period.EndTime,

                    Cells = days.Select(day =>
                    {
                        var entry = schedules.FirstOrDefault(s =>
                            s.DayOfWeek == day &&
                            s.StartTime == period.StartTime &&
                            s.EndTime == period.EndTime);

                        return new TeacherProgramCellViewModel
                        {
                            Day = day.ToString(),

                            SubjectName = entry?.SubjectName ?? string.Empty,
                            SectionName = entry?.SectionName ?? string.Empty,
                            Department = entry?.Department.ToString() ?? string.Empty,
                            GradeLevel = entry?.GradeLevel ?? 0
                        };
                    }).ToList()
                }).ToList();

            return View(model);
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

            // Retrieve existing schedules from the ACTIVE school year
            // and selected term only.
            var existingSchedules = await _context.Schedules
                .Where(s =>
                    selectedDays.Contains(s.DayOfWeek) &&
                    selectedPeriodIDsForConflict.Contains(s.TimePeriodID) &&
                    s.SubjectOffering.TermID == model.TermID &&
                    s.SubjectOffering.ClassSection.SchoolYearID ==
                        activeSchoolYear.SchoolYearId)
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
                    DayOfWeek = slot.DayOfWeek,
                    TermID = model.TermID,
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

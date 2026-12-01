using CNHSworkloadAndClassSchedulingSystem.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;
using System;

namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{

    public class ScheduleSubjectOfferingViewModel
    {
        public int SubjectOfferingID { get; set; }

        public string SubjectName { get; set; } = string.Empty;

        public int RequiredMinutesPerWeek { get; set; }

        public int ScheduledMinutes { get; set; }

        public string SchedulingStatus { get; set; } = "Not Scheduled";
    }

    public class ScheduleTimePeriodViewModel
    {
        public int TimePeriodId { get; set; }

        public int PeriodNumber { get; set; }

        public TimeSpan StartTime { get; set; }

        public TimeSpan EndTime { get; set; }

        public bool IsBreak { get; set; }
    }

    public class ScheduleEntryViewModel
    {
        public int ScheduleID { get; set; }

        public int SubjectOfferingID { get; set; }

        public int TimePeriodID { get; set; }

        public string DayOfWeek { get; set; } = string.Empty;

        public string SubjectName { get; set; } = string.Empty;

        public string TeacherName { get; set; } = string.Empty;
    }

    public class ScheduleManagementViewModel
    {
        [Required]
        public Department? Department { get; set; }

        [Required]
        public int? GradeLevel { get; set; }

        [Required]
        public int? ClassSectionID { get; set; }

        [Required]
        public int? TermID { get; set; }

        public List<SelectListItem> Departments { get; set; } = new();
        public List<SelectListItem> GradeLevels { get; set; } = new();
        public List<SelectListItem> ClassSections { get; set; } = new();
        public List<SelectListItem> Terms { get; set; } = new();
        public List<ScheduleSubjectOfferingViewModel> SubjectOfferings
        { get; set; } = new();
        public string? TimeScheduleName { get; set; }

        public int? TimeScheduleVersion { get; set; }

        public List<ScheduleTimePeriodViewModel> TimePeriods { get; set; }
            = new();
        public List<ScheduleEntryViewModel> ScheduleEntries { get; set; }
            = new();
    }
}
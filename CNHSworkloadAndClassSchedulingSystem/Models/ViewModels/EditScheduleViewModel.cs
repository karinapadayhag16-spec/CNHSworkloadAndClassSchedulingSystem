
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{
    public class EditScheduleViewModel
    {
        // Subject offering being edited
        [Required]
        public int SubjectOfferingID { get; set; }

        // Class and term information
        public int ClassSectionID { get; set; }
        public int TermID { get; set; }

        public string ClassSectionName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public int GradeLevel { get; set; }
        public string TermName { get; set; } = string.Empty;

        // Assigned time schedule information
        public string TimeScheduleName { get; set; } = string.Empty;
        public int TimeScheduleVersion { get; set; }

        // Subject information
        public string SubjectName { get; set; } = string.Empty;
        public int RequiredMinutesPerWeek { get; set; }
        public int ScheduledMinutes { get; set; }

        // Available teachers for the active school year
        public List<SelectListItem> Teachers { get; set; } = new();

        // Periods belonging to the assigned time schedule
        public List<ScheduleTimePeriodViewModel> TimePeriods { get; set; } = new();

        // All schedule entries for this class and term.
        // Used to display occupied slots in the timetable.
        public List<ScheduleEntryViewModel> ScheduleEntries { get; set; } = new();

        // All sessions belonging to the selected subject offering.
        // Existing sessions can be edited or marked for deletion.
        // New sessions have a null ScheduleID.
        public List<EditScheduleSessionViewModel> Sessions { get; set; } = new();
    }

    public class EditScheduleSessionViewModel
    {
        // Null means this is a newly added session.
        public int? ScheduleID { get; set; }

        [Required]
        public int? TeacherID { get; set; }

        [Required]
        public DayOfWeek? SelectedDayOfWeek { get; set; }

        [Required]
        public int? SelectedTimePeriodID { get; set; }

        // Mark an existing session for deletion.
        public bool IsDeleted { get; set; }

        // Display information
        public string TeacherName { get; set; } = string.Empty;
    }
}

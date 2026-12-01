
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{
    public class SetScheduleViewModel
    {
        public int ClassSectionID { get; set; }

        public int TermID { get; set; }

        public string ClassSectionName { get; set; } = string.Empty;

        public string Department { get; set; } = string.Empty;

        public int GradeLevel { get; set; }

        public string TermName { get; set; } = string.Empty;

        public string TimeScheduleName { get; set; } = string.Empty;

        public int TimeScheduleVersion { get; set; }

        public List<SelectListItem> SubjectOfferings { get; set; }
            = new();

        public List<SelectListItem> Teachers { get; set; }
            = new();

        public List<SelectListItem> TimePeriods { get; set; }
            = new();
        // Required weekly minutes for each subject offering.
        // Key: SubjectOfferingID, Value: Required minutes per week.
        public Dictionary<int, int> SubjectRequiredMinutes { get; set; }
            = new();

        // Actual duration of each instructional period.
        // Key: TimePeriodID, Value: Duration in minutes.
        public Dictionary<int, int> TimePeriodDurations { get; set; }
            = new();
        [Required]
        public int? SubjectOfferingID { get; set; }

        [Required]
        public int? TeacherID { get; set; }

        // Multiple day-and-period combinations
        public List<ScheduleSlotSelectionViewModel> SelectedSlots
        { get; set; } = new();

        // Retained temporarily for compatibility with the
        // existing SetSchedule view. We will remove these
        // when we update the view in the next step.
        [Required]
        public int? TimePeriodID { get; set; }

        [Required]
        public DayOfWeek? DayOfWeek { get; set; }
    }

    public class ScheduleSlotSelectionViewModel
    {
        public DayOfWeek DayOfWeek { get; set; }

        public int TimePeriodID { get; set; }

    }
}

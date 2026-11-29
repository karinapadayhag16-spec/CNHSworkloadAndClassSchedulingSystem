using System.ComponentModel.DataAnnotations;

namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{
    public class EditTeacherAncillaryDutyViewModel
    {
        public int TeacherAncillaryDutyID { get; set; }

        public int TeacherID { get; set; }

        public int TermID { get; set; }

        public string TeacherName { get; set; } = string.Empty;

        public string DutyName { get; set; } = string.Empty;

        [Range(0, 1800, ErrorMessage = "Weekly minutes must be between 0 and 1800.")]
        public int WeeklyMinutes { get; set; }

        public bool IsFixed { get; set; }

        public int? FixedWeeklyMinutes { get; set; }

        public bool CountsTowardWorkload { get; set; }
    }
}

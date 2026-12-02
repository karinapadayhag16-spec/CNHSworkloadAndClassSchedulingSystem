namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{
    public class HistoricalTimetableViewModel
    {
        public string SchoolYearLabel { get; set; } = string.Empty;
        public int TermNumber { get; set; }

        public string Department { get; set; } = string.Empty;
        public int GradeLevel { get; set; }
        public string SectionName { get; set; } = string.Empty;

        public string TimeScheduleName { get; set; } = string.Empty;
        public int TimeScheduleVersion { get; set; }

        public List<HistoricalTimetablePeriodViewModel> Periods { get; set; }
            = new();
        public int SchoolYearID { get; set; }
    }

    public class HistoricalTimetablePeriodViewModel
    {
        public int TimePeriodID { get; set; }
        public int PeriodNumber { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public bool IsBreak { get; set; }

        public List<HistoricalTimetableCellViewModel> Cells { get; set; }
            = new();
    }

    public class HistoricalTimetableCellViewModel
    {
        public string Day { get; set; } = string.Empty;

        public List<HistoricalTimetableEntryViewModel> Entries { get; set; }
            = new();
    }

    public class HistoricalTimetableEntryViewModel
    {
        public string SubjectName { get; set; } = string.Empty;
        public string TeacherName { get; set; } = string.Empty;
    }
}
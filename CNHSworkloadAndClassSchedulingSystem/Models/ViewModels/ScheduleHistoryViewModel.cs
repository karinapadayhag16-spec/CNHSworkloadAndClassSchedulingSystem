namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{
    public class ScheduleHistoryViewModel
    {
        public int SchoolYearID { get; set; }
        public string SchoolYearLabel { get; set; } = string.Empty;

        public List<TermScheduleHistoryViewModel> Terms { get; set; }
            = new();
    }

    public class TermScheduleHistoryViewModel
    {
        public int TermID { get; set; }
        public int TermNumber { get; set; }

        public List<ClassSectionHistoryViewModel> ClassSections { get; set; }
            = new();
    }

    public class ClassSectionHistoryViewModel
    {
        public int ClassSectionID { get; set; }
        public string Department { get; set; } = string.Empty;
        public int GradeLevel { get; set; }
        public string SectionName { get; set; } = string.Empty;
    }
}

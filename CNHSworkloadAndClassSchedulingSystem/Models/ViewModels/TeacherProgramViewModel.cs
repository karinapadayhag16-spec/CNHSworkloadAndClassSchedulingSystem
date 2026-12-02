using Microsoft.AspNetCore.Mvc.Rendering;

namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{
    public class TeacherProgramViewModel
    {
        public int? TeacherID { get; set; }
        public int? TermID { get; set; }

        public string TeacherName { get; set; } = string.Empty;

        public List<SelectListItem> Teachers { get; set; } = new();
        public List<SelectListItem> Terms { get; set; } = new();

        public List<TeacherProgramPeriodViewModel> Periods { get; set; }
            = new();
    }

    public class TeacherProgramPeriodViewModel
    {
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }

        public List<TeacherProgramCellViewModel> Cells { get; set; }
            = new();
    }

    public class TeacherProgramCellViewModel
    {
        public string Day { get; set; } = string.Empty;
        public string SubjectName { get; set; } = string.Empty;
        public string SectionName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public int GradeLevel { get; set; }
    }
}
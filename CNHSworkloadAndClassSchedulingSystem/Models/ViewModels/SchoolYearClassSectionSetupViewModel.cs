using CNHSworkloadAndClassSchedulingSystem.Models.Enums;

namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{
    public class SchoolYearClassSectionSetupViewModel
    {
        // School year being prepared
        public int SchoolYearID { get; set; }
        public string SchoolYearLabel { get; set; } = string.Empty;

        // Immediately preceding school year
        public int? PreviousSchoolYearID { get; set; }
        public string? PreviousSchoolYearLabel { get; set; }

        // Sections available from the previous school year
        public List<PreviousClassSectionOptionViewModel>
            PreviousClassSections
        { get; set; } = new();
    }

    public class PreviousClassSectionOptionViewModel
    {
        public int ClassSectionID { get; set; }

        public Department Department { get; set; }

        public int GradeLevel { get; set; }

        public string SectionName { get; set; } = string.Empty;

        // Admin selects which sections to reuse
        public bool IsSelected { get; set; }
    }
}


using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;

namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{
    public class AssignClassTimeScheduleViewModel
    {
        // School year filter
        [Required(ErrorMessage = "Please select a school year.")]
        public int? SchoolYearID { get; set; }

        public List<SelectListItem> AvailableSchoolYears { get; set; }
            = new List<SelectListItem>();

        // Department filter
        [Required(ErrorMessage = "Please select a department.")]
        public Department? Department { get; set; }

        // Time schedule template
        [Required(ErrorMessage = "Please select a time schedule.")]
        public int? TimeScheduleId { get; set; }

        public List<SelectListItem> AvailableTimeSchedules { get; set; }
            = new List<SelectListItem>();

        // Multiple selected class sections
        public List<int> SelectedClassSectionIDs { get; set; }
            = new List<int>();

        // Class sections displayed for selection
        public List<ClassSectionOptionViewModel> AvailableClassSections
        { get; set; } = new List<ClassSectionOptionViewModel>();
    }

    public class ClassSectionOptionViewModel
    {
        public int ClassSectionID { get; set; }
        public int GradeLevel { get; set; }
        public string SectionName { get; set; } = string.Empty;
        public string? AssignedTimeScheduleName { get; set; }
    }
}

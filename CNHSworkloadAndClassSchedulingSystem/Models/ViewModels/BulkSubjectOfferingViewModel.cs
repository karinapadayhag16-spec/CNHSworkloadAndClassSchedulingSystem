
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;

namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{
    public class BulkSubjectOfferingViewModel
    {
        [Required(ErrorMessage = "Please select a department.")]
        public Department? Department { get; set; }

        [Required(ErrorMessage = "Please select a grade level.")]
        [Range(7, 12)]
        public int? GradeLevel { get; set; }

        [Required(ErrorMessage = "Please select a term.")]
        public int? TermID { get; set; }

        [Required(ErrorMessage = "Please select at least one class section.")]
        [MinLength(1, ErrorMessage = "Please select at least one class section.")]
        public List<int> SelectedClassSectionIDs { get; set; } = new();

        [Required(ErrorMessage = "Please add at least one subject.")]
        [MinLength(1, ErrorMessage = "Please add at least one subject.")]
        public List<BulkSubjectOfferingItemViewModel> Subjects { get; set; } = new();

        public List<SelectListItem> Departments { get; set; } = new();

        public List<SelectListItem> GradeLevels { get; set; } = new();

        public List<SelectListItem> ClassSections { get; set; } = new();

        public List<SelectListItem> Terms { get; set; } = new();

        public List<SelectListItem> AvailableSubjects { get; set; } = new();
    }

    public class BulkSubjectOfferingItemViewModel
    {
        [Required(ErrorMessage = "Please select a subject.")]
        public int? SubjectID { get; set; }

        [Required(ErrorMessage = "Please enter the required minutes per week.")]
        [Range(1, 1800, ErrorMessage = "Minutes must be between 1 and 1800.")]
        public int RequiredMinutesPerWeek { get; set; }
    }
}

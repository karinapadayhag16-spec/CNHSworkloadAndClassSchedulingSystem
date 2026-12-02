using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;

namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{
    public class SubjectOfferingViewModel
    {
        public int SubjectOfferingID { get; set; }

        [Required(ErrorMessage = "Please select a department.")]
        public Department? Department { get; set; }

        [Required(ErrorMessage = "Please select a grade level.")]
        [Range(7, 12)]
        public int? GradeLevel { get; set; }

        [Required(ErrorMessage = "Please select a class section.")]
        public int? ClassSectionID { get; set; }

        [Required(ErrorMessage = "Please select a term.")]
        public int? TermID { get; set; }

        [Required(ErrorMessage = "Please select a subject.")]
        public int? SubjectID { get; set; }

        [Required(ErrorMessage = "Please enter the required minutes per week.")]
        [Range(1, 1800, ErrorMessage = "Minutes must be between 1 and 1800.")]
        public int RequiredMinutesPerWeek { get; set; }

        public List<SelectListItem> Departments { get; set; } = new();

        public List<SelectListItem> GradeLevels { get; set; } = new();

        public List<SelectListItem> ClassSections { get; set; } = new();

        public List<SelectListItem> Terms { get; set; } = new();

        public List<SelectListItem> Subjects { get; set; } = new();
        public bool HasSchedules { get; set; }
    }
}

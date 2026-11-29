
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;

namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{
    public class PreferredSubjectTeacherViewModel
    {
        public int PreferredSubjectTeacherID { get; set; }

        [Required(ErrorMessage = "Please select a school year.")]
        public int SchoolYearID { get; set; }

        [Required(ErrorMessage = "Please select a department.")]
        public Department? Department { get; set; }

        [Required(ErrorMessage = "Please select a grade level.")]
        [Range(7, 12)]
        public int? GradeLevel { get; set; }

        [Required(ErrorMessage = "Please select a subject.")]
        public int? SubjectID { get; set; }

        [Required(ErrorMessage = "Please select a preferred teacher.")]
        public int? TeacherID { get; set; }

        public List<SelectListItem> AvailableSchoolYears { get; set; }
            = new();

        public List<SelectListItem> AvailableSubjects { get; set; }
            = new();

        public List<SelectListItem> AvailableTeachers { get; set; }
            = new();
    }
}

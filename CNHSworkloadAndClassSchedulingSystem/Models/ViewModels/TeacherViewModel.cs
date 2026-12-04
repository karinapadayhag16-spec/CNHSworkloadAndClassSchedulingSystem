using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;

namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{
    public class TeacherViewModel
    {
        public int TeacherID { get; set; }

        [Required(ErrorMessage = "First name is required.")]
        [StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Last name is required.")]
        [StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        // Department for the teacher's school-year assignment
        [Required(ErrorMessage = "Please select a department.")]
        public Department? Department { get; set; }

        // School year for the teacher's assignment
        public int SchoolYearID { get; set; }

        // Department dropdown data
        public List<SelectListItem> Departments { get; set; } = new();

        // Selected subject areas of expertise
        public List<int> SelectedSubjectAreaIDs { get; set; } = new();

        // Available active subject areas
        public List<SelectListItem> AvailableSubjectAreas { get; set; } = new();
        public bool ConfirmPossibleDuplicate { get; set; }
    }
}
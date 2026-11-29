using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;

namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{
    public class ClassViewModel
    {
        [Required]
        public int SchoolYearID { get; set; }

        [Required]
        public Department? Department { get; set; }

        [Required]
        [Range(7, 12, ErrorMessage = "Select a valid grade level.")]
        public int GradeLevel { get; set; }
        [Required]
        [StringLength(100)]
        public string SectionName { get; set; } = string.Empty;
        public int? AdviserID { get; set; }
        // Optional time schedule assignment
        public int? TimeScheduleId { get; set; }

        // Available active time schedule templates
        public List<SelectListItem> AvailableTimeSchedules { get; set; }
            = new();
        // Dropdown data
        public List<SelectListItem> SchoolYears { get; set; } = new();
        public List<SelectListItem> Departments { get; set; } = new();
        public List<SelectListItem> GradeLevels { get; set; } = new();
        public List<SelectListItem> Advisers { get; set; } = new();
        public int ClassSectionID { get; set; }
        // Selected term for subject offering management
        public int TermID { get; set; }

        // Available terms for the selected school year
        public List<SelectListItem> Terms { get; set; } = new();
    }
}
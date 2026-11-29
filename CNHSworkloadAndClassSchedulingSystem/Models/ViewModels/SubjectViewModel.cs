
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;

namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{
    public class SubjectViewModel
    {
        public int SubjectID { get; set; }

        [Required(ErrorMessage = "Subject name is required.")]
        [StringLength(150)]
        public string SubjectName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a grade level.")]
        [Range(7, 12, ErrorMessage = "Please select a valid grade level.")]
        public int GradeLevel { get; set; }

        [Required(ErrorMessage = "Please select a subject area.")]
        [Range(1, int.MaxValue, ErrorMessage = "Please select a subject area.")]
        public int SubjectAreaID { get; set; }

        [Required(ErrorMessage = "Please select a difficulty level.")]
        public DifficultyLevel DifficultyLevel { get; set; }

        public bool IsActive { get; set; } = true;

        public List<SelectListItem> AvailableSubjectAreas { get; set; }
            = new();

        public List<SelectListItem> AvailableGradeLevels { get; set; }
            = Enumerable.Range(7, 6)
                .Select(grade => new SelectListItem
                {
                    Value = grade.ToString(),
                    Text = $"Grade {grade}"
                })
                .ToList();
        public string SubjectAreaName { get; set; } = string.Empty;
    }
}

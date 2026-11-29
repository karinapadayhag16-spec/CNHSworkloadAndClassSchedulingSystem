using System.ComponentModel.DataAnnotations;

namespace CNHSworkloadAndClassSchedulingSystem.Models.ViewModels
{
    public class SubjectAreaViewModel
    {
        public int SubjectAreaID { get; set; }

        [Required(ErrorMessage = "Subject area name is required.")]
        [StringLength(100)]
        public string SubjectAreaName { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;
    }
}

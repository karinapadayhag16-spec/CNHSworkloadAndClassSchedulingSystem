using System.ComponentModel.DataAnnotations;
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;

namespace CNHSworkloadAndClassSchedulingSystem.Models.Domain
{
    public class Subject
    {
        public int SubjectID { get; set; }

        [Required(ErrorMessage = "Subject name is required.")]
        [StringLength(150)]
        public string SubjectName { get; set; } = string.Empty;

        [Range(7, 12, ErrorMessage = "Grade level must be between 7 and 12.")]
        public int GradeLevel { get; set; }
        public int SubjectAreaID { get; set; }
        public SubjectArea SubjectArea { get; set; } = null!;
        public DifficultyLevel DifficultyLevel { get; set; }
        public bool IsActive { get; set; } = true;
        public ICollection<SubjectOffering> SubjectOfferings { get; set; }
            = new List<SubjectOffering>();
    }
}


using System.ComponentModel.DataAnnotations;

namespace CNHSworkloadAndClassSchedulingSystem.Models.Domain
{
    public class SubjectArea
    {
        public int SubjectAreaID { get; set; }

        [Required]
        [StringLength(100)]
        public string SubjectAreaName { get; set; } = string.Empty;

        public bool IsActive { get; set; } = true;

        public ICollection<Subject> Subjects { get; set; }
            = new List<Subject>();
        public ICollection<TeacherExpertise> TeacherExpertises { get; set; }
    = new List<TeacherExpertise>();
    }
}

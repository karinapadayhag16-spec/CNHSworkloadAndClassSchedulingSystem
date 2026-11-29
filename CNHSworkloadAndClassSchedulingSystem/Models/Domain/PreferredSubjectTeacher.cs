
using CNHSworkloadAndClassSchedulingSystem.Models.Enums;

namespace CNHSworkloadAndClassSchedulingSystem.Models.Domain
{
    public class PreferredSubjectTeacher
    {
        public int PreferredSubjectTeacherID { get; set; }

        public int SchoolYearID { get; set; }
        public SchoolYear SchoolYear { get; set; } = null!;

        public Department Department { get; set; }

        public int GradeLevel { get; set; }

        public int SubjectID { get; set; }
        public Subject Subject { get; set; } = null!;

        public int TeacherID { get; set; }
        public Teacher Teacher { get; set; } = null!;
        public bool IsActive { get; set; } = true;
    }
}

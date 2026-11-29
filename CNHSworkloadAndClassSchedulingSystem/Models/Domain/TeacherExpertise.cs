
namespace CNHSworkloadAndClassSchedulingSystem.Models.Domain
{
    public class TeacherExpertise
    {
        public int TeacherExpertiseID { get; set; }

        public int TeacherID { get; set; }
        public Teacher Teacher { get; set; } = null!;

        public int SubjectAreaID { get; set; }
        public SubjectArea SubjectArea { get; set; } = null!;
    }
}

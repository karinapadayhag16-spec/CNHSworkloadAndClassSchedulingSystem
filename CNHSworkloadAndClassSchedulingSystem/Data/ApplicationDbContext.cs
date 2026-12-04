using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using CNHSworkloadAndClassSchedulingSystem.Models.Domain;

namespace CNHSworkloadAndClassSchedulingSystem.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // DBSets for application entities
        public DbSet<ApplicationUser> ApplicationUsers { get; set; }
        public DbSet<SchoolYear> SchoolYears { get; set; }
        public DbSet<Term> Terms { get; set; }
        public DbSet<TimeSchedule> TimeSchedules { get; set; }
        public DbSet<TimePeriod> TimePeriods { get; set; }
        public DbSet<ClassSectionSchedule> ClassSectionSchedules { get; set; }
        public DbSet<Schedule> Schedules { get; set; }
        public DbSet<ClassSection> ClassSections { get; set; }
        public DbSet<Teacher> Teachers { get; set; }
        public DbSet<TeacherExpertise> TeacherExpertises { get; set; }
        public DbSet<TeacherSchoolYearAssignment> TeacherSchoolYearAssignments { get; set; }
        public DbSet<AncillaryDuty> AncillaryDuties { get; set; }
        public DbSet<TeacherAncillaryDuty> TeacherAncillaryDuties { get; set; }
        public DbSet<Subject> Subjects { get; set; }
        public DbSet<SubjectOffering> SubjectOfferings { get; set; }
        public DbSet<SubjectArea> SubjectAreas { get; set; }
        public DbSet<PreferredSubjectTeacher> PreferredSubjectTeachers { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            // Term - TeacherAncillaryDuty
            modelBuilder.Entity<TeacherAncillaryDuty>()
                .HasOne(d => d.Term)
                .WithMany()
                .HasForeignKey(d => d.TermID)
                .OnDelete(DeleteBehavior.Restrict);
            // TeacherSchoolYearAssignment Primary Key
            modelBuilder.Entity<TeacherSchoolYearAssignment>()
                .HasKey(a => a.TeacherAssignmentID);
            // Teacher - TeacherSchoolYearAssignment
            modelBuilder.Entity<TeacherSchoolYearAssignment>()
                .HasOne(a => a.Teacher)
                .WithMany(t => t.SchoolYearAssignments)
                .HasForeignKey(a => a.TeacherID)
                .OnDelete(DeleteBehavior.Restrict);

            // SchoolYear - TeacherSchoolYearAssignment
            modelBuilder.Entity<TeacherSchoolYearAssignment>()
                .HasOne(a => a.SchoolYear)
                .WithMany()
                .HasForeignKey(a => a.SchoolYearID)
                .OnDelete(DeleteBehavior.Restrict);

            // Prevent duplicate teacher assignments in the same school year
            modelBuilder.Entity<TeacherSchoolYearAssignment>()
                .HasIndex(a => new
                {
                    a.TeacherID,
                    a.SchoolYearID
                })
                .IsUnique();


            // TeacherSchoolYearAssignment - TeacherAncillaryDuty
            modelBuilder.Entity<TeacherAncillaryDuty>()
                .HasOne(d => d.TeacherAssignment)
                .WithMany(a => a.AncillaryDuties)
                .HasForeignKey(d => d.TeacherAssignmentID)
                .OnDelete(DeleteBehavior.Restrict);

            // AncillaryDuty - TeacherAncillaryDuty
            modelBuilder.Entity<TeacherAncillaryDuty>()
                .HasOne(d => d.AncillaryDuty)
                .WithMany(a => a.TeacherAncillaryDuties)
                .HasForeignKey(d => d.AncillaryDutyID)
                .OnDelete(DeleteBehavior.Restrict);
            
            modelBuilder.Entity<Subject>()
                .HasOne(s => s.SubjectArea)
                .WithMany(sa => sa.Subjects)
                .HasForeignKey(s => s.SubjectAreaID)
                .OnDelete(DeleteBehavior.Restrict);

            // Prevent duplicate duty assignments for the same teacher assignment
            modelBuilder.Entity<TeacherAncillaryDuty>()
                 .HasIndex(d => new
                 {
                     d.TeacherAssignmentID,
                     d.TermID,
                     d.AncillaryDutyID
                 })
                 .IsUnique()
                 .HasFilter("[IsActive] = 1");

            modelBuilder.Entity<SchoolYear>()
                .HasIndex(s => s.YearLabel)
                .IsUnique();

            modelBuilder.Entity<Term>()
                .HasIndex(t => new
                {
                    t.SchoolYearID,
                    t.TermNumber
                })
                .IsUnique();

            modelBuilder.Entity<TimePeriod>()
                 .HasIndex(t => new
                 {
                     t.TimeScheduleId,
                     t.PeriodNumber
                 })
                 .IsUnique();

            modelBuilder.Entity<TeacherExpertise>()
                .HasOne(te => te.Teacher)
                .WithMany(t => t.SubjectExpertise)
                .HasForeignKey(te => te.TeacherID)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<TeacherExpertise>()
                .HasOne(te => te.SubjectArea)
                .WithMany(sa => sa.TeacherExpertises)
                .HasForeignKey(te => te.SubjectAreaID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<TeacherExpertise>()
                .HasIndex(te => new
                {
                    te.TeacherID,
                    te.SubjectAreaID
                })
                .IsUnique();

            modelBuilder.Entity<SubjectOffering>()
                .HasOne(so => so.Subject)
                .WithMany(s => s.SubjectOfferings)
                .HasForeignKey(so => so.SubjectID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SubjectOffering>()
                .HasOne(so => so.ClassSection)
                .WithMany()
                .HasForeignKey(so => so.ClassSectionID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SubjectOffering>()
                .HasOne(so => so.Term)
                .WithMany()
                .HasForeignKey(so => so.TermID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SubjectOffering>()
                .HasIndex(so => new
                {
                    so.SubjectID,
                    so.ClassSectionID,
                    so.TermID
                })
                .IsUnique();

            modelBuilder.Entity<Schedule>()
                .HasOne(s => s.SubjectOffering)
                .WithMany()
                .HasForeignKey(s => s.SubjectOfferingID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Schedule>()
                .HasOne(s => s.Teacher)
                .WithMany()
                .HasForeignKey(s => s.TeacherID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Schedule>()
                .HasOne(s => s.TimePeriod)
                .WithMany()
                .HasForeignKey(s => s.TimePeriodID)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Schedule>()
                .HasIndex(s => new
                {
                    s.TeacherID,
                    s.TimePeriodID,
                    s.DayOfWeek,
                    s.TermID
                })
                .IsUnique();

            modelBuilder.Entity<ClassSection>()
                .HasOne(c => c.Adviser)
                .WithMany()
                .HasForeignKey(c => c.AdviserID)
                .OnDelete(DeleteBehavior.NoAction);
            // TimeSchedule - TimePeriod
            modelBuilder.Entity<TimeSchedule>()
                .HasMany(ts => ts.TimePeriods)
                .WithOne(tp => tp.TimeSchedule)
                .HasForeignKey(tp => tp.TimeScheduleId)
                .OnDelete(DeleteBehavior.Cascade);


            // TimeSchedule - Previous Version
            modelBuilder.Entity<TimeSchedule>()
                .HasOne(ts => ts.BasedOnTimeSchedule)
                .WithMany()
                .HasForeignKey(ts => ts.BasedOnTimeScheduleId)
                .OnDelete(DeleteBehavior.Restrict);


            // ClassSectionSchedule - ClassSection
            modelBuilder.Entity<ClassSectionSchedule>()
                .HasOne(css => css.ClassSection)
                .WithMany(cs => cs.ScheduleAssignments)
                .HasForeignKey(css => css.ClassSectionID)
                .OnDelete(DeleteBehavior.Restrict);


            // ClassSectionSchedule - TimeSchedule
            modelBuilder.Entity<ClassSectionSchedule>()
                .HasOne(css => css.TimeSchedule)
                .WithMany(ts => ts.ClassSectionSchedules)
                .HasForeignKey(css => css.TimeScheduleId)
                .OnDelete(DeleteBehavior.Restrict);


            // ClassSectionSchedule - Term
            modelBuilder.Entity<ClassSectionSchedule>()
                .HasOne(css => css.Term)
                .WithMany(t => t.ClassSectionSchedules)
                .HasForeignKey(css => css.TermID)
                .OnDelete(DeleteBehavior.Restrict);


            // Prevent duplicate schedule assignments
            modelBuilder.Entity<ClassSectionSchedule>()
                .HasIndex(css => new
                {
                    css.ClassSectionID,
                    css.TermID
                })
                .IsUnique();
            modelBuilder.Entity<ClassSection>()
                .HasOne(cs => cs.PreviousClassSection)
                .WithMany()
                .HasForeignKey(cs => cs.PreviousClassSectionID)
                .OnDelete(DeleteBehavior.Restrict);
            // Prevent duplicate preferred teacher assignments
            modelBuilder.Entity<PreferredSubjectTeacher>()
                .HasIndex(p => new
                {
                    p.SchoolYearID,
                    p.Department,
                    p.GradeLevel,
                    p.SubjectID
                })
                .IsUnique()
                .HasFilter("[IsActive] = 1");
            // PreferredSubjectTeacher - SchoolYear
            modelBuilder.Entity<PreferredSubjectTeacher>()
                .HasOne(p => p.SchoolYear)
                .WithMany()
                .HasForeignKey(p => p.SchoolYearID)
                .OnDelete(DeleteBehavior.Restrict);

            // PreferredSubjectTeacher - Subject
            modelBuilder.Entity<PreferredSubjectTeacher>()
                .HasOne(p => p.Subject)
                .WithMany()
                .HasForeignKey(p => p.SubjectID)
                .OnDelete(DeleteBehavior.Restrict);

            // PreferredSubjectTeacher - Teacher
            modelBuilder.Entity<PreferredSubjectTeacher>()
                .HasOne(p => p.Teacher)
                .WithMany()
                .HasForeignKey(p => p.TeacherID)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}

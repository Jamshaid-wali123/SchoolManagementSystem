
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using SchoolManagementSystem.Models;
using SchoolManagementSystem.Models.Entities;

namespace SchoolManagementSystem.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<School> Schools => Set<School>();
        public DbSet<SchoolMembership> SchoolMemberships => Set<SchoolMembership>();
        public DbSet<SchoolSetting> SchoolSettings => Set<SchoolSetting>();
        public DbSet<Student> Students => Set<Student>();
        public DbSet<SchoolClass> SchoolClasses => Set<SchoolClass>();
        public DbSet<SchoolSection> SchoolSections => Set<SchoolSection>();
        public DbSet<Attendance> Attendances => Set<Attendance>();
        public DbSet<StaffAttendance> StaffAttendances => Set<StaffAttendance>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Application User
            builder.Entity<ApplicationUser>(entity =>
            {
                entity.Property(u => u.FullName)
                    .IsRequired()
                    .HasMaxLength(150);
            });

            // School
            builder.Entity<School>(entity =>
            {
                entity.Property(s => s.Name).IsRequired().HasMaxLength(200);
                entity.Property(s => s.Code).IsRequired().HasMaxLength(50);
                entity.Property(s => s.Slug).IsRequired().HasMaxLength(100);

                entity.HasIndex(s => s.Code).IsUnique();
                entity.HasIndex(s => s.Slug).IsUnique();
            });

            // School Membership
            builder.Entity<SchoolMembership>(entity =>
            {
                entity.Property(m => m.UserId).IsRequired();
                entity.Property(m => m.Role).IsRequired().HasMaxLength(100);

                entity.HasOne(m => m.School)
                    .WithMany(s => s.Memberships)
                    .HasForeignKey(m => m.SchoolId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(m => m.User)
                    .WithMany(u => u.SchoolMemberships)
                    .HasForeignKey(m => m.UserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasIndex(m => new { m.SchoolId, m.UserId }).IsUnique();
            });

            // School Settings
            builder.Entity<SchoolSetting>(entity =>
            {
                entity.Property(s => s.Currency).IsRequired().HasMaxLength(10);
                entity.Property(s => s.TimeZone).IsRequired().HasMaxLength(100);
                entity.Property(s => s.AcademicYear).IsRequired();

                entity.Property(s => s.CreatedAtUtc)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

                entity.Property(s => s.UpdatedAtUtc)
                    .HasDefaultValueSql("CURRENT_TIMESTAMP(6)");

                entity.HasOne(s => s.School)
                    .WithOne(s => s.Settings)
                    .HasForeignKey<SchoolSetting>(s => s.SchoolId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Students
            builder.Entity<Student>(entity =>
            {
                entity.Property(s => s.AdmissionNumber).IsRequired().HasMaxLength(50);
                entity.Property(s => s.FullName).IsRequired().HasMaxLength(150);
                entity.Property(s => s.Gender).HasMaxLength(20);
                entity.Property(s => s.GuardianName).HasMaxLength(150);
                entity.Property(s => s.GuardianPhone).HasMaxLength(20);
                entity.Property(s => s.Address).HasMaxLength(300);

                entity.HasIndex(s => new { s.SchoolId, s.AdmissionNumber })
                    .IsUnique();

                entity.HasOne(s => s.School)
                    .WithMany()
                    .HasForeignKey(s => s.SchoolId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(s => s.SchoolClass)
                    .WithMany()
                    .HasForeignKey(s => s.SchoolClassId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(s => s.SchoolSection)
                    .WithMany()
                    .HasForeignKey(s => s.SchoolSectionId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // School Classes
            builder.Entity<SchoolClass>(entity =>
            {
                entity.Property(c => c.Name).IsRequired().HasMaxLength(100);
                entity.Property(c => c.Description).HasMaxLength(300);

                entity.HasIndex(c => new { c.SchoolId, c.Name }).IsUnique();

                entity.HasOne(c => c.School)
                    .WithMany()
                    .HasForeignKey(c => c.SchoolId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // School Sections
            builder.Entity<SchoolSection>(entity =>
            {
                entity.Property(s => s.Name).IsRequired().HasMaxLength(50);
                entity.Property(s => s.Description).HasMaxLength(300);

                entity.HasIndex(s => new { s.SchoolClassId, s.Name }).IsUnique();

                entity.HasOne(s => s.SchoolClass)
                    .WithMany(c => c.Sections)
                    .HasForeignKey(s => s.SchoolClassId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Student Attendance
            builder.Entity<Attendance>(entity =>
            {
                entity.Property(a => a.Status)
                    .IsRequired()
                    .HasMaxLength(20);

                entity.Property(a => a.Remarks)
                    .HasMaxLength(300);

                entity.Property(a => a.MarkedByUserId)
                    .IsRequired();

                entity.Property(a => a.AttendanceDate)
                    .HasColumnType("date");

                entity.HasIndex(a => new
                {
                    a.SchoolId,
                    a.StudentId,
                    a.AttendanceDate
                }).IsUnique();

                entity.HasOne(a => a.School)
                    .WithMany()
                    .HasForeignKey(a => a.SchoolId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.Student)
                    .WithMany()
                    .HasForeignKey(a => a.StudentId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne<ApplicationUser>()
                    .WithMany()
                    .HasForeignKey(a => a.MarkedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // Staff Attendance
            builder.Entity<StaffAttendance>(entity =>
            {
                entity.Property(a => a.StaffUserId)
                    .IsRequired();

                entity.Property(a => a.MarkedByUserId)
                    .IsRequired();

                entity.Property(a => a.Status)
                    .IsRequired()
                    .HasMaxLength(20);

                entity.Property(a => a.Remarks)
                    .HasMaxLength(300);

                entity.Property(a => a.AttendanceDate)
                    .HasColumnType("date");

                // One record per staff member per school per date
                entity.HasIndex(a => new
                {
                    a.SchoolId,
                    a.StaffUserId,
                    a.AttendanceDate
                }).IsUnique();

                entity.HasOne(a => a.School)
                    .WithMany()
                    .HasForeignKey(a => a.SchoolId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.StaffUser)
                    .WithMany()
                    .HasForeignKey(a => a.StaffUserId)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(a => a.MarkedByUser)
                    .WithMany()
                    .HasForeignKey(a => a.MarkedByUserId)
                    .OnDelete(DeleteBehavior.Restrict);
            });
        }
    }
}

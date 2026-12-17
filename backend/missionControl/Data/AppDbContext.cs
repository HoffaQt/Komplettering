using Microsoft.EntityFrameworkCore;
using MissionControl.Features.Assignments;

namespace MissionControl.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Assignment> Assignments => Set<Assignment>();
    public DbSet<Course> Courses => Set<Course>();
    public DbSet<ConsultantBooking> ConsultantBookings => Set<ConsultantBooking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Assignment>(assignment =>
        {
            assignment.Property(item => item.Name).HasMaxLength(150);
            assignment.Property(item => item.Customer).HasMaxLength(150);
            assignment.Property(item => item.SoldHours).HasPrecision(10, 2);
            assignment.Property(item => item.ContractAmountSek).HasPrecision(12, 2);
            assignment.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Assignments_SoldHours", "\"SoldHours\" > 0");
                table.HasCheckConstraint("CK_Assignments_ContractAmountSek", "\"ContractAmountSek\" >= 0");
            });
        });

        modelBuilder.Entity<Course>(course =>
        {
            course.Property(item => item.Name).HasMaxLength(150);
            course.Property(item => item.SoldHours).HasPrecision(10, 2);
            course.Property(item => item.ContractAmountSek).HasPrecision(12, 2);
            course.HasOne<Assignment>().WithMany(item => item.Courses).HasForeignKey(item => item.AssignmentId);
            course.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Courses_SoldHours", "\"SoldHours\" > 0 OR (\"IsUnallocated\" AND \"SoldHours\" = 0)");
                table.HasCheckConstraint("CK_Courses_ContractAmountSek", "\"ContractAmountSek\" >= 0");
            });
        });

        modelBuilder.Entity<ConsultantBooking>(booking =>
        {
            booking.Property(item => item.ConsultantName).HasMaxLength(150);
            booking.Property(item => item.OrderedHours).HasPrecision(10, 2);
            booking.HasOne(item => item.Course).WithMany(item => item.Bookings)
                .HasForeignKey(item => item.CourseId);
            booking.ToTable(table =>
                table.HasCheckConstraint("CK_ConsultantBookings_OrderedHours", "\"OrderedHours\" > 0"));
        });
    }
}

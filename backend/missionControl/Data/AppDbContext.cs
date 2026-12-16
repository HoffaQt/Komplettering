using Microsoft.EntityFrameworkCore;
using MissionControl.Features.Assignments;

namespace MissionControl.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Assignment> Assignments => Set<Assignment>();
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

        modelBuilder.Entity<ConsultantBooking>(booking =>
        {
            booking.Property(item => item.ConsultantName).HasMaxLength(150);
            booking.Property(item => item.OrderedHours).HasPrecision(10, 2);
            booking.HasOne<Assignment>().WithMany(item => item.Bookings)
                .HasForeignKey(item => item.AssignmentId);
            booking.ToTable(table =>
                table.HasCheckConstraint("CK_ConsultantBookings_OrderedHours", "\"OrderedHours\" > 0"));
        });
    }
}

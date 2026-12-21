using DormTickets.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DormTickets.Api.Data.Configurations;

public class TicketReportRowConfiguration : IEntityTypeConfiguration<TicketReportRow>
{
    public void Configure(EntityTypeBuilder<TicketReportRow> builder)
    {
        // The view is created by a SQL migration, not by EF.
        builder.HasNoKey();
        builder.ToView("vw_TicketReport");

        builder.Property(r => r.Title).HasMaxLength(150);
        builder.Property(r => r.Status).HasMaxLength(20);
        builder.Property(r => r.Priority).HasMaxLength(20);
        builder.Property(r => r.CreatedAt).HasColumnType("datetime2");
        builder.Property(r => r.ResolvedAt).HasColumnType("datetime2");
        builder.Property(r => r.ClosedAt).HasColumnType("datetime2");
        builder.Property(r => r.BuildingName).HasMaxLength(100);
        builder.Property(r => r.RoomNumber).HasMaxLength(10);
        builder.Property(r => r.CategoryName).HasMaxLength(50);
        builder.Property(r => r.ReporterName).HasMaxLength(101);
        builder.Property(r => r.AssigneeName).HasMaxLength(101);
        builder.Property(r => r.ResolutionHours).HasPrecision(10, 2);
    }
}

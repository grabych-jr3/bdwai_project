using DormTickets.Api.Data.Seed;
using DormTickets.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DormTickets.Api.Data.Configurations;

public class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        // The trigger itself is created by a SQL migration; EF must know it exists
        // so that it does not use OUTPUT clauses that are incompatible with triggers.
        builder.ToTable("Tickets", t =>
        {
            t.HasTrigger("trg_Tickets_StatusHistory");
            t.HasCheckConstraint("CK_Tickets_ResolvedAfterCreated", "[ResolvedAt] IS NULL OR [ResolvedAt] >= [CreatedAt]");
        });

        builder.HasKey(t => t.Id);
        builder.Property(t => t.Title).IsRequired().HasMaxLength(150);
        builder.Property(t => t.Description).IsRequired().HasMaxLength(2000);
        builder.Property(t => t.Priority).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(t => t.CreatedAt).HasColumnType("datetime2").HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(t => t.AssignedAt).HasColumnType("datetime2");
        builder.Property(t => t.ResolvedAt).HasColumnType("datetime2");
        builder.Property(t => t.ClosedAt).HasColumnType("datetime2");

        builder.HasIndex(t => t.Status);
        builder.HasIndex(t => new { t.AssigneeId, t.Status });
        builder.HasIndex(t => t.CategoryId);
        builder.HasIndex(t => t.RoomId);

        builder.HasOne(t => t.Category)
            .WithMany(c => c.Tickets)
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Room)
            .WithMany(r => r.Tickets)
            .HasForeignKey(t => t.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Reporter)
            .WithMany()
            .HasForeignKey(t => t.ReporterId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Assignee)
            .WithMany()
            .HasForeignKey(t => t.AssigneeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasData(SeedData.Tickets);
    }
}

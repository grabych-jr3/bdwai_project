using DormTickets.Api.Data.Seed;
using DormTickets.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DormTickets.Api.Data.Configurations;

public class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Number).IsRequired().HasMaxLength(10);

        builder.HasIndex(r => new { r.BuildingId, r.Number }).IsUnique();
        builder.ToTable(t => t.HasCheckConstraint("CK_Rooms_Floor", "[Floor] BETWEEN 0 AND 30"));

        builder.HasOne(r => r.Building)
            .WithMany(b => b.Rooms)
            .HasForeignKey(r => r.BuildingId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasData(SeedData.Rooms);
    }
}

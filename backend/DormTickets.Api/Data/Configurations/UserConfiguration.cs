using DormTickets.Api.Data.Seed;
using DormTickets.Api.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DormTickets.Api.Data.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.HasKey(u => u.Id);
        builder.Property(u => u.FirstName).IsRequired().HasMaxLength(50);
        builder.Property(u => u.LastName).IsRequired().HasMaxLength(50);
        builder.Property(u => u.Email).IsRequired().HasMaxLength(100);
        builder.Property(u => u.PasswordHash).IsRequired().HasMaxLength(200);
        // Default true keeps the seeded accounts approved. The sentinel is set to true as well, so that an explicit
        // IsApproved = false (self-registration) is inserted instead of being replaced by the database default.
        builder.Property(u => u.IsApproved).IsRequired().HasDefaultValue(true).HasSentinel(true);
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(20).IsRequired();

        builder.HasIndex(u => u.Email).IsUnique();
        builder.ToTable(t => t.HasCheckConstraint("CK_Users_ResidentHasRoom", "[Role] <> 'Resident' OR [RoomId] IS NOT NULL"));

        builder.HasOne(u => u.Room)
            .WithMany(r => r.Residents)
            .HasForeignKey(u => u.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasData(SeedData.Users);
    }
}

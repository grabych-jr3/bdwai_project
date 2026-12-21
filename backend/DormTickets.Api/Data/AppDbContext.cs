using DormTickets.Api.Entities;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketComment> TicketComments => Set<TicketComment>();
    public DbSet<TicketStatusHistory> TicketStatusHistory => Set<TicketStatusHistory>();

    public DbSet<TicketReportRow> TicketReport => Set<TicketReportRow>();

    /// <summary>Maps dbo.fn_AvgResolutionHours; usable only inside LINQ queries.</summary>
    public static decimal? AvgResolutionHours(int? categoryId) => throw new NotSupportedException();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        modelBuilder.HasDbFunction(typeof(AppDbContext).GetMethod(nameof(AvgResolutionHours), [typeof(int?)])!)
            .HasName("fn_AvgResolutionHours")
            .HasSchema("dbo");
    }
}

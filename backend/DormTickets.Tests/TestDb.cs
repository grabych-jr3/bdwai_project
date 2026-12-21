using DormTickets.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Tests;

internal static class TestDb
{
    /// <summary>Creates an isolated in-memory database; EnsureCreated applies the HasData seed.</summary>
    public static AppDbContext Create()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var context = new AppDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }
}

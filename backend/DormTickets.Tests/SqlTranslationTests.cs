using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Tests;

/// <summary>
/// The in-memory provider accepts queries that SQL Server cannot translate. These tests build the queries on the
/// SQL Server provider (no connection is opened) and require ToQueryString() to succeed, which forces translation.
/// </summary>
public class SqlTranslationTests : IDisposable
{
    private readonly AppDbContext _db;

    public SqlTranslationTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlServer("Server=.;Database=x;Trusted_Connection=True;TrustServerCertificate=True")
            .Options;
        _db = new AppDbContext(options);
    }

    public void Dispose() => _db.Dispose();

    [Fact]
    public void Summary_ByStatus_Translates() =>
        AssertSql(ReportQueries.ByStatus(_db.TicketReport).ToQueryString(), "GROUP BY");

    [Fact]
    public void Summary_ByBuilding_Translates() =>
        AssertSql(ReportQueries.ByBuilding(_db.TicketReport).ToQueryString(), "GROUP BY");

    [Fact]
    public void Summary_ByCategory_Translates() =>
        AssertSql(ReportQueries.ByCategory(_db).ToQueryString(), "fn_AvgResolutionHours");

    [Fact]
    public void Summary_ByStaff_Translates() =>
        AssertSql(ReportQueries.ByStaff(_db.TicketReport).ToQueryString(), "GROUP BY");

    [Fact]
    public void Rows_WithoutFilters_Translates() =>
        AssertSql(ReportQueries.Rows(_db.TicketReport, null, null, null, null).ToQueryString(), "ORDER BY");

    [Fact]
    public void Rows_WithAllFilters_Translates() =>
        AssertSql(
            ReportQueries.Rows(_db.TicketReport, 1, 2, new DateTime(2026, 1, 1), new DateTime(2026, 12, 31)).ToQueryString(),
            "WHERE");

    [Fact]
    public void Monthly_Created_Translates() =>
        AssertSql(ReportAggregations.CreatedByMonth(_db.TicketReport, 2026).ToQueryString(), "GROUP BY");

    [Fact]
    public void Monthly_Resolved_Translates() =>
        AssertSql(ReportAggregations.ResolvedByMonth(_db.TicketReport, 2026).ToQueryString(), "GROUP BY");

    [Fact]
    public void Matrix_Cells_Translates() =>
        AssertSql(ReportAggregations.BuildingCategoryCells(_db.TicketReport).ToQueryString(), "GROUP BY");

    [Fact]
    public void Matrix_Axes_Translate()
    {
        AssertSql(ReportQueries.BuildingAxis(_db).ToQueryString(), "ORDER BY");
        AssertSql(ReportQueries.CategoryAxis(_db).ToQueryString(), "ORDER BY");
    }

    [Fact]
    public void Buildings_List_Translates() =>
        AssertSql(_db.Buildings.AsNoTracking().OrderBy(b => b.Name)
            .Select(b => new BuildingDto(b.Id, b.Name, b.Address,
                b.Rooms.OrderBy(r => r.Floor).ThenBy(r => r.Number)
                    .Select(r => new RoomDto(r.Id, r.BuildingId, r.Number, r.Floor)).ToList()))
            .ToQueryString(), "ORDER BY");

    [Fact]
    public void Buildings_InUseCheck_Translates() =>
        AssertSql(_db.Rooms.Where(r => r.BuildingId == 1 && (r.Residents.Any() || r.Tickets.Any())).ToQueryString(), "EXISTS");

    [Fact]
    public void Users_Pending_Translates() =>
        AssertSql(_db.Users.AsNoTracking().Where(u => !u.IsApproved).OrderBy(u => u.Id)
            .Select(u => new UserDto(u.Id, u.FirstName + " " + u.LastName, u.Email, u.Role, u.RoomId,
                u.Room == null ? null : u.Room.Building.Name + ", pokój " + u.Room.Number, u.IsApproved))
            .ToQueryString(), "IsApproved");

    [Fact]
    public void Login_UserLookup_Translates() =>
        AssertSql(_db.Users.Include(u => u.Room).ThenInclude(r => r!.Building)
            .Where(u => u.Email.ToLower() == "a@b.pl").ToQueryString(), "LOWER");

    [Theory]
    [InlineData(UserRole.Admin, null)]
    [InlineData(UserRole.Resident, null)]
    [InlineData(UserRole.Staff, null)]
    [InlineData(UserRole.Staff, TicketScope.Mine)]
    [InlineData(UserRole.Staff, TicketScope.Available)]
    public void Tickets_List_Translates(UserRole role, TicketScope? scope)
    {
        var filter = new TicketFilter
        {
            Scope = scope,
            Status = TicketStatus.New,
            Priority = TicketPriority.Urgent,
            BuildingId = 1,
            CategoryId = 1,
            AssigneeId = 2,
            ReporterId = 5,
            Search = "kran"
        };

        AssertSql(TicketQueries.List(_db.Tickets.AsNoTracking(), filter, role, 2).ToQueryString(), "ORDER BY");
    }

    [Fact]
    public void Tickets_AvailableScope_FiltersNewUnassigned()
    {
        var sql = TicketQueries.List(_db.Tickets, new TicketFilter { Scope = TicketScope.Available }, UserRole.Staff, 2)
            .ToQueryString();

        Assert.Contains("IS NULL", sql);
    }

    private static void AssertSql(string sql, string expectedFragment)
    {
        Assert.False(string.IsNullOrWhiteSpace(sql));
        Assert.Contains(expectedFragment, sql);
    }
}

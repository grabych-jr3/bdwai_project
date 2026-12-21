using DormTickets.Api.Entities;
using DormTickets.Api.Services;

namespace DormTickets.Tests;

public class ReportAggregationTests
{
    private static TicketReportRow Row(
        int id, DateTime created, string priority = "Medium", DateTime? resolved = null, decimal? hours = null,
        int buildingId = 1, int categoryId = 1) =>
        new()
        {
            TicketId = id,
            Title = $"Zgłoszenie {id}",
            Status = resolved is null ? "New" : "Resolved",
            Priority = priority,
            CreatedAt = created,
            ResolvedAt = resolved,
            ResolutionHours = hours,
            BuildingId = buildingId,
            CategoryId = categoryId
        };

    private static readonly List<TicketReportRow> Rows =
    [
        Row(1, new DateTime(2026, 11, 3), "Urgent", new DateTime(2026, 11, 4), 24m),
        Row(2, new DateTime(2026, 11, 10), "Low", new DateTime(2026, 12, 1), 100m),
        Row(3, new DateTime(2026, 11, 20)),
        Row(4, new DateTime(2026, 12, 5), "Urgent", new DateTime(2026, 12, 6), 50m, buildingId: 2, categoryId: 2),
        Row(5, new DateTime(2025, 12, 31), "Urgent", new DateTime(2026, 1, 2), 48m),
        Row(6, new DateTime(2026, 12, 7), buildingId: 2, categoryId: 2)
    ];

    private static List<Api.Dtos.MonthlyReportRowDto> Monthly(int year = 2026) =>
        ReportAggregations.CombineMonthly(
            ReportAggregations.CreatedByMonth(Rows.AsQueryable(), year).ToList(),
            ReportAggregations.ResolvedByMonth(Rows.AsQueryable(), year).ToList());

    [Fact]
    public void Monthly_ReturnsAllTwelveMonths()
    {
        Assert.Equal(Enumerable.Range(1, 12), Monthly().Select(m => m.Month));
    }

    [Fact]
    public void Monthly_CountsCreatedAndUrgentPercent()
    {
        var november = Monthly().Single(m => m.Month == 11);

        Assert.Equal(3, november.TicketsCreated);
        Assert.Equal(33.3m, november.UrgentPercent);   // 1 urgent out of 3
    }

    [Fact]
    public void Monthly_CountsResolvedByResolutionMonthAndAveragesHours()
    {
        var months = Monthly();

        var november = months.Single(m => m.Month == 11);
        Assert.Equal(1, november.TicketsResolved);
        Assert.Equal(24m, november.AvgResolutionHours);

        var december = months.Single(m => m.Month == 12);
        Assert.Equal(2, december.TicketsResolved);       // tickets 2 and 4
        Assert.Equal(75m, december.AvgResolutionHours);  // (100 + 50) / 2
    }

    [Fact]
    public void Monthly_IgnoresTicketsOfOtherYears_AndMonthsWithoutDataAreZero()
    {
        var months = Monthly();

        // Ticket 5 was created in 2025, so it is not counted as created in 2026, but it was resolved in January 2026.
        var january = months.Single(m => m.Month == 1);
        Assert.Equal(0, january.TicketsCreated);
        Assert.Equal(1, january.TicketsResolved);

        var march = months.Single(m => m.Month == 3);
        Assert.Equal(0, march.TicketsCreated);
        Assert.Null(march.AvgResolutionHours);
        Assert.Equal(0m, march.UrgentPercent);
    }

    [Fact]
    public void Matrix_CountsTicketsPerBuildingAndCategory()
    {
        var cells = ReportAggregations.BuildingCategoryCells(Rows.AsQueryable()).ToList();

        Assert.Equal(2, cells.Count);
        Assert.Equal(4, cells.Single(c => c.BuildingId == 1 && c.CategoryId == 1).Count);
        Assert.Equal(2, cells.Single(c => c.BuildingId == 2 && c.CategoryId == 2).Count);
    }
}

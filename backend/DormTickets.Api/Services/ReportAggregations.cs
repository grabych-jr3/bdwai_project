using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;

namespace DormTickets.Api.Services;

/// <summary>
/// Aggregations over the rows of vw_TicketReport. They take an <see cref="IQueryable{T}"/>, so EF Core translates
/// the grouping to SQL (GROUP BY), while the unit tests run the very same code on an in-memory list.
/// </summary>
public static class ReportAggregations
{
    private const string UrgentPriority = "Urgent";

    public sealed record CreatedInMonth(int Month, int Created, int Urgent);

    public sealed record ResolvedInMonth(int Month, int Resolved, decimal? AvgHours);

    /// <summary>Tickets created in the given year, grouped by creation month.</summary>
    public static IQueryable<CreatedInMonth> CreatedByMonth(IQueryable<TicketReportRow> rows, int year)
    {
        var from = new DateTime(year, 1, 1);
        var to = from.AddYears(1);
        return rows
            .Where(r => r.CreatedAt >= from && r.CreatedAt < to)
            .GroupBy(r => r.CreatedAt.Month)
            .Select(g => new CreatedInMonth(g.Key, g.Count(), g.Count(r => r.Priority == UrgentPriority)));
    }

    /// <summary>Tickets resolved in the given year, grouped by resolution month, with the average resolution time.</summary>
    public static IQueryable<ResolvedInMonth> ResolvedByMonth(IQueryable<TicketReportRow> rows, int year)
    {
        var from = new DateTime(year, 1, 1);
        var to = from.AddYears(1);
        return rows
            .Where(r => r.ResolvedAt != null && r.ResolvedAt >= from && r.ResolvedAt < to)
            .GroupBy(r => r.ResolvedAt!.Value.Month)
            .Select(g => new ResolvedInMonth(g.Key, g.Count(), g.Average(r => r.ResolutionHours)));
    }

    /// <summary>Merges both groupings into the 12 months of the year (months without data have zeros).</summary>
    public static List<MonthlyReportRowDto> CombineMonthly(
        IEnumerable<CreatedInMonth> created, IEnumerable<ResolvedInMonth> resolved)
    {
        var createdByMonth = created.ToDictionary(c => c.Month);
        var resolvedByMonth = resolved.ToDictionary(r => r.Month);

        return Enumerable.Range(1, 12)
            .Select(month =>
            {
                createdByMonth.TryGetValue(month, out var c);
                resolvedByMonth.TryGetValue(month, out var r);

                var createdCount = c?.Created ?? 0;
                var urgentPercent = createdCount == 0
                    ? 0m
                    : Math.Round(c!.Urgent * 100m / createdCount, 1, MidpointRounding.AwayFromZero);
                var avgHours = r?.AvgHours is { } hours
                    ? Math.Round(hours, 2, MidpointRounding.AwayFromZero)
                    : (decimal?)null;

                return new MonthlyReportRowDto(month, createdCount, r?.Resolved ?? 0, avgHours, urgentPercent);
            })
            .ToList();
    }

    /// <summary>Number of tickets per (building, category) pair; pairs without tickets are not returned (the order is left to the caller).</summary>
    public static IQueryable<MatrixCellDto> BuildingCategoryCells(IQueryable<TicketReportRow> rows) =>
        rows
            .GroupBy(r => new { r.BuildingId, r.CategoryId })
            .Select(g => new MatrixCellDto(g.Key.BuildingId, g.Key.CategoryId, g.Count()));
}

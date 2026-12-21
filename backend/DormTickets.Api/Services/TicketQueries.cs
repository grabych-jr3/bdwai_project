using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;

namespace DormTickets.Api.Services;

/// <summary>The ticket list query as an <see cref="IQueryable{T}"/>, so it can be checked against the SQL Server provider.</summary>
public static class TicketQueries
{
    public static IQueryable<TicketListItemDto> List(
        IQueryable<Ticket> tickets, TicketFilter filter, UserRole role, int userId)
    {
        var query = tickets;

        // Ownership: a resident sees only own tickets, staff the assigned ones (or the free ones), admin everything.
        if (role == UserRole.Resident)
        {
            query = query.Where(t => t.ReporterId == userId);
        }
        else if (role == UserRole.Staff)
        {
            query = filter.Scope == TicketScope.Available
                ? query.Where(t => t.Status == TicketStatus.New && t.AssigneeId == null)
                : query.Where(t => t.AssigneeId == userId);
        }

        if (filter.Status.HasValue)
            query = query.Where(t => t.Status == filter.Status.Value);
        if (filter.Priority.HasValue)
            query = query.Where(t => t.Priority == filter.Priority.Value);
        if (filter.BuildingId.HasValue)
            query = query.Where(t => t.Room.BuildingId == filter.BuildingId.Value);
        if (filter.CategoryId.HasValue)
            query = query.Where(t => t.CategoryId == filter.CategoryId.Value);
        if (filter.AssigneeId.HasValue)
            query = query.Where(t => t.AssigneeId == filter.AssigneeId.Value);
        if (filter.ReporterId.HasValue)
            query = query.Where(t => t.ReporterId == filter.ReporterId.Value);
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = filter.Search.Trim();
            query = query.Where(t => t.Title.Contains(search) || t.Description.Contains(search));
        }

        return query
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new TicketListItemDto(
                t.Id,
                t.Title,
                t.Status,
                t.Priority,
                t.Category.Name,
                t.Room.Building.Name,
                t.Room.Number,
                t.Reporter.FirstName + " " + t.Reporter.LastName,
                t.Assignee == null ? null : t.Assignee.FirstName + " " + t.Assignee.LastName,
                t.CreatedAt));
    }
}

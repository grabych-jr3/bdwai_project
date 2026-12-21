using System.ComponentModel.DataAnnotations;

namespace DormTickets.Api.Dtos;

/// <summary>When StaffId is null the least busy staff member is chosen by the stored procedure.</summary>
public record TicketAssignDto([Range(1, int.MaxValue)] int? StaffId);

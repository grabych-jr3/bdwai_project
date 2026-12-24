using System.Data;
using DormTickets.Api.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Api.Services;

public class SqlTicketProcedures : ITicketProcedures
{
    private readonly AppDbContext _db;

    public SqlTicketProcedures(AppDbContext db)
    {
        _db = db;
    }

    public async Task AssignAsync(int ticketId, int? staffId, CancellationToken cancellationToken = default)
    {
        var staffParameter = new SqlParameter("@StaffId", SqlDbType.Int)
        {
            Value = staffId.HasValue ? staffId.Value : DBNull.Value
        };

        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"EXEC dbo.sp_AssignTicket @TicketId = {ticketId}, @StaffId = {staffParameter}",
            cancellationToken);
    }

    public async Task ResolveAsync(int ticketId, int userId, CancellationToken cancellationToken = default)
    {
        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"EXEC dbo.sp_ResolveTicket @TicketId = {ticketId}, @StaffId = {userId}",
            cancellationToken);
    }
}

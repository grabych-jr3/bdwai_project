using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DormTickets.Api.Migrations
{
    /// <summary>sp_AssignTicket also accepts tickets in the Assigned state (reassignment to another staff member).</summary>
    public partial class AllowTicketReassignment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR ALTER PROCEDURE dbo.sp_AssignTicket
                    @TicketId INT,
                    @StaffId INT = NULL
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;

                    BEGIN TRANSACTION;

                    DECLARE @Status NVARCHAR(20) = NULL;

                    SELECT @Status = Status
                    FROM dbo.Tickets WITH (UPDLOCK, HOLDLOCK)
                    WHERE Id = @TicketId;

                    IF @Status IS NULL
                        THROW 50001, N'Ticket not found.', 1;

                    IF @Status NOT IN (N'New', N'Assigned')
                        THROW 50002, N'Ticket can be assigned only when its status is New or Assigned.', 1;

                    IF @StaffId IS NOT NULL
                    BEGIN
                        IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Id = @StaffId AND Role = N'Staff')
                            THROW 50003, N'The given user is not a staff member.', 1;
                    END
                    ELSE
                    BEGIN
                        SELECT TOP (1) @StaffId = u.Id
                        FROM dbo.Users AS u
                        WHERE u.Role = N'Staff'
                        ORDER BY
                            (SELECT COUNT(*)
                             FROM dbo.Tickets AS t
                             WHERE t.AssigneeId = u.Id AND t.Status IN (N'Assigned', N'InProgress')),
                            u.Id;

                        IF @StaffId IS NULL
                            THROW 50004, N'No staff members available.', 1;
                    END

                    UPDATE dbo.Tickets
                    SET AssigneeId = @StaffId,
                        Status = N'Assigned',
                        AssignedAt = SYSUTCDATETIME()
                    WHERE Id = @TicketId;

                    COMMIT TRANSACTION;

                    SELECT @StaffId AS AssigneeId;
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Restores the version created by AddDatabaseObjects (only tickets in the New state can be assigned).
            migrationBuilder.Sql("""
                CREATE OR ALTER PROCEDURE dbo.sp_AssignTicket
                    @TicketId INT,
                    @StaffId INT = NULL
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;

                    BEGIN TRANSACTION;

                    DECLARE @Status NVARCHAR(20) = NULL;

                    SELECT @Status = Status
                    FROM dbo.Tickets WITH (UPDLOCK, HOLDLOCK)
                    WHERE Id = @TicketId;

                    IF @Status IS NULL
                        THROW 50001, N'Ticket not found.', 1;

                    IF @Status <> N'New'
                        THROW 50002, N'Ticket can be assigned only when its status is New.', 1;

                    IF @StaffId IS NOT NULL
                    BEGIN
                        IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Id = @StaffId AND Role = N'Staff')
                            THROW 50003, N'The given user is not a staff member.', 1;
                    END
                    ELSE
                    BEGIN
                        SELECT TOP (1) @StaffId = u.Id
                        FROM dbo.Users AS u
                        WHERE u.Role = N'Staff'
                        ORDER BY
                            (SELECT COUNT(*)
                             FROM dbo.Tickets AS t
                             WHERE t.AssigneeId = u.Id AND t.Status IN (N'Assigned', N'InProgress')),
                            u.Id;

                        IF @StaffId IS NULL
                            THROW 50004, N'No staff members available.', 1;
                    END

                    UPDATE dbo.Tickets
                    SET AssigneeId = @StaffId,
                        Status = N'Assigned',
                        AssignedAt = SYSUTCDATETIME()
                    WHERE Id = @TicketId;

                    COMMIT TRANSACTION;

                    SELECT @StaffId AS AssigneeId;
                END
                """);
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DormTickets.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDatabaseObjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE FUNCTION dbo.fn_AvgResolutionHours(@CategoryId INT = NULL)
                RETURNS DECIMAL(10,2)
                AS
                BEGIN
                    DECLARE @Result DECIMAL(10,2);

                    SELECT @Result = CAST(AVG(DATEDIFF(MINUTE, t.CreatedAt, t.ResolvedAt) / 60.0) AS DECIMAL(10,2))
                    FROM dbo.Tickets AS t
                    WHERE t.ResolvedAt IS NOT NULL
                      AND (@CategoryId IS NULL OR t.CategoryId = @CategoryId);

                    RETURN @Result;
                END
                """);

            migrationBuilder.Sql("""
                CREATE VIEW dbo.vw_TicketReport
                AS
                SELECT
                    t.Id AS TicketId,
                    t.Title,
                    t.Status,
                    t.Priority,
                    t.CreatedAt,
                    t.ResolvedAt,
                    t.ClosedAt,
                    b.Id AS BuildingId,
                    b.Name AS BuildingName,
                    r.Number AS RoomNumber,
                    c.Id AS CategoryId,
                    c.Name AS CategoryName,
                    CONCAT(rep.FirstName, N' ', rep.LastName) AS ReporterName,
                    a.Id AS AssigneeId,
                    CASE WHEN a.Id IS NULL THEN NULL ELSE CONCAT(a.FirstName, N' ', a.LastName) END AS AssigneeName,
                    CASE
                        WHEN t.ResolvedAt IS NULL THEN CAST(NULL AS DECIMAL(10,2))
                        ELSE CAST(DATEDIFF(MINUTE, t.CreatedAt, t.ResolvedAt) / 60.0 AS DECIMAL(10,2))
                    END AS ResolutionHours
                FROM dbo.Tickets AS t
                INNER JOIN dbo.Rooms AS r ON r.Id = t.RoomId
                INNER JOIN dbo.Buildings AS b ON b.Id = r.BuildingId
                INNER JOIN dbo.Categories AS c ON c.Id = t.CategoryId
                INNER JOIN dbo.Users AS rep ON rep.Id = t.ReporterId
                LEFT JOIN dbo.Users AS a ON a.Id = t.AssigneeId
                """);

            migrationBuilder.Sql("""
                CREATE TRIGGER dbo.trg_Tickets_StatusHistory
                ON dbo.Tickets
                AFTER INSERT, UPDATE
                AS
                BEGIN
                    SET NOCOUNT ON;

                    INSERT INTO dbo.TicketStatusHistory (TicketId, OldStatus, NewStatus, ChangedAt)
                    SELECT i.Id, d.Status, i.Status, SYSUTCDATETIME()
                    FROM inserted AS i
                    LEFT JOIN deleted AS d ON d.Id = i.Id
                    WHERE d.Id IS NULL OR d.Status <> i.Status;
                END
                """);

            migrationBuilder.Sql("""
                CREATE PROCEDURE dbo.sp_AssignTicket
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

            migrationBuilder.Sql("""
                CREATE PROCEDURE dbo.sp_CloseTicket
                    @TicketId INT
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

                    IF @Status <> N'Resolved'
                        THROW 50005, N'Ticket can be closed only when its status is Resolved.', 1;

                    UPDATE dbo.Tickets
                    SET Status = N'Closed',
                        ClosedAt = SYSUTCDATETIME()
                    WHERE Id = @TicketId;

                    COMMIT TRANSACTION;
                END
                """);

            // Seeded tickets were inserted before the trigger existed: record their initial status.
            migrationBuilder.Sql("""
                INSERT INTO dbo.TicketStatusHistory (TicketId, OldStatus, NewStatus, ChangedAt)
                SELECT Id, NULL, Status, CreatedAt
                FROM dbo.Tickets
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DELETE FROM dbo.TicketStatusHistory");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_CloseTicket");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_AssignTicket");
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS dbo.trg_Tickets_StatusHistory");
            migrationBuilder.Sql("DROP VIEW IF EXISTS dbo.vw_TicketReport");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS dbo.fn_AvgResolutionHours");
        }
    }
}

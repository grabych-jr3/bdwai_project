using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DormTickets.Api.Migrations
{
    /// <summary>Removes the Closed status: sp_CloseTicket is replaced by sp_ResolveTicket and ClosedAt is dropped.</summary>
    public partial class RemoveClosedStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Closed tickets become Resolved. The trigger logs that change, so the history rows that mention
            // Closed are removed afterwards.
            migrationBuilder.Sql("UPDATE dbo.Tickets SET Status = N'Resolved' WHERE Status = N'Closed'");
            migrationBuilder.Sql("DELETE FROM dbo.TicketStatusHistory WHERE NewStatus = N'Closed' OR OldStatus = N'Closed'");

            // A ticket whose history started as Closed (the seeded one) would be left without a Resolved entry.
            migrationBuilder.Sql("""
                INSERT INTO dbo.TicketStatusHistory (TicketId, OldStatus, NewStatus, ChangedAt)
                SELECT t.Id, NULL, N'Resolved', COALESCE(t.ResolvedAt, t.CreatedAt)
                FROM dbo.Tickets AS t
                WHERE t.Status = N'Resolved'
                  AND NOT EXISTS (SELECT 1 FROM dbo.TicketStatusHistory AS h
                                  WHERE h.TicketId = t.Id AND h.NewStatus = N'Resolved')
                """);

            // The view must stop referencing ClosedAt before the column is dropped.
            migrationBuilder.Sql("""
                CREATE OR ALTER VIEW dbo.vw_TicketReport
                AS
                SELECT
                    t.Id AS TicketId,
                    t.Title,
                    t.Status,
                    t.Priority,
                    t.CreatedAt,
                    t.ResolvedAt,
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

            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_CloseTicket");

            migrationBuilder.Sql("""
                CREATE PROCEDURE dbo.sp_ResolveTicket
                    @TicketId INT,
                    @StaffId INT
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;

                    BEGIN TRANSACTION;

                    DECLARE @Status NVARCHAR(20) = NULL;
                    DECLARE @AssigneeId INT = NULL;

                    SELECT @Status = Status, @AssigneeId = AssigneeId
                    FROM dbo.Tickets WITH (UPDLOCK, HOLDLOCK)
                    WHERE Id = @TicketId;

                    IF @Status IS NULL
                        THROW 50001, N'Ticket not found.', 1;

                    IF @Status <> N'InProgress'
                        THROW 50005, N'Ticket can be resolved only when its status is InProgress.', 1;

                    IF ISNULL(@AssigneeId, 0) <> ISNULL(@StaffId, -1)
                       AND NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Id = @StaffId AND Role = N'Admin')
                        THROW 50006, N'Only the assignee or an administrator can resolve the ticket.', 1;

                    UPDATE dbo.Tickets
                    SET Status = N'Resolved',
                        ResolvedAt = SYSUTCDATETIME()
                    WHERE Id = @TicketId;

                    COMMIT TRANSACTION;
                END
                """);

            migrationBuilder.DropColumn(
                name: "ClosedAt",
                table: "Tickets");

            migrationBuilder.UpdateData(
                table: "Tickets",
                keyColumn: "Id",
                keyValue: 9,
                column: "Status",
                value: "Resolved");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Data cannot be fully restored: apart from the seeded ticket, tickets that were Closed stay Resolved,
            // their ClosedAt values are empty and the removed history rows do not come back.
            migrationBuilder.AddColumn<DateTime>(
                name: "ClosedAt",
                table: "Tickets",
                type: "datetime2",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Tickets",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "ClosedAt", "Status" },
                values: new object[] { new DateTime(2026, 12, 6, 9, 0, 0, 0, DateTimeKind.Unspecified), "Closed" });

            migrationBuilder.Sql("""
                CREATE OR ALTER VIEW dbo.vw_TicketReport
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

            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS dbo.sp_ResolveTicket");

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
        }
    }
}

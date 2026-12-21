using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DormTickets.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddUserPasswordHash : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PasswordHash",
                table: "Users",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 1,
                column: "PasswordHash",
                value: "AQAAAAIAAYagAAAAEDBa90nFPLb6giQ2OZCJIeBdtSsT4FNdDqKRFU+udzLgJVjmgP+JLucgKF9i88slrA==");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 2,
                column: "PasswordHash",
                value: "AQAAAAIAAYagAAAAEDBa90nFPLb6giQ2OZCJIeBdtSsT4FNdDqKRFU+udzLgJVjmgP+JLucgKF9i88slrA==");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 3,
                column: "PasswordHash",
                value: "AQAAAAIAAYagAAAAEDBa90nFPLb6giQ2OZCJIeBdtSsT4FNdDqKRFU+udzLgJVjmgP+JLucgKF9i88slrA==");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 4,
                column: "PasswordHash",
                value: "AQAAAAIAAYagAAAAEDBa90nFPLb6giQ2OZCJIeBdtSsT4FNdDqKRFU+udzLgJVjmgP+JLucgKF9i88slrA==");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 5,
                column: "PasswordHash",
                value: "AQAAAAIAAYagAAAAEDBa90nFPLb6giQ2OZCJIeBdtSsT4FNdDqKRFU+udzLgJVjmgP+JLucgKF9i88slrA==");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 6,
                column: "PasswordHash",
                value: "AQAAAAIAAYagAAAAEDBa90nFPLb6giQ2OZCJIeBdtSsT4FNdDqKRFU+udzLgJVjmgP+JLucgKF9i88slrA==");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 7,
                column: "PasswordHash",
                value: "AQAAAAIAAYagAAAAEDBa90nFPLb6giQ2OZCJIeBdtSsT4FNdDqKRFU+udzLgJVjmgP+JLucgKF9i88slrA==");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 8,
                column: "PasswordHash",
                value: "AQAAAAIAAYagAAAAEDBa90nFPLb6giQ2OZCJIeBdtSsT4FNdDqKRFU+udzLgJVjmgP+JLucgKF9i88slrA==");

            migrationBuilder.UpdateData(
                table: "Users",
                keyColumn: "Id",
                keyValue: 9,
                column: "PasswordHash",
                value: "AQAAAAIAAYagAAAAEDBa90nFPLb6giQ2OZCJIeBdtSsT4FNdDqKRFU+udzLgJVjmgP+JLucgKF9i88slrA==");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PasswordHash",
                table: "Users");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace DormTickets.Api.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Buildings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Address = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Buildings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Rooms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BuildingId = table.Column<int>(type: "int", nullable: false),
                    Number = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Floor = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rooms", x => x.Id);
                    table.CheckConstraint("CK_Rooms_Floor", "[Floor] BETWEEN 0 AND 30");
                    table.ForeignKey(
                        name: "FK_Rooms_Buildings_BuildingId",
                        column: x => x.BuildingId,
                        principalTable: "Buildings",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FirstName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    LastName = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Role = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RoomId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                    table.CheckConstraint("CK_Users_ResidentHasRoom", "[Role] <> 'Resident' OR [RoomId] IS NOT NULL");
                    table.ForeignKey(
                        name: "FK_Users_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Tickets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CategoryId = table.Column<int>(type: "int", nullable: false),
                    RoomId = table.Column<int>(type: "int", nullable: false),
                    ReporterId = table.Column<int>(type: "int", nullable: false),
                    AssigneeId = table.Column<int>(type: "int", nullable: true),
                    Priority = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    AssignedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ClosedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tickets", x => x.Id);
                    table.CheckConstraint("CK_Tickets_ResolvedAfterCreated", "[ResolvedAt] IS NULL OR [ResolvedAt] >= [CreatedAt]");
                    table.ForeignKey(
                        name: "FK_Tickets_Categories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "Categories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Tickets_Rooms_RoomId",
                        column: x => x.RoomId,
                        principalTable: "Rooms",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Tickets_Users_AssigneeId",
                        column: x => x.AssigneeId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Tickets_Users_ReporterId",
                        column: x => x.ReporterId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TicketComments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TicketId = table.Column<int>(type: "int", nullable: false),
                    AuthorId = table.Column<int>(type: "int", nullable: false),
                    Content = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TicketComments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TicketComments_Tickets_TicketId",
                        column: x => x.TicketId,
                        principalTable: "Tickets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_TicketComments_Users_AuthorId",
                        column: x => x.AuthorId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TicketStatusHistory",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TicketId = table.Column<int>(type: "int", nullable: false),
                    OldStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    NewStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ChangedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "SYSUTCDATETIME()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TicketStatusHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TicketStatusHistory_Tickets_TicketId",
                        column: x => x.TicketId,
                        principalTable: "Tickets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Buildings",
                columns: new[] { "Id", "Address", "Name" },
                values: new object[,]
                {
                    { 1, "al. 3 Maja 5, 30-062 Kraków", "Akademik Żaczek" },
                    { 2, "ul. Piastowska 47, 30-067 Kraków", "Akademik Bratniak" }
                });

            migrationBuilder.InsertData(
                table: "Categories",
                columns: new[] { "Id", "Name" },
                values: new object[,]
                {
                    { 1, "Hydraulika" },
                    { 2, "Elektryka" },
                    { 3, "Internet" },
                    { 4, "Meble" },
                    { 5, "Sprzątanie" },
                    { 6, "Inne" }
                });

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "Email", "FirstName", "LastName", "Role", "RoomId" },
                values: new object[,]
                {
                    { 1, "anna.kowalska@uken-akademik.pl", "Anna", "Kowalska", "Admin", null },
                    { 2, "piotr.nowak@uken-akademik.pl", "Piotr", "Nowak", "Staff", null },
                    { 3, "marek.wisniewski@uken-akademik.pl", "Marek", "Wiśniewski", "Staff", null },
                    { 4, "ewa.zielinska@uken-akademik.pl", "Ewa", "Zielińska", "Staff", null }
                });

            migrationBuilder.InsertData(
                table: "Rooms",
                columns: new[] { "Id", "BuildingId", "Floor", "Number" },
                values: new object[,]
                {
                    { 1, 1, 1, "101" },
                    { 2, 1, 1, "102" },
                    { 3, 1, 2, "205" },
                    { 4, 2, 0, "12" },
                    { 5, 2, 1, "104" },
                    { 6, 2, 3, "301" }
                });

            migrationBuilder.InsertData(
                table: "Users",
                columns: new[] { "Id", "Email", "FirstName", "LastName", "Role", "RoomId" },
                values: new object[,]
                {
                    { 5, "jakub.lewandowski@uken-akademik.pl", "Jakub", "Lewandowski", "Resident", 1 },
                    { 6, "katarzyna.wojcik@uken-akademik.pl", "Katarzyna", "Wójcik", "Resident", 2 },
                    { 7, "michal.kaminski@uken-akademik.pl", "Michał", "Kamiński", "Resident", 3 },
                    { 8, "natalia.dabrowska@uken-akademik.pl", "Natalia", "Dąbrowska", "Resident", 4 },
                    { 9, "tomasz.szymanski@uken-akademik.pl", "Tomasz", "Szymański", "Resident", 6 }
                });

            migrationBuilder.InsertData(
                table: "Tickets",
                columns: new[] { "Id", "AssignedAt", "AssigneeId", "CategoryId", "ClosedAt", "CreatedAt", "Description", "Priority", "ReporterId", "ResolvedAt", "RoomId", "Status", "Title" },
                values: new object[,]
                {
                    { 1, null, null, 1, null, new DateTime(2026, 12, 18, 8, 15, 0, 0, DateTimeKind.Unspecified), "Kran w umywalce cieknie od kilku dni, woda kapie nawet po zakręceniu.", "Medium", 5, null, 1, "New", "Cieknący kran w łazience" },
                    { 2, null, null, 6, null, new DateTime(2026, 12, 20, 7, 40, 0, 0, DateTimeKind.Unspecified), "Grzejnik jest zimny od wczoraj, w pokoju jest bardzo chłodno.", "Urgent", 9, null, 6, "New", "Brak ogrzewania w pokoju" },
                    { 3, new DateTime(2026, 12, 17, 11, 30, 0, 0, DateTimeKind.Unspecified), 2, 2, null, new DateTime(2026, 12, 17, 9, 0, 0, 0, DateTimeKind.Unspecified), "Gniazdko przy biurku iskrzy i nie działa. Proszę o szybką wymianę.", "Urgent", 6, null, 2, "Assigned", "Przepalone gniazdko przy biurku" },
                    { 4, new DateTime(2026, 12, 17, 8, 45, 0, 0, DateTimeKind.Unspecified), 3, 4, null, new DateTime(2026, 12, 16, 14, 20, 0, 0, DateTimeKind.Unspecified), "Oparcie krzesła jest obluzowane i grozi złamaniem.", "Low", 7, null, 3, "Assigned", "Zepsute krzesło biurkowe" },
                    { 5, new DateTime(2026, 12, 15, 12, 0, 0, 0, DateTimeKind.Unspecified), 4, 3, null, new DateTime(2026, 12, 15, 10, 10, 0, 0, DateTimeKind.Unspecified), "Gniazdo sieciowe w pokoju nie działa, kabel jest sprawny.", "Medium", 8, null, 4, "InProgress", "Brak internetu w pokoju" },
                    { 6, new DateTime(2026, 12, 15, 7, 30, 0, 0, DateTimeKind.Unspecified), 2, 1, null, new DateTime(2026, 12, 14, 18, 5, 0, 0, DateTimeKind.Unspecified), "Woda w prysznicu nie spływa, po prysznicu stoi kilka centymetrów wody.", "Medium", 7, null, 3, "InProgress", "Zatkany odpływ prysznica" },
                    { 7, new DateTime(2026, 12, 11, 8, 0, 0, 0, DateTimeKind.Unspecified), 3, 2, null, new DateTime(2026, 12, 10, 19, 0, 0, 0, DateTimeKind.Unspecified), "Na piętrze przy pokoju 104 nie świeci się lampa na korytarzu.", "Low", 8, new DateTime(2026, 12, 11, 13, 30, 0, 0, DateTimeKind.Unspecified), 5, "Resolved", "Przepalona żarówka na korytarzu" },
                    { 8, new DateTime(2026, 12, 12, 10, 15, 0, 0, DateTimeKind.Unspecified), 4, 5, null, new DateTime(2026, 12, 12, 9, 30, 0, 0, DateTimeKind.Unspecified), "Wspólna kuchnia nie była sprzątana od tygodnia, w koszu zalegają odpady.", "Medium", 5, new DateTime(2026, 12, 13, 9, 0, 0, 0, DateTimeKind.Unspecified), 1, "Resolved", "Zabrudzona kuchnia na piętrze" },
                    { 9, new DateTime(2026, 12, 3, 14, 0, 0, 0, DateTimeKind.Unspecified), 3, 4, new DateTime(2026, 12, 6, 9, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2026, 12, 3, 12, 0, 0, 0, DateTimeKind.Unspecified), "Drzwi szafy wypadły z zawiasów i nie da się ich zamknąć.", "Low", 6, new DateTime(2026, 12, 5, 10, 0, 0, 0, DateTimeKind.Unspecified), 2, "Closed", "Uszkodzona szafa w pokoju" },
                    { 10, null, null, 6, null, new DateTime(2026, 12, 9, 16, 45, 0, 0, DateTimeKind.Unspecified), "Chciałbym, aby w pokoju zamontowano telewizor z dostępem do kanałów sportowych.", "Low", 9, null, 6, "Rejected", "Prośba o nowy telewizor" }
                });

            migrationBuilder.InsertData(
                table: "TicketComments",
                columns: new[] { "Id", "AuthorId", "Content", "CreatedAt", "TicketId" },
                values: new object[,]
                {
                    { 1, 2, "Przyjąłem zgłoszenie, przyjdę jutro rano z nowym gniazdkiem.", new DateTime(2026, 12, 17, 12, 0, 0, 0, DateTimeKind.Unspecified), 3 },
                    { 2, 6, "Dziękuję, będę w pokoju do 10:00.", new DateTime(2026, 12, 17, 12, 30, 0, 0, DateTimeKind.Unspecified), 3 },
                    { 3, 4, "Sprawdziłam port, problem jest po stronie przełącznika na piętrze.", new DateTime(2026, 12, 15, 14, 0, 0, 0, DateTimeKind.Unspecified), 5 },
                    { 4, 8, "Czy wiadomo, kiedy internet zostanie przywrócony?", new DateTime(2026, 12, 16, 8, 0, 0, 0, DateTimeKind.Unspecified), 5 },
                    { 5, 2, "Odpływ udrożniony częściowo, potrzebna będzie jeszcze spirala.", new DateTime(2026, 12, 15, 9, 0, 0, 0, DateTimeKind.Unspecified), 6 },
                    { 6, 3, "Wymieniono żarówkę na nową, lampa działa.", new DateTime(2026, 12, 11, 13, 30, 0, 0, DateTimeKind.Unspecified), 7 },
                    { 7, 3, "Zawiasy wymienione, drzwi szafy działają poprawnie.", new DateTime(2026, 12, 5, 10, 0, 0, 0, DateTimeKind.Unspecified), 9 },
                    { 8, 1, "Zgłoszenie odrzucone – telewizory nie należą do wyposażenia pokoi.", new DateTime(2026, 12, 10, 8, 30, 0, 0, DateTimeKind.Unspecified), 10 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Buildings_Name",
                table: "Buildings",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Categories_Name",
                table: "Categories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Rooms_BuildingId_Number",
                table: "Rooms",
                columns: new[] { "BuildingId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TicketComments_AuthorId",
                table: "TicketComments",
                column: "AuthorId");

            migrationBuilder.CreateIndex(
                name: "IX_TicketComments_TicketId",
                table: "TicketComments",
                column: "TicketId");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_AssigneeId_Status",
                table: "Tickets",
                columns: new[] { "AssigneeId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_CategoryId",
                table: "Tickets",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_ReporterId",
                table: "Tickets",
                column: "ReporterId");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_RoomId",
                table: "Tickets",
                column: "RoomId");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_Status",
                table: "Tickets",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_TicketStatusHistory_TicketId",
                table: "TicketStatusHistory",
                column: "TicketId");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_RoomId",
                table: "Users",
                column: "RoomId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TicketComments");

            migrationBuilder.DropTable(
                name: "TicketStatusHistory");

            migrationBuilder.DropTable(
                name: "Tickets");

            migrationBuilder.DropTable(
                name: "Categories");

            migrationBuilder.DropTable(
                name: "Users");

            migrationBuilder.DropTable(
                name: "Rooms");

            migrationBuilder.DropTable(
                name: "Buildings");
        }
    }
}

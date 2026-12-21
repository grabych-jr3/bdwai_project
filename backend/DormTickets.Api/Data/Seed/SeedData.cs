using DormTickets.Api.Entities;

namespace DormTickets.Api.Data.Seed;

public static class SeedData
{
    /// <summary>Demo password of every seeded user: Haslo123! (ASP.NET Core Identity PasswordHasher hash, fixed so that HasData stays deterministic).</summary>
    public const string DemoPasswordHash = "AQAAAAIAAYagAAAAEDBa90nFPLb6giQ2OZCJIeBdtSsT4FNdDqKRFU+udzLgJVjmgP+JLucgKF9i88slrA==";

    public static readonly Building[] Buildings =
    [
        new() { Id = 1, Name = "Akademik Żaczek", Address = "al. 3 Maja 5, 30-062 Kraków" },
        new() { Id = 2, Name = "Akademik Bratniak", Address = "ul. Piastowska 47, 30-067 Kraków" }
    ];

    public static readonly Room[] Rooms =
    [
        new() { Id = 1, BuildingId = 1, Number = "101", Floor = 1 },
        new() { Id = 2, BuildingId = 1, Number = "102", Floor = 1 },
        new() { Id = 3, BuildingId = 1, Number = "205", Floor = 2 },
        new() { Id = 4, BuildingId = 2, Number = "12", Floor = 0 },
        new() { Id = 5, BuildingId = 2, Number = "104", Floor = 1 },
        new() { Id = 6, BuildingId = 2, Number = "301", Floor = 3 }
    ];

    public static readonly Category[] Categories =
    [
        new() { Id = 1, Name = "Hydraulika" },
        new() { Id = 2, Name = "Elektryka" },
        new() { Id = 3, Name = "Internet" },
        new() { Id = 4, Name = "Meble" },
        new() { Id = 5, Name = "Sprzątanie" },
        new() { Id = 6, Name = "Inne" }
    ];

    public static readonly User[] Users =
    [
        new() { Id = 1, FirstName = "Anna", LastName = "Kowalska", Email = "anna.kowalska@uken-akademik.pl", PasswordHash = DemoPasswordHash, Role = UserRole.Admin },
        new() { Id = 2, FirstName = "Piotr", LastName = "Nowak", Email = "piotr.nowak@uken-akademik.pl", PasswordHash = DemoPasswordHash, Role = UserRole.Staff },
        new() { Id = 3, FirstName = "Marek", LastName = "Wiśniewski", Email = "marek.wisniewski@uken-akademik.pl", PasswordHash = DemoPasswordHash, Role = UserRole.Staff },
        new() { Id = 4, FirstName = "Ewa", LastName = "Zielińska", Email = "ewa.zielinska@uken-akademik.pl", PasswordHash = DemoPasswordHash, Role = UserRole.Staff },
        new() { Id = 5, FirstName = "Jakub", LastName = "Lewandowski", Email = "jakub.lewandowski@uken-akademik.pl", PasswordHash = DemoPasswordHash, Role = UserRole.Resident, RoomId = 1 },
        new() { Id = 6, FirstName = "Katarzyna", LastName = "Wójcik", Email = "katarzyna.wojcik@uken-akademik.pl", PasswordHash = DemoPasswordHash, Role = UserRole.Resident, RoomId = 2 },
        new() { Id = 7, FirstName = "Michał", LastName = "Kamiński", Email = "michal.kaminski@uken-akademik.pl", PasswordHash = DemoPasswordHash, Role = UserRole.Resident, RoomId = 3 },
        new() { Id = 8, FirstName = "Natalia", LastName = "Dąbrowska", Email = "natalia.dabrowska@uken-akademik.pl", PasswordHash = DemoPasswordHash, Role = UserRole.Resident, RoomId = 4 },
        new() { Id = 9, FirstName = "Tomasz", LastName = "Szymański", Email = "tomasz.szymanski@uken-akademik.pl", PasswordHash = DemoPasswordHash, Role = UserRole.Resident, RoomId = 6 }
    ];

    // Values are UTC; Kind is left unspecified so EF emits plain datetime2 literals.
    private static DateTime Utc(int day, int hour, int minute) =>
        new(2026, 12, day, hour, minute, 0, DateTimeKind.Unspecified);

    public static readonly Ticket[] Tickets =
    [
        // New (no assignee)
        new()
        {
            Id = 1, Title = "Cieknący kran w łazience", Description = "Kran w umywalce cieknie od kilku dni, woda kapie nawet po zakręceniu.",
            CategoryId = 1, RoomId = 1, ReporterId = 5, Priority = TicketPriority.Medium, Status = TicketStatus.New,
            CreatedAt = Utc(18, 8, 15)
        },
        new()
        {
            Id = 2, Title = "Brak ogrzewania w pokoju", Description = "Grzejnik jest zimny od wczoraj, w pokoju jest bardzo chłodno.",
            CategoryId = 6, RoomId = 6, ReporterId = 9, Priority = TicketPriority.Urgent, Status = TicketStatus.New,
            CreatedAt = Utc(20, 7, 40)
        },
        // Assigned
        new()
        {
            Id = 3, Title = "Przepalone gniazdko przy biurku", Description = "Gniazdko przy biurku iskrzy i nie działa. Proszę o szybką wymianę.",
            CategoryId = 2, RoomId = 2, ReporterId = 6, AssigneeId = 2, Priority = TicketPriority.Urgent, Status = TicketStatus.Assigned,
            CreatedAt = Utc(17, 9, 0), AssignedAt = Utc(17, 11, 30)
        },
        new()
        {
            Id = 4, Title = "Zepsute krzesło biurkowe", Description = "Oparcie krzesła jest obluzowane i grozi złamaniem.",
            CategoryId = 4, RoomId = 3, ReporterId = 7, AssigneeId = 3, Priority = TicketPriority.Low, Status = TicketStatus.Assigned,
            CreatedAt = Utc(16, 14, 20), AssignedAt = Utc(17, 8, 45)
        },
        // InProgress
        new()
        {
            Id = 5, Title = "Brak internetu w pokoju", Description = "Gniazdo sieciowe w pokoju nie działa, kabel jest sprawny.",
            CategoryId = 3, RoomId = 4, ReporterId = 8, AssigneeId = 4, Priority = TicketPriority.Medium, Status = TicketStatus.InProgress,
            CreatedAt = Utc(15, 10, 10), AssignedAt = Utc(15, 12, 0)
        },
        new()
        {
            Id = 6, Title = "Zatkany odpływ prysznica", Description = "Woda w prysznicu nie spływa, po prysznicu stoi kilka centymetrów wody.",
            CategoryId = 1, RoomId = 3, ReporterId = 7, AssigneeId = 2, Priority = TicketPriority.Medium, Status = TicketStatus.InProgress,
            CreatedAt = Utc(14, 18, 5), AssignedAt = Utc(15, 7, 30)
        },
        // Resolved
        new()
        {
            Id = 7, Title = "Przepalona żarówka na korytarzu", Description = "Na piętrze przy pokoju 104 nie świeci się lampa na korytarzu.",
            CategoryId = 2, RoomId = 5, ReporterId = 8, AssigneeId = 3, Priority = TicketPriority.Low, Status = TicketStatus.Resolved,
            CreatedAt = Utc(10, 19, 0), AssignedAt = Utc(11, 8, 0), ResolvedAt = Utc(11, 13, 30)
        },
        new()
        {
            Id = 8, Title = "Zabrudzona kuchnia na piętrze", Description = "Wspólna kuchnia nie była sprzątana od tygodnia, w koszu zalegają odpady.",
            CategoryId = 5, RoomId = 1, ReporterId = 5, AssigneeId = 4, Priority = TicketPriority.Medium, Status = TicketStatus.Resolved,
            CreatedAt = Utc(12, 9, 30), AssignedAt = Utc(12, 10, 15), ResolvedAt = Utc(13, 9, 0)
        },
        // Closed
        new()
        {
            Id = 9, Title = "Uszkodzona szafa w pokoju", Description = "Drzwi szafy wypadły z zawiasów i nie da się ich zamknąć.",
            CategoryId = 4, RoomId = 2, ReporterId = 6, AssigneeId = 3, Priority = TicketPriority.Low, Status = TicketStatus.Closed,
            CreatedAt = Utc(3, 12, 0), AssignedAt = Utc(3, 14, 0), ResolvedAt = Utc(5, 10, 0), ClosedAt = Utc(6, 9, 0)
        },
        // Rejected
        new()
        {
            Id = 10, Title = "Prośba o nowy telewizor", Description = "Chciałbym, aby w pokoju zamontowano telewizor z dostępem do kanałów sportowych.",
            CategoryId = 6, RoomId = 6, ReporterId = 9, Priority = TicketPriority.Low, Status = TicketStatus.Rejected,
            CreatedAt = Utc(9, 16, 45)
        }
    ];

    public static readonly TicketComment[] Comments =
    [
        new() { Id = 1, TicketId = 3, AuthorId = 2, Content = "Przyjąłem zgłoszenie, przyjdę jutro rano z nowym gniazdkiem.", CreatedAt = Utc(17, 12, 0) },
        new() { Id = 2, TicketId = 3, AuthorId = 6, Content = "Dziękuję, będę w pokoju do 10:00.", CreatedAt = Utc(17, 12, 30) },
        new() { Id = 3, TicketId = 5, AuthorId = 4, Content = "Sprawdziłam port, problem jest po stronie przełącznika na piętrze.", CreatedAt = Utc(15, 14, 0) },
        new() { Id = 4, TicketId = 5, AuthorId = 8, Content = "Czy wiadomo, kiedy internet zostanie przywrócony?", CreatedAt = Utc(16, 8, 0) },
        new() { Id = 5, TicketId = 6, AuthorId = 2, Content = "Odpływ udrożniony częściowo, potrzebna będzie jeszcze spirala.", CreatedAt = Utc(15, 9, 0) },
        new() { Id = 6, TicketId = 7, AuthorId = 3, Content = "Wymieniono żarówkę na nową, lampa działa.", CreatedAt = Utc(11, 13, 30) },
        new() { Id = 7, TicketId = 9, AuthorId = 3, Content = "Zawiasy wymienione, drzwi szafy działają poprawnie.", CreatedAt = Utc(5, 10, 0) },
        new() { Id = 8, TicketId = 10, AuthorId = 1, Content = "Zgłoszenie odrzucone – telewizory nie należą do wyposażenia pokoi.", CreatedAt = Utc(10, 8, 30) }
    ];
}

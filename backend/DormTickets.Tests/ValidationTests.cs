using System.ComponentModel.DataAnnotations;
using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;
using DormTickets.Api.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace DormTickets.Tests;

public class ValidationTests : IDisposable
{
    private readonly AppDbContext _db = TestDb.Create();

    public void Dispose() => _db.Dispose();

    /// <summary>
    /// Validates a positional record the way MVC does: the DataAnnotations sit on the constructor parameters,
    /// so each parameter value is checked with Validator.TryValidateValue against its parameter attributes.
    /// </summary>
    private static List<ValidationResult> Validate(object dto)
    {
        var results = new List<ValidationResult>();
        var type = dto.GetType();
        foreach (var parameter in type.GetConstructors()[0].GetParameters())
        {
            var attributes = parameter.GetCustomAttributes(typeof(ValidationAttribute), inherit: true).Cast<ValidationAttribute>();
            var value = type.GetProperty(parameter.Name!)!.GetValue(dto);
            var context = new ValidationContext(dto) { MemberName = parameter.Name };
            Validator.TryValidateValue(value!, context, results, attributes);
        }

        return results;
    }

    private static TicketCreateDto TicketWithTitle(string title) =>
        new(title, "Opis zgłoszenia o poprawnej długości.", 1, TicketPriority.Medium);

    private TicketService ResidentTickets() =>
        new(_db, new FakeTicketProcedures(_db), FakeCurrentUser.Resident(), NullLogger<TicketService>.Instance);

    private TicketService AdminTickets() =>
        new(_db, new FakeTicketProcedures(_db), FakeCurrentUser.Admin(), NullLogger<TicketService>.Instance);

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    [InlineData(150, true)]
    [InlineData(151, false)]
    public void TicketCreateDto_TitleLengthBoundaries(int length, bool expectedValid)
    {
        var results = Validate(TicketWithTitle(new string('a', length)));

        Assert.Equal(expectedValid, results.Count == 0);
        if (!expectedValid)
            Assert.Contains(results, r => r.ErrorMessage == "Tytuł musi mieć od 5 do 150 znaków.");
    }

    [Fact]
    public void LoginDto_WithInvalidEmail_ReturnsPolishMessage()
    {
        var results = Validate(new LoginDto("to-nie-jest-email", "Haslo123!"));

        Assert.Contains(results, r => r.ErrorMessage == "Niepoprawny format adresu e-mail.");
    }

    [Fact]
    public async Task CreateAsync_WithWhitespaceOnlyTitle_ThrowsBadRequest()
    {
        // Ten spaces satisfy the length attribute but are empty after trimming.
        var dto = TicketWithTitle(new string(' ', 10));

        await Assert.ThrowsAsync<BadRequestException>(() => ResidentTickets().CreateAsync(dto));
    }

    [Fact]
    public async Task CreateAsync_WithUndefinedPriority_ThrowsBadRequest()
    {
        var dto = new TicketCreateDto("Poprawny tytuł", "Opis zgłoszenia o poprawnej długości.", 1, (TicketPriority)99);

        await Assert.ThrowsAsync<BadRequestException>(() => ResidentTickets().CreateAsync(dto));
    }

    [Fact]
    public async Task AssignAsync_ToUserWhoIsNotStaff_ThrowsBadRequest()
    {
        var ticket = new Ticket
        {
            Title = "Testowe zgłoszenie", Description = "Opis testowego zgłoszenia.", CategoryId = 1, RoomId = 1,
            ReporterId = 5, Priority = TicketPriority.Low, Status = TicketStatus.New, CreatedAt = DateTime.UtcNow
        };
        _db.Tickets.Add(ticket);
        await _db.SaveChangesAsync();

        // User 6 is a resident.
        await Assert.ThrowsAsync<BadRequestException>(() => AdminTickets().AssignAsync(ticket.Id, 6));
    }

    [Fact]
    public async Task CreateCategory_WithExistingNameInDifferentCase_ThrowsConflict()
    {
        var service = new CategoryService(_db, FakeCurrentUser.Admin(), NullLogger<CategoryService>.Instance);

        // "Hydraulika" exists in the seed data.
        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(new CategoryCreateDto("HYDRAULIKA")));
    }

    [Fact]
    public async Task CreateBuilding_WithExistingNameInDifferentCase_ThrowsConflict()
    {
        var service = new BuildingService(_db, FakeCurrentUser.Admin(), NullLogger<BuildingService>.Instance);

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(new BuildingCreateDto("akademik żaczek", "ul. Testowa 1, Kraków")));
    }

    [Fact]
    public async Task CreateCategory_WithWhitespaceOnlyName_ThrowsBadRequest()
    {
        var service = new CategoryService(_db, FakeCurrentUser.Admin(), NullLogger<CategoryService>.Instance);

        await Assert.ThrowsAsync<BadRequestException>(() => service.CreateAsync(new CategoryCreateDto("   ")));
    }
}

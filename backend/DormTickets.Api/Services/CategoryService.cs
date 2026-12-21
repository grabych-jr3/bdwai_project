using DormTickets.Api.Data;
using DormTickets.Api.Dtos;
using DormTickets.Api.Entities;
using DormTickets.Api.Exceptions;
using DormTickets.Api.Services.Auth;
using Microsoft.EntityFrameworkCore;

namespace DormTickets.Api.Services;

public class CategoryService : ICategoryService
{
    private readonly AppDbContext _db;
    private readonly ICurrentUser _currentUser;
    private readonly ILogger<CategoryService> _logger;

    public CategoryService(AppDbContext db, ICurrentUser currentUser, ILogger<CategoryService> logger)
    {
        _db = db;
        _currentUser = currentUser;
        _logger = logger;
    }

    public async Task<List<CategoryDto>> GetAllAsync(CancellationToken ct = default) =>
        await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name))
            .ToListAsync(ct);

    public async Task<CategoryDto> CreateAsync(CategoryCreateDto dto, CancellationToken ct = default)
    {
        var name = InputGuard.RequireText(dto.Name, "Nazwa kategorii", 2, 50);
        var lowered = name.ToLower();
        if (await _db.Categories.AnyAsync(c => c.Name.ToLower() == lowered, ct))
            throw new ConflictException($"Kategoria o nazwie „{name}” już istnieje.");

        var category = new Category { Name = name };
        _db.Categories.Add(category);
        await _db.SaveChangesAsync(ct);

        _logger.LogInformation("Category {CategoryId} created by user {UserId}", category.Id, _currentUser.UserId);
        return new CategoryDto(category.Id, category.Name);
    }
}

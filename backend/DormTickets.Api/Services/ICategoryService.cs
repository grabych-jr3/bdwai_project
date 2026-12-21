using DormTickets.Api.Dtos;

namespace DormTickets.Api.Services;

public interface ICategoryService
{
    Task<List<CategoryDto>> GetAllAsync(CancellationToken ct = default);
    Task<CategoryDto> CreateAsync(CategoryCreateDto dto, CancellationToken ct = default);
}

namespace Jarasoft.Application.Categories;

public sealed record CategoryDto(
    int Id,
    string Name,
    bool IsActive,
    DateTime CreatedAt,
    string CreatedBy,
    DateTime? UpdatedAt,
    string? UpdatedBy);

public sealed record SaveCategoryRequest(string Name);

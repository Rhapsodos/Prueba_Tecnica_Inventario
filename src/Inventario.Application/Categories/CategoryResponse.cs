namespace Inventario.Application.Categories
{
    public sealed record CategoryResponse(
        int Id,
        string Name,
        string? Description,
        bool IsActive,
        DateTime CreatedAt,
        DateTime? UpdatedAt);
}

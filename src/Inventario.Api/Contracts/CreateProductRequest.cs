using Inventario.Application.Products.Commands;
namespace Inventario.Api.Contracts
{
    public sealed class CreateProductRequest
    {
        public string Sku { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string? Description { get; init; }
        public int CategoryId { get; init; }
        public decimal UnitPrice { get; init; }
        public int MinimumStock { get; init; }
        public CreateProductCommand ToCommand() => new(Sku, Name, Description, CategoryId, UnitPrice, MinimumStock);
    }
}

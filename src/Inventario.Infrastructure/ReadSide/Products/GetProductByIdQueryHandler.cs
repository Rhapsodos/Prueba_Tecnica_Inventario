using Inventario.Application;
using Inventario.Application.Abstractions;
using Inventario.Application.Exceptions;
using Inventario.Application.Products;
using Inventario.Application.Products.Queries;
using Microsoft.EntityFrameworkCore;
namespace Inventario.Infrastructure.ReadSide.Products
{
    public sealed class GetProductByIdQueryHandler(InventoryReadDbContext database)
        : IQueryHandler<GetProductByIdQuery, ProductResponse>
    {
        public async Task<ProductResponse> HandleAsync(GetProductByIdQuery query, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(query);
            var product = await database.ProductRows
                .Where(row => row.Product.Id == query.Id)
                .Select(ProductRow.ToResponse)
                .SingleOrDefaultAsync(cancellationToken);

            return product ?? throw new ResourceNotFoundException(UserMessages.ProductNotFound(query.Id));
        }
    }
}

using Inventario.Application;
using Inventario.Application.Abstractions;
using Inventario.Application.Exceptions;
using Inventario.Application.Movements;
using Inventario.Application.Products.Queries;
using Inventario.Infrastructure.ReadSide.Movements;
using Microsoft.EntityFrameworkCore;
namespace Inventario.Infrastructure.ReadSide.Products
{
    public sealed class GetProductMovementsQueryHandler(InventoryReadDbContext database)
        : IQueryHandler<GetProductMovementsQuery, IReadOnlyList<InventoryMovementResponse>>
    {
        public async Task<IReadOnlyList<InventoryMovementResponse>> HandleAsync(
            GetProductMovementsQuery query,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(query);
            await EnsureProductExistsAsync(query, cancellationToken);

            return await database.MovementRows
                .Where(row => row.Movement.ProductId == query.ProductId)
                .OrderBy(row => row.Movement.Date)
                .ThenBy(row => row.Movement.Id)
                .Select(InventoryMovementRow.ToResponse)
                .ToListAsync(cancellationToken);
        }
        private async Task EnsureProductExistsAsync(GetProductMovementsQuery query, CancellationToken cancellationToken)
        {
            if (!await database.Products.AnyAsync(product => product.Id == query.ProductId, cancellationToken))
            {
                throw new ResourceNotFoundException(UserMessages.ProductNotFound(query.ProductId));
            }
        }
    }
}

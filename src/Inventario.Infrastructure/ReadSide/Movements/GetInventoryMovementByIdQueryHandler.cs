using Inventario.Application;
using Inventario.Application.Abstractions;
using Inventario.Application.Exceptions;
using Inventario.Application.Movements;
using Inventario.Application.Movements.Queries;
using Microsoft.EntityFrameworkCore;
namespace Inventario.Infrastructure.ReadSide.Movements
{
    public sealed class GetInventoryMovementByIdQueryHandler(InventoryReadDbContext database)
        : IQueryHandler<GetInventoryMovementByIdQuery, InventoryMovementResponse>
    {
        public async Task<InventoryMovementResponse> HandleAsync(GetInventoryMovementByIdQuery query, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(query);
            var movement = await database.MovementRows
                .Where(row => row.Movement.Id == query.Id)
                .Select(InventoryMovementRow.ToResponse)
                .SingleOrDefaultAsync(cancellationToken);

            return movement ?? throw new ResourceNotFoundException(UserMessages.MovementNotFound(query.Id));
        }
    }
}

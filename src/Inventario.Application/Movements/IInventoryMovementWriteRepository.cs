using Inventario.Application.Movements.Commands;
namespace Inventario.Application.Movements
{
    public interface IInventoryMovementWriteRepository
    {
        Task<long> RegisterAsync(RegisterInventoryMovementCommand command, CancellationToken cancellationToken);
    }
}

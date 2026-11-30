using Inventario.Application.Abstractions;
namespace Inventario.Application.Movements.Commands
{
    public sealed class RegisterInventoryMovementCommandHandler(IInventoryMovementWriteRepository repository)
        : ICommandHandler<RegisterInventoryMovementCommand, long>
    {
        public Task<long> HandleAsync(RegisterInventoryMovementCommand command, CancellationToken cancellationToken) =>
            repository.RegisterAsync(command, cancellationToken);
    }
}

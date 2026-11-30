using Inventario.Application.Movements;
using Inventario.Application.Movements.Commands;
using Inventario.Domain.Movements;
namespace Inventario.UnitTests.Application.Movements
{
    public sealed class RegisterInventoryMovementCommandHandlerTests
    {
        [Fact]
        public async Task RegistersTheMovementAndReturnsItsId()
        {
            var repository = Substitute.For<IInventoryMovementWriteRepository>();
            var command = new RegisterInventoryMovementCommand(1, MovementType.Exit, 3, "Venta", "F-1", "ana");
            repository.RegisterAsync(command, Arg.Any<CancellationToken>()).Returns(500L);
            var id = await new RegisterInventoryMovementCommandHandler(repository).HandleAsync(command, CancellationToken.None);
            Assert.Equal(500L, id);
        }
    }
}

using Inventario.Application.Movements.Commands;
using Inventario.Domain.Movements;
namespace Inventario.UnitTests.Application.Movements
{
    public sealed class RegisterInventoryMovementCommandValidatorTests
    {
        private readonly RegisterInventoryMovementCommandValidator validator = new();
        [Theory]
        [InlineData(MovementType.Entry, 5)]
        [InlineData(MovementType.Exit, 1)]
        [InlineData(MovementType.Adjustment, -3)]
        [InlineData(MovementType.Adjustment, 2)]
        public void AcceptsValidQuantities(MovementType type, int quantity) =>
            Assert.True(validator.Validate(ValidCommand() with { Type = type, Quantity = quantity }).IsValid);
        [Theory]
        [InlineData(MovementType.Entry, 0)]
        [InlineData(MovementType.Exit, -1)]
        [InlineData(MovementType.Adjustment, 0)]
        public void RejectsInvalidQuantities(MovementType type, int quantity) =>
            Assert.Contains(
                validator.Validate(ValidCommand() with { Type = type, Quantity = quantity }).Errors,
                error => error.PropertyName == "Quantity");
        [Fact]
        public void RejectsAnUndefinedType() =>
            Assert.Contains(
                validator.Validate(ValidCommand() with { Type = (MovementType)0 }).Errors,
                error => error.PropertyName == "Type" && error.ErrorMessage == "El tipo debe ser Entry, Exit o Adjustment.");
        [Fact]
        public void RejectsAMissingProductAndTooLongTexts()
        {
            var command = ValidCommand() with
            {
                ProductId = 0,
                Reason = new string('a', 251),
                Reference = new string('a', 101),
                User = new string('a', 101),
            };
            var properties = validator.Validate(command).Errors.Select(error => error.PropertyName).Order();
            Assert.Equal(["ProductId", "Reason", "Reference", "User"], properties);
        }
        private static RegisterInventoryMovementCommand ValidCommand() =>
            new(ProductId: 1, MovementType.Entry, Quantity: 10, Reason: "Compra", Reference: "OC-1", User: "ana");
    }
}

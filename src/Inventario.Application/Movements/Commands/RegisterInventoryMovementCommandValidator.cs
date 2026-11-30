using FluentValidation;
using Inventario.Application.Validation;
using Inventario.Domain.Movements;
namespace Inventario.Application.Movements.Commands
{
    public sealed class RegisterInventoryMovementCommandValidator : AbstractValidator<RegisterInventoryMovementCommand>
    {
        public RegisterInventoryMovementCommandValidator()
        {
            RuleFor(command => command.ProductId).ValidId("El producto");
            RuleFor(command => command.Type).IsInEnum().WithMessage("El tipo debe ser Entry, Exit o Adjustment.");
            RuleFor(command => command.Quantity)
                .GreaterThan(0).When(command => command.Type is not MovementType.Adjustment)
                .WithMessage("La cantidad de una entrada o salida debe ser mayor que 0.");
            RuleFor(command => command.Quantity)
                .NotEqual(0).When(command => command.Type is MovementType.Adjustment)
                .WithMessage("La cantidad de un ajuste no puede ser 0: use un número positivo para sumar o negativo para restar.");
            RuleFor(command => command.Reason).OptionalText(RegisterInventoryMovementCommand.ReasonMaxLength, "El motivo");
            RuleFor(command => command.Reference).OptionalText(RegisterInventoryMovementCommand.ReferenceMaxLength, "La referencia");
            RuleFor(command => command.User).OptionalText(RegisterInventoryMovementCommand.UserMaxLength, "El usuario");
        }
    }
}

using FluentValidation;
using FluentValidation.Results;
using Inventario.Application.Abstractions;
using Inventario.Application.Exceptions;
namespace Inventario.Application.Validation
{
    public sealed class ValidationCommandHandlerDecorator<TCommand, TResult>(
        ICommandHandler<TCommand, TResult> inner,
        IEnumerable<IValidator<TCommand>> validators) : ICommandHandler<TCommand, TResult>
    {
        public async Task<TResult> HandleAsync(TCommand command, CancellationToken cancellationToken)
        {
            await EnsureIsValidAsync(command, cancellationToken);

            return await inner.HandleAsync(command, cancellationToken);
        }
        private async Task EnsureIsValidAsync(TCommand command, CancellationToken cancellationToken)
        {
            var context = new ValidationContext<TCommand>(command);
            var results = await Task.WhenAll(validators.Select(validator => validator.ValidateAsync(context, cancellationToken)));
            var failures = results.SelectMany(result => result.Errors).ToList();
            if (failures.Count > 0)
            {
                throw new RequestValidationException(GroupByProperty(failures));
            }
        }
        private static Dictionary<string, string[]> GroupByProperty(IEnumerable<ValidationFailure> failures) =>
            failures
                .GroupBy(failure => failure.PropertyName, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).Distinct().ToArray(), StringComparer.Ordinal);
    }
}

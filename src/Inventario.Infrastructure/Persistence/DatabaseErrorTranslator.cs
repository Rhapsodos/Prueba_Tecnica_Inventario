using Inventario.Application;
using Inventario.Application.Exceptions;
namespace Inventario.Infrastructure.Persistence
{
    public static class DatabaseErrorTranslator
    {
        private const int ForeignKeyViolation = 547;
        private const int UniqueIndexViolation = 2601;
        private const int UniqueConstraintViolation = 2627;
        private const int ProductNotFound = 52003;
        private const int FirstInventoryRuleError = 52000;
        private const int LastInventoryRuleError = 52999;
        public static bool CanTranslate(DatabaseError error)
        {
            ArgumentNullException.ThrowIfNull(error);

            return error.Number is ForeignKeyViolation or UniqueIndexViolation or UniqueConstraintViolation
                or (>= FirstInventoryRuleError and <= LastInventoryRuleError);
        }
        public static Exception Translate(DatabaseError error, Exception original)
        {
            ArgumentNullException.ThrowIfNull(error);

            return error.Number switch
            {
                UniqueIndexViolation or UniqueConstraintViolation => new ResourceConflictException(UserMessages.DuplicateRecord, original),
                ForeignKeyViolation => new BusinessRuleException(UserMessages.InvalidReference, original),
                ProductNotFound => new ResourceNotFoundException(error.Message, original),
                _ => new BusinessRuleException(error.Message, original),
            };
        }
    }
}

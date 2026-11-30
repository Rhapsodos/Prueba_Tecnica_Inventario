using Inventario.Application;
using Inventario.Application.Exceptions;
using Microsoft.Data.SqlClient;
namespace Inventario.Infrastructure.Persistence
{
    public static class SqlExceptionTranslator
    {
        private const int ForeignKeyViolation = 547;
        private const int UniqueIndexViolation = 2601;
        private const int UniqueConstraintViolation = 2627;
        private const int ProductNotFound = 52003;
        private const int FirstInventoryRuleError = 52000;
        private const int LastInventoryRuleError = 52999;
        public static bool CanTranslate(SqlException exception)
        {
            ArgumentNullException.ThrowIfNull(exception);

            return exception.Number is ForeignKeyViolation or UniqueIndexViolation or UniqueConstraintViolation
                or (>= FirstInventoryRuleError and <= LastInventoryRuleError);
        }
        public static Exception Translate(SqlException exception)
        {
            ArgumentNullException.ThrowIfNull(exception);

            return exception.Number switch
            {
                UniqueIndexViolation or UniqueConstraintViolation => new ResourceConflictException(UserMessages.DuplicateRecord, exception),
                ForeignKeyViolation => new BusinessRuleException(UserMessages.InvalidReference, exception),
                ProductNotFound => new ResourceNotFoundException(exception.Message, exception),
                _ => new BusinessRuleException(exception.Message, exception),
            };
        }
    }
}

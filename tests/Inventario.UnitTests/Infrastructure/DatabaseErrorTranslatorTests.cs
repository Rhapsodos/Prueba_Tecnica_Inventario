using Inventario.Application.Exceptions;
using Inventario.Infrastructure.Persistence;
namespace Inventario.UnitTests.Infrastructure
{
    public sealed class DatabaseErrorTranslatorTests
    {
        private static readonly Exception Original = new InvalidOperationException("sql");
        [Theory]
        [InlineData(2627)]
        [InlineData(2601)]
        public void ADuplicateKeyIsAConflict(int number) =>
            Assert.IsType<ResourceConflictException>(Translate(new DatabaseError(number, "duplicate")));
        [Fact]
        public void AForeignKeyViolationIsABusinessRuleWithAFriendlyMessage()
        {
            var exception = Assert.IsType<BusinessRuleException>(Translate(new DatabaseError(547, "The DELETE statement conflicted")));
            Assert.DoesNotContain("DELETE", exception.Message, StringComparison.Ordinal);
        }
        [Fact]
        public void AMissingProductIsNotFoundAndKeepsTheDatabaseMessage()
        {
            var exception = Assert.IsType<ResourceNotFoundException>(Translate(new DatabaseError(52003, "El producto 9 no existe.")));
            Assert.Equal("El producto 9 no existe.", exception.Message);
            Assert.Same(Original, exception.InnerException);
        }
        [Theory]
        [InlineData(52004)]
        [InlineData(52005)]
        [InlineData(52010)]
        public void AnInventoryRuleIsABusinessRuleWithTheDatabaseMessage(int number) =>
            Assert.Equal("Stock insuficiente.", Assert.IsType<BusinessRuleException>(Translate(new DatabaseError(number, "Stock insuficiente."))).Message);
        [Theory]
        [InlineData(1205, false)]
        [InlineData(53000, false)]
        [InlineData(51999, false)]
        [InlineData(52000, true)]
        [InlineData(2627, true)]
        public void TranslatesOnlyKnownErrors(int number, bool expected) =>
            Assert.Equal(expected, DatabaseErrorTranslator.CanTranslate(new DatabaseError(number, "message")));
        private static Exception Translate(DatabaseError error) => DatabaseErrorTranslator.Translate(error, Original);
    }
}

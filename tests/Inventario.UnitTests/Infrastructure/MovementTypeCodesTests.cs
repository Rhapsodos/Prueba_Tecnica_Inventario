using Inventario.Domain.Movements;
using Inventario.Infrastructure.Persistence;
namespace Inventario.UnitTests.Infrastructure
{
    public sealed class MovementTypeCodesTests
    {
        [Theory]
        [InlineData(MovementType.Entry, "ENTRADA")]
        [InlineData(MovementType.Exit, "SALIDA")]
        [InlineData(MovementType.Adjustment, "AJUSTE")]
        public void MapsEachTypeToTheDatabaseCodeAndBack(MovementType type, string code)
        {
            Assert.Equal(code, MovementTypeCodes.ToDatabaseCode(type));
            Assert.Equal(type, MovementTypeCodes.FromDatabaseCode(code));
        }
        [Fact]
        public void RejectsUnknownValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => MovementTypeCodes.ToDatabaseCode((MovementType)0));
            Assert.Throws<ArgumentOutOfRangeException>(() => MovementTypeCodes.FromDatabaseCode("TRASPASO"));
        }
    }
}

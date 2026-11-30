using Inventario.Api.Contracts;
using Inventario.Application.Categories.Commands;
using Inventario.Application.Movements.Commands;
using Inventario.Application.Products.Commands;
using Inventario.Application.Products.Queries;
using Inventario.Domain.Movements;
namespace Inventario.UnitTests.Api
{
    public sealed class RequestContractsTests
    {
        [Fact]
        public void CategoryRequestsBecomeCommands()
        {
            Assert.Equal(new CreateCategoryCommand("Jardín", "Exterior"), new CreateCategoryRequest { Name = "Jardín", Description = "Exterior" }.ToCommand());
            Assert.Equal(new UpdateCategoryCommand(4, "Jardín", null, true), new UpdateCategoryRequest { Name = "Jardín" }.ToCommand(4));
        }
        [Fact]
        public void ProductRequestsBecomeCommands()
        {
            var create = new CreateProductRequest { Sku = "JAR-1", Name = "Maceta", CategoryId = 2, UnitPrice = 9.5m, MinimumStock = 3 };
            var update = new UpdateProductRequest { Sku = "JAR-1", Name = "Maceta", CategoryId = 2, UnitPrice = 9.5m, MinimumStock = 3, IsActive = false };
            Assert.Equal(new CreateProductCommand("JAR-1", "Maceta", null, 2, 9.5m, 3), create.ToCommand());
            Assert.Equal(new UpdateProductCommand(7, "JAR-1", "Maceta", null, 2, 9.5m, 3, false), update.ToCommand(7));
        }
        [Fact]
        public void TheProductListDefaultsToTheFirstPageOfTwenty() =>
            Assert.Equal(new GetProductsQuery(1, 20, null, null, false, false), new ProductListRequest().ToQuery());
        [Fact]
        public void AMovementRequestBecomesACommand()
        {
            var request = new RegisterInventoryMovementRequest { ProductId = 1, Type = MovementType.Exit, Quantity = 2, Reason = "Venta", Reference = "F-1", User = "ana" };
            Assert.Equal(new RegisterInventoryMovementCommand(1, MovementType.Exit, 2, "Venta", "F-1", "ana"), request.ToCommand());
        }
    }
}

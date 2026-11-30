using System.Net;
using Inventario.Application.Movements;
using Inventario.Application.Products;
using Inventario.Domain.Movements;
using Inventario.IntegrationTests.Infrastructure;
namespace Inventario.IntegrationTests.Movements
{
    [Collection(ApiTestGroup.Name)]
    public sealed class InventoryMovementsEndpointsTests(ApiFixture fixture)
    {
        private readonly InventoryApiClient api = new(fixture.CreateClient());
        [Fact]
        public async Task EntriesExitsAndAdjustmentsChangeTheStock()
        {
            var product = await api.CreateProductInNewCategoryAsync();
            var entry = await RegisterAsync(product, "Entry", 10);
            var exit = await RegisterAsync(product, "Exit", 4);
            var subtract = await RegisterAsync(product, "Adjustment", -2);
            var add = await RegisterAsync(product, "Adjustment", 3);
            Assert.Equal((0, 10), (entry.PreviousStock, entry.ResultingStock));
            Assert.Equal((10, 6, -4), (exit.PreviousStock, exit.ResultingStock, exit.StockChange));
            Assert.Equal((6, 4), (subtract.PreviousStock, subtract.ResultingStock));
            Assert.Equal((4, 7), (add.PreviousStock, add.ResultingStock));
            Assert.Equal(7, (await api.GetAsync<ProductResponse>($"/api/products/{product.Id}")).CurrentStock);
        }
        [Fact]
        public async Task AnExitLargerThanTheStockFailsWithoutChanges()
        {
            var product = await api.CreateProductInNewCategoryAsync();
            await RegisterAsync(product, "Entry", 2);
            var response = await api.PostAsync("/api/inventory-movements", Movement(product, "Exit", 3));
            var problem = await InventoryApiClient.ReadProblemAsync(response, HttpStatusCode.UnprocessableEntity);
            Assert.StartsWith("Stock insuficiente", problem.Detail, StringComparison.Ordinal);
            Assert.Equal(2, (await api.GetAsync<ProductResponse>($"/api/products/{product.Id}")).CurrentStock);
            Assert.Single(await api.GetAsync<List<InventoryMovementResponse>>($"/api/products/{product.Id}/movements"));
        }
        [Fact]
        public async Task AnInactiveProductAcceptsNoMovements()
        {
            var product = await api.CreateProductInNewCategoryAsync();
            await api.Http.DeleteAsync(new Uri($"/api/products/{product.Id}", UriKind.Relative));
            var response = await api.PostAsync("/api/inventory-movements", Movement(product, "Entry", 1));
            var problem = await InventoryApiClient.ReadProblemAsync(response, HttpStatusCode.UnprocessableEntity);
            Assert.Contains("inactivo", problem.Detail, StringComparison.Ordinal);
        }
        [Fact]
        public async Task AnUnknownProductIsNotFound()
        {
            var body = new { productId = 999999, type = "Entry", quantity = 1 };
            var problem = await InventoryApiClient.ReadProblemAsync(await api.PostAsync("/api/inventory-movements", body), HttpStatusCode.NotFound);
            Assert.Equal("El producto 999999 no existe.", problem.Detail);
        }
        [Theory]
        [InlineData("Transfer", 1)]
        [InlineData("Entry", 0)]
        [InlineData("Adjustment", 0)]
        public async Task RejectsAnInvalidTypeOrQuantity(string type, int quantity)
        {
            var response = await api.PostAsync("/api/inventory-movements", new { productId = 1, type, quantity });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        [Fact]
        public async Task TheKardexIsChronologicalAndSquaresWithTheStock()
        {
            var product = await api.CreateProductInNewCategoryAsync();
            await RegisterAsync(product, "Entry", 8);
            await RegisterAsync(product, "Exit", 5);
            await RegisterAsync(product, "Adjustment", 1);
            var kardex = await api.GetAsync<List<InventoryMovementResponse>>($"/api/products/{product.Id}/movements");
            var current = await api.GetAsync<ProductResponse>($"/api/products/{product.Id}");
            Assert.Equal([MovementType.Entry, MovementType.Exit, MovementType.Adjustment], kardex.Select(movement => movement.Type));
            Assert.All(kardex.Zip(kardex.Skip(1)), pair => Assert.Equal(pair.First.ResultingStock, pair.Second.PreviousStock));
            Assert.Equal(current.CurrentStock, kardex[^1].ResultingStock);
        }
        [Fact]
        public async Task AMovementCanBeReadBack()
        {
            var product = await api.CreateProductInNewCategoryAsync();
            var created = await RegisterAsync(product, "Entry", 4);
            var fetched = await api.GetAsync<InventoryMovementResponse>($"/api/inventory-movements/{created.Id}");
            var missing = await api.Http.GetAsync(new Uri("/api/inventory-movements/999999999", UriKind.Relative));
            Assert.Equal(created, fetched);
            Assert.Equal(DateTimeKind.Utc, fetched.Date.Kind);
            Assert.Equal(("Compra", "OC-1", "ana", product.Sku), (fetched.Reason, fetched.Reference, fetched.User, fetched.ProductSku));
            await InventoryApiClient.ReadProblemAsync(missing, HttpStatusCode.NotFound);
        }
        private static object Movement(ProductResponse product, string type, int quantity) =>
            new { productId = product.Id, type, quantity, reason = "Compra", reference = "OC-1", user = "ana" };
        private async Task<InventoryMovementResponse> RegisterAsync(ProductResponse product, string type, int quantity)
        {
            var response = await api.PostAsync("/api/inventory-movements", Movement(product, type, quantity));
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            return await InventoryApiClient.ReadAsync<InventoryMovementResponse>(response);
        }
    }
}

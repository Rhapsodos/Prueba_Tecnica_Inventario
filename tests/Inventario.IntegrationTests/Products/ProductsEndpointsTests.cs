using System.Net;
using Inventario.Application.Common;
using Inventario.Application.Products;
using Inventario.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
namespace Inventario.IntegrationTests.Products
{
    [Collection(ApiTestGroup.Name)]
    public sealed class ProductsEndpointsTests(ApiFixture fixture)
    {
        private readonly InventoryApiClient api = new(fixture.CreateClient());
        [Fact]
        public async Task CreatesAProductWithoutStock()
        {
            var category = await api.CreateCategoryAsync();
            var body = new { sku = " tst-new-" + Unique.Sku()[4..], name = "Maceta", categoryId = category.Id, unitPrice = 59.90m, minimumStock = 5 };
            var response = await api.PostAsync("/api/products", body);
            var product = await InventoryApiClient.ReadAsync<ProductResponse>(response);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            Assert.StartsWith("TST-NEW-", product.Sku, StringComparison.Ordinal);
            Assert.Equal(category.Name, product.CategoryName);
            Assert.Equal(0, product.CurrentStock);
            Assert.True(product.IsBelowMinimumStock);
            Assert.Equal(product, await api.GetAsync<ProductResponse>(response.Headers.Location!.ToString()));
        }
        [Fact]
        public async Task RejectsAnUnknownCategory()
        {
            var body = new { sku = Unique.Sku(), name = "Sin categoría", categoryId = 999999, unitPrice = 1m, minimumStock = 0 };
            var problem = await InventoryApiClient.ReadProblemAsync(await api.PostAsync("/api/products", body), HttpStatusCode.UnprocessableEntity);
            Assert.Equal("La categoría 999999 indicada para el producto no existe.", problem.Detail);
        }
        [Fact]
        public async Task RejectsADuplicateSku()
        {
            var category = await api.CreateCategoryAsync();
            var body = new { sku = "ele-001", name = "Duplicado", categoryId = category.Id, unitPrice = 1m, minimumStock = 0 };
            var problem = await InventoryApiClient.ReadProblemAsync(await api.PostAsync("/api/products", body), HttpStatusCode.Conflict);
            Assert.Equal("Ya existe un producto con el SKU 'ELE-001'.", problem.Detail);
        }
        [Fact]
        public async Task RejectsInvalidFields()
        {
            var body = new { sku = "", name = "Inválido", categoryId = 1, unitPrice = -5m, minimumStock = -1 };
            var response = await api.PostAsync("/api/products", body);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await InventoryApiClient.ReadAsync<ValidationProblemDetails>(response);
            Assert.Equal(["minimumStock", "sku", "unitPrice"], problem.Errors.Keys.Order());
        }
        [Fact]
        public async Task RejectsMalformedJsonWithASpanishProblem()
        {
            var body = new { sku = Unique.Sku(), name = "Precio con texto", categoryId = 1, unitPrice = "caro" };
            var response = await api.PostAsync("/api/products", body);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await InventoryApiClient.ReadAsync<ValidationProblemDetails>(response);
            Assert.Equal("La solicitud no es válida.", problem.Title);
        }
        [Fact]
        public async Task UpdatesAProduct()
        {
            var product = await api.CreateProductInNewCategoryAsync();
            var body = new { sku = product.Sku, name = "Renombrado", categoryId = product.CategoryId, unitPrice = 12.34m, minimumStock = 0 };
            var response = await api.PutAsync($"/api/products/{product.Id}", body);
            var updated = await InventoryApiClient.ReadAsync<ProductResponse>(response);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(("Renombrado", 12.34m, false), (updated.Name, updated.UnitPrice, updated.IsBelowMinimumStock));
            Assert.True(updated.IsActive);
        }
        [Fact]
        public async Task DeleteDeactivatesTheProductAndCanBeRepeated()
        {
            var product = await api.CreateProductInNewCategoryAsync();
            var first = await api.Http.DeleteAsync(new Uri($"/api/products/{product.Id}", UriKind.Relative));
            var second = await api.Http.DeleteAsync(new Uri($"/api/products/{product.Id}", UriKind.Relative));
            var fetched = await api.GetAsync<ProductResponse>($"/api/products/{product.Id}");
            Assert.Equal((HttpStatusCode.NoContent, HttpStatusCode.NoContent), (first.StatusCode, second.StatusCode));
            Assert.False(fetched.IsActive);
        }
        [Fact]
        public async Task PagesAndFiltersTheCatalog()
        {
            var categories = await api.GetAsync<List<Inventario.Application.Categories.CategoryResponse>>("/api/categories");
            var electronics = categories.Single(category => category.Name == "Electrónica");
            var page = await api.GetAsync<PagedResult<ProductResponse>>($"/api/products?categoryId={electronics.Id}&pageSize=3&page=2");
            Assert.Equal((4, 2, 3, 1), (page.TotalCount, page.TotalPages, page.PageSize, page.Items.Count));
            Assert.All(page.Items, product => Assert.Equal("Electrónica", product.CategoryName));
        }
        [Fact]
        public async Task SearchesByNameOrSkuAndFindsLowStock()
        {
            var bySearch = await api.GetAsync<PagedResult<ProductResponse>>("/api/products?search=piña");
            var lowStock = await api.GetAsync<PagedResult<ProductResponse>>("/api/products?belowMinimumStock=true&pageSize=100");
            Assert.Equal("ALI-001", Assert.Single(bySearch.Items).Sku);
            Assert.Contains(lowStock.Items, product => product.Sku == "PAP-001");
            Assert.All(lowStock.Items, product => Assert.True(product.IsBelowMinimumStock));
        }
        [Fact]
        public async Task ReturnsNotFoundForAnUnknownProduct()
        {
            var response = await api.Http.GetAsync(new Uri("/api/products/999999", UriKind.Relative));
            var problem = await InventoryApiClient.ReadProblemAsync(response, HttpStatusCode.NotFound);
            Assert.Equal("No existe el producto con Id 999999.", problem.Detail);
        }
    }
}

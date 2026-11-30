using System.Net;
using Inventario.Application.Categories;
using Inventario.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Mvc;
namespace Inventario.IntegrationTests.Categories
{
    [Collection(ApiTestGroup.Name)]
    public sealed class CategoriesEndpointsTests(ApiFixture fixture)
    {
        private readonly InventoryApiClient api = new(fixture.CreateClient());
        [Fact]
        public async Task ListsTheSampleCategories()
        {
            var categories = await api.GetAsync<List<CategoryResponse>>("/api/categories");
            Assert.Contains(categories, category => category.Name == "Electrónica" && category.IsActive);
        }
        [Fact]
        public async Task CreatesACategoryAndPointsToIt()
        {
            var response = await api.PostAsync("/api/categories", new { name = "  " + Unique.Name("Jardín") + " ", description = "Exterior" });
            var created = await InventoryApiClient.ReadAsync<CategoryResponse>(response);
            var fetched = await api.GetAsync<CategoryResponse>(response.Headers.Location!.ToString());
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            Assert.Equal(created, fetched);
            Assert.StartsWith("Jardín", created.Name, StringComparison.Ordinal);
            Assert.True(created.IsActive);
            Assert.Equal(DateTimeKind.Utc, created.CreatedAt.Kind);
        }
        [Fact]
        public async Task RejectsADuplicateNameIgnoringCase()
        {
            var response = await api.PostAsync("/api/categories", new { name = "electrónica" });
            var problem = await InventoryApiClient.ReadProblemAsync(response, HttpStatusCode.Conflict);
            Assert.Equal("Ya existe una categoría con el nombre 'electrónica'.", problem.Detail);
        }
        [Fact]
        public async Task ExplainsValidationErrorsInSpanish()
        {
            var response = await api.PostAsync("/api/categories", new { description = "Sin nombre" });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var problem = await InventoryApiClient.ReadAsync<ValidationProblemDetails>(response);
            Assert.Equal("La solicitud no es válida.", problem.Title);
            Assert.Equal(["El nombre es obligatorio."], problem.Errors["name"]);
        }
        [Fact]
        public async Task UpdatesACategory()
        {
            var category = await api.CreateCategoryAsync();
            var newName = Unique.Name("Renombrada");
            var response = await api.PutAsync($"/api/categories/{category.Id}", new { name = newName, description = "Nueva" });
            var updated = await InventoryApiClient.ReadAsync<CategoryResponse>(response);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(newName, updated.Name);
            Assert.NotNull(updated.UpdatedAt);
        }
        [Fact]
        public async Task ReturnsNotFoundForAnUnknownCategory()
        {
            var response = await api.Http.GetAsync(new Uri("/api/categories/999999", UriKind.Relative));
            var problem = await InventoryApiClient.ReadProblemAsync(response, HttpStatusCode.NotFound);
            Assert.Equal("No existe la categoría con Id 999999.", problem.Detail);
        }
        [Fact]
        public async Task DeleteDeactivatesTheCategory()
        {
            var category = await api.CreateCategoryAsync();
            var response = await api.Http.DeleteAsync(new Uri($"/api/categories/{category.Id}", UriKind.Relative));
            var activeOnly = await api.GetAsync<List<CategoryResponse>>("/api/categories");
            var all = await api.GetAsync<List<CategoryResponse>>("/api/categories?includeInactive=true");
            Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
            Assert.DoesNotContain(activeOnly, item => item.Id == category.Id);
            Assert.Contains(all, item => item.Id == category.Id && !item.IsActive);
        }
        [Fact]
        public async Task RefusesToDeactivateACategoryWithActiveProducts()
        {
            var product = await api.CreateProductInNewCategoryAsync();
            var response = await api.Http.DeleteAsync(new Uri($"/api/categories/{product.CategoryId}", UriKind.Relative));
            var problem = await InventoryApiClient.ReadProblemAsync(response, HttpStatusCode.Conflict);
            Assert.Contains("tiene productos activos", problem.Detail, StringComparison.Ordinal);
        }
    }
}

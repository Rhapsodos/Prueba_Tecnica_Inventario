using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Inventario.Application.Categories;
using Inventario.Application.Products;
using Microsoft.AspNetCore.Mvc;
namespace Inventario.IntegrationTests.Infrastructure
{
    public sealed class InventoryApiClient(HttpClient http)
    {
        public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
        {
            Converters = { new JsonStringEnumConverter() },
        };
        public HttpClient Http => http;
        public Task<HttpResponseMessage> PostAsync(string url, object body) => http.PostAsJsonAsync(url, body, Json);
        public Task<HttpResponseMessage> PutAsync(string url, object body) => http.PutAsJsonAsync(url, body, Json);
        public async Task<T> GetAsync<T>(string url)
        {
            var response = await http.GetAsync(new Uri(url, UriKind.RelativeOrAbsolute));
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            return await ReadAsync<T>(response);
        }
        public async Task<CategoryResponse> CreateCategoryAsync()
        {
            var response = await PostAsync("/api/categories", new { name = Unique.Name("Categoría"), description = "Prueba" });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            return await ReadAsync<CategoryResponse>(response);
        }
        public async Task<ProductResponse> CreateProductAsync(int categoryId)
        {
            var body = new { sku = Unique.Sku(), name = "Producto de prueba", categoryId, unitPrice = 10.50m, minimumStock = 2 };
            var response = await PostAsync("/api/products", body);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            return await ReadAsync<ProductResponse>(response);
        }
        public async Task<ProductResponse> CreateProductInNewCategoryAsync()
        {
            var category = await CreateCategoryAsync();

            return await CreateProductAsync(category.Id);
        }
        public static async Task<T> ReadAsync<T>(HttpResponseMessage response)
        {
            ArgumentNullException.ThrowIfNull(response);
            var body = await response.Content.ReadFromJsonAsync<T>(Json);

            return body ?? throw new InvalidOperationException("The response had no body.");
        }
        public static async Task<ProblemDetails> ReadProblemAsync(HttpResponseMessage response, HttpStatusCode expected)
        {
            ArgumentNullException.ThrowIfNull(response);
            Assert.Equal(expected, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

            return await ReadAsync<ProblemDetails>(response);
        }
    }
}

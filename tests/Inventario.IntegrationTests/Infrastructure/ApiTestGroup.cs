namespace Inventario.IntegrationTests.Infrastructure
{
    [CollectionDefinition(Name)]
    public sealed class ApiTestGroup : ICollectionFixture<ApiFixture>
    {
        public const string Name = "Api";
    }
}

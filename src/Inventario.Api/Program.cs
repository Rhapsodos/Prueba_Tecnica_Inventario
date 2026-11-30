using Inventario.Api;
using Inventario.Application;
using Inventario.Infrastructure;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddApplication().AddInfrastructure().AddInventoryApi();
var app = builder.Build();
app.UseInventoryApi();
app.Run();

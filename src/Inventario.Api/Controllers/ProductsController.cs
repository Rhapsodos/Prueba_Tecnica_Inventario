using Inventario.Api.Contracts;
using Inventario.Application.Abstractions;
using Inventario.Application.Common;
using Inventario.Application.Movements;
using Inventario.Application.Products;
using Inventario.Application.Products.Commands;
using Inventario.Application.Products.Queries;
using Microsoft.AspNetCore.Mvc;
namespace Inventario.Api.Controllers
{
    [ApiController]
    [Route("api/products")]
    [Produces("application/json")]
    public sealed class ProductsController : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<PagedResult<ProductResponse>>> GetProducts(
            [FromQuery] ProductListRequest request,
            [FromServices] IQueryHandler<GetProductsQuery, PagedResult<ProductResponse>> handler,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            return Ok(await handler.HandleAsync(request.ToQuery(), cancellationToken));
        }
        [HttpGet("{id:int}")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProductResponse>> GetProductById(
            int id,
            [FromServices] IQueryHandler<GetProductByIdQuery, ProductResponse> handler,
            CancellationToken cancellationToken) =>
            Ok(await handler.HandleAsync(new GetProductByIdQuery(id), cancellationToken));
        [HttpGet("{id:int}/movements")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<IReadOnlyList<InventoryMovementResponse>>> GetProductMovements(
            int id,
            [FromServices] IQueryHandler<GetProductMovementsQuery, IReadOnlyList<InventoryMovementResponse>> handler,
            CancellationToken cancellationToken) =>
            Ok(await handler.HandleAsync(new GetProductMovementsQuery(id), cancellationToken));
        [HttpPost]
        [ProducesResponseType<ProductResponse>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<ProductResponse>> CreateProduct(
            CreateProductRequest request,
            [FromServices] ICommandHandler<CreateProductCommand, int> createHandler,
            [FromServices] IQueryHandler<GetProductByIdQuery, ProductResponse> readHandler,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            var id = await createHandler.HandleAsync(request.ToCommand(), cancellationToken);
            var product = await readHandler.HandleAsync(new GetProductByIdQuery(id), cancellationToken);

            return CreatedAtAction(nameof(GetProductById), new { id }, product);
        }
        [HttpPut("{id:int}")]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<ProductResponse>> UpdateProduct(
            int id,
            UpdateProductRequest request,
            [FromServices] ICommandHandler<UpdateProductCommand, Unit> updateHandler,
            [FromServices] IQueryHandler<GetProductByIdQuery, ProductResponse> readHandler,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            await updateHandler.HandleAsync(request.ToCommand(id), cancellationToken);

            return Ok(await readHandler.HandleAsync(new GetProductByIdQuery(id), cancellationToken));
        }
        [HttpDelete("{id:int}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> DeleteProduct(
            int id,
            [FromServices] ICommandHandler<DeleteProductCommand, Unit> handler,
            CancellationToken cancellationToken)
        {
            await handler.HandleAsync(new DeleteProductCommand(id), cancellationToken);

            return NoContent();
        }
    }
}

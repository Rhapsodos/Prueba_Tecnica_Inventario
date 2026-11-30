using Inventario.Api.Contracts;
using Inventario.Api.Security;
using Inventario.Application.Abstractions;
using Inventario.Application.Common;
using Inventario.Application.Movements;
using Inventario.Application.Products;
using Inventario.Application.Products.Commands;
using Inventario.Application.Products.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Inventario.Api.Controllers
{
    /// <summary>Products of the catalog. Stock only changes through inventory movements.</summary>
    [ApiController]
    [Route("api/products")]
    [Produces("application/json")]
    [Authorize(Policy = AccessScopes.Read)]
    public sealed class ProductsController : ControllerBase
    {
        /// <summary>Lists products by page, ordered by name, with optional filters.</summary>
        /// <param name="request">Page (from 1), page size (1 to 100), category, text in name or SKU, inactive ones, below minimum stock.</param>
        /// <param name="handler">Query handler (injected).</param>
        /// <param name="cancellationToken">Request cancellation.</param>
        /// <response code="200">One page of products and the total count.</response>
        [HttpGet]
        public async Task<ActionResult<PagedResult<ProductResponse>>> GetProducts(
            [FromQuery] ProductListRequest request,
            [FromServices] IQueryHandler<GetProductsQuery, PagedResult<ProductResponse>> handler,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);

            return Ok(await handler.HandleAsync(request.ToQuery(), cancellationToken));
        }
        /// <summary>Gets one product with its category and current stock.</summary>
        /// <param name="id">Product id.</param>
        /// <param name="handler">Query handler (injected).</param>
        /// <param name="cancellationToken">Request cancellation.</param>
        /// <response code="200">The product.</response>
        /// <response code="404">There is no product with that id.</response>
        [HttpGet("{id:int}")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<ProductResponse>> GetProductById(
            int id,
            [FromServices] IQueryHandler<GetProductByIdQuery, ProductResponse> handler,
            CancellationToken cancellationToken) =>
            Ok(await handler.HandleAsync(new GetProductByIdQuery(id), cancellationToken));
        /// <summary>Gets the stock card (kardex) of a product: its movements in chronological order.</summary>
        /// <param name="id">Product id.</param>
        /// <param name="handler">Query handler (injected).</param>
        /// <param name="cancellationToken">Request cancellation.</param>
        /// <response code="200">The movements, oldest first.</response>
        /// <response code="404">There is no product with that id.</response>
        [HttpGet("{id:int}/movements")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<IReadOnlyList<InventoryMovementResponse>>> GetProductMovements(
            int id,
            [FromServices] IQueryHandler<GetProductMovementsQuery, IReadOnlyList<InventoryMovementResponse>> handler,
            CancellationToken cancellationToken) =>
            Ok(await handler.HandleAsync(new GetProductMovementsQuery(id), cancellationToken));
        /// <summary>Creates an active product with stock 0 (stock arrives with an Entry movement).</summary>
        /// <param name="request">SKU (unique, stored in upper case), name, description, category, unit price and minimum stock.</param>
        /// <param name="createHandler">Command handler (injected).</param>
        /// <param name="readHandler">Query handler (injected).</param>
        /// <param name="cancellationToken">Request cancellation.</param>
        /// <response code="201">The created product; the Location header points to it.</response>
        /// <response code="400">Invalid fields.</response>
        /// <response code="409">Another product already has that SKU.</response>
        /// <response code="422">The category does not exist or is inactive.</response>
        [HttpPost]
        [Authorize(Policy = AccessScopes.Write)]
        [Consumes("application/json")]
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
        /// <summary>Replaces the data and status of a product; the stock is not changed here.</summary>
        /// <param name="id">Product id.</param>
        /// <param name="request">New values; isActive defaults to true.</param>
        /// <param name="updateHandler">Command handler (injected).</param>
        /// <param name="readHandler">Query handler (injected).</param>
        /// <param name="cancellationToken">Request cancellation.</param>
        /// <response code="200">The updated product.</response>
        /// <response code="400">Invalid fields.</response>
        /// <response code="404">There is no product with that id.</response>
        /// <response code="409">Another product already has that SKU.</response>
        /// <response code="422">The category does not exist, or it is inactive for an active product.</response>
        [HttpPut("{id:int}")]
        [Authorize(Policy = AccessScopes.Write)]
        [Consumes("application/json")]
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
        /// <summary>Deactivates a product (it is never removed). Repeating it is harmless.</summary>
        /// <param name="id">Product id.</param>
        /// <param name="handler">Command handler (injected).</param>
        /// <param name="cancellationToken">Request cancellation.</param>
        /// <response code="204">The product is inactive.</response>
        /// <response code="404">There is no product with that id.</response>
        [HttpDelete("{id:int}")]
        [Authorize(Policy = AccessScopes.Write)]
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

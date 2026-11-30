using Inventario.Api.Contracts;
using Inventario.Api.Security;
using Inventario.Application.Abstractions;
using Inventario.Application.Movements;
using Inventario.Application.Movements.Commands;
using Inventario.Application.Movements.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Inventario.Api.Controllers
{
    /// <summary>Inventory movements: entries, exits and adjustments that change the stock.</summary>
    [ApiController]
    [Route("api/inventory-movements")]
    [Produces("application/json")]
    [Authorize(Policy = AccessScopes.Read)]
    public sealed class InventoryMovementsController : ControllerBase
    {
        /// <summary>Gets one inventory movement.</summary>
        /// <param name="id">Movement id.</param>
        /// <param name="handler">Query handler (injected).</param>
        /// <param name="cancellationToken">Request cancellation.</param>
        /// <response code="200">The movement.</response>
        /// <response code="404">There is no movement with that id.</response>
        [HttpGet("{id:long}")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<InventoryMovementResponse>> GetInventoryMovementById(
            long id,
            [FromServices] IQueryHandler<GetInventoryMovementByIdQuery, InventoryMovementResponse> handler,
            CancellationToken cancellationToken) =>
            Ok(await handler.HandleAsync(new GetInventoryMovementByIdQuery(id), cancellationToken));
        /// <summary>Registers an entry, an exit or an adjustment and updates the stock in one transaction.</summary>
        /// <remarks>Entry and Exit need a positive quantity; Adjustment adds a positive quantity or subtracts a negative one.
        /// The product row is locked, so simultaneous movements never overwrite each other.</remarks>
        /// <param name="request">Product, type (Entry, Exit or Adjustment), quantity and optional reason, reference and user.</param>
        /// <param name="registerHandler">Command handler (injected).</param>
        /// <param name="readHandler">Query handler (injected).</param>
        /// <param name="cancellationToken">Request cancellation.</param>
        /// <response code="201">The registered movement with the stock before and after.</response>
        /// <response code="400">Invalid fields.</response>
        /// <response code="404">The product does not exist.</response>
        /// <response code="422">The product is inactive, or the movement would leave the stock negative.</response>
        [HttpPost]
        [Authorize(Policy = AccessScopes.Write)]
        [Consumes("application/json")]
        [ProducesResponseType<InventoryMovementResponse>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
        public async Task<ActionResult<InventoryMovementResponse>> RegisterInventoryMovement(
            RegisterInventoryMovementRequest request,
            [FromServices] ICommandHandler<RegisterInventoryMovementCommand, long> registerHandler,
            [FromServices] IQueryHandler<GetInventoryMovementByIdQuery, InventoryMovementResponse> readHandler,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            var id = await registerHandler.HandleAsync(request.ToCommand(), cancellationToken);
            var movement = await readHandler.HandleAsync(new GetInventoryMovementByIdQuery(id), cancellationToken);

            return CreatedAtAction(nameof(GetInventoryMovementById), new { id }, movement);
        }
    }
}

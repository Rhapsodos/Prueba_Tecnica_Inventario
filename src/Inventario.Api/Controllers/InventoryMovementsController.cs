using Inventario.Api.Contracts;
using Inventario.Application.Abstractions;
using Inventario.Application.Movements;
using Inventario.Application.Movements.Commands;
using Inventario.Application.Movements.Queries;
using Microsoft.AspNetCore.Mvc;
namespace Inventario.Api.Controllers
{
    [ApiController]
    [Route("api/inventory-movements")]
    [Produces("application/json")]
    public sealed class InventoryMovementsController : ControllerBase
    {
        [HttpGet("{id:long}")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<InventoryMovementResponse>> GetInventoryMovementById(
            long id,
            [FromServices] IQueryHandler<GetInventoryMovementByIdQuery, InventoryMovementResponse> handler,
            CancellationToken cancellationToken) =>
            Ok(await handler.HandleAsync(new GetInventoryMovementByIdQuery(id), cancellationToken));
        [HttpPost]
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

using Inventario.Api.Contracts;
using Inventario.Api.Security;
using Inventario.Application.Abstractions;
using Inventario.Application.Categories;
using Inventario.Application.Categories.Commands;
using Inventario.Application.Categories.Queries;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
namespace Inventario.Api.Controllers
{
    /// <summary>Product categories. Deleting a category deactivates it; rows are never removed.</summary>
    [ApiController]
    [Route("api/categories")]
    [Produces("application/json")]
    [Authorize(Policy = AccessScopes.Read)]
    public sealed class CategoriesController : ControllerBase
    {
        /// <summary>Lists the categories ordered by name.</summary>
        /// <param name="includeInactive">Also return deactivated categories.</param>
        /// <param name="handler">Query handler (injected).</param>
        /// <param name="cancellationToken">Request cancellation.</param>
        /// <response code="200">The categories.</response>
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> GetCategories(
            [FromQuery] bool includeInactive,
            [FromServices] IQueryHandler<GetCategoriesQuery, IReadOnlyList<CategoryResponse>> handler,
            CancellationToken cancellationToken) =>
            Ok(await handler.HandleAsync(new GetCategoriesQuery(includeInactive), cancellationToken));
        /// <summary>Gets one category.</summary>
        /// <param name="id">Category id.</param>
        /// <param name="handler">Query handler (injected).</param>
        /// <param name="cancellationToken">Request cancellation.</param>
        /// <response code="200">The category.</response>
        /// <response code="404">There is no category with that id.</response>
        [HttpGet("{id:int}")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CategoryResponse>> GetCategoryById(
            int id,
            [FromServices] IQueryHandler<GetCategoryByIdQuery, CategoryResponse> handler,
            CancellationToken cancellationToken) =>
            Ok(await handler.HandleAsync(new GetCategoryByIdQuery(id), cancellationToken));
        /// <summary>Creates an active category.</summary>
        /// <param name="request">Name (unique, case-insensitive) and optional description.</param>
        /// <param name="createHandler">Command handler (injected).</param>
        /// <param name="readHandler">Query handler (injected).</param>
        /// <param name="cancellationToken">Request cancellation.</param>
        /// <response code="201">The created category; the Location header points to it.</response>
        /// <response code="400">Invalid fields.</response>
        /// <response code="409">Another category already has that name.</response>
        [HttpPost]
        [Authorize(Policy = AccessScopes.Write)]
        [Consumes("application/json")]
        [ProducesResponseType<CategoryResponse>(StatusCodes.Status201Created)]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CategoryResponse>> CreateCategory(
            CreateCategoryRequest request,
            [FromServices] ICommandHandler<CreateCategoryCommand, int> createHandler,
            [FromServices] IQueryHandler<GetCategoryByIdQuery, CategoryResponse> readHandler,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            var id = await createHandler.HandleAsync(request.ToCommand(), cancellationToken);
            var category = await readHandler.HandleAsync(new GetCategoryByIdQuery(id), cancellationToken);

            return CreatedAtAction(nameof(GetCategoryById), new { id }, category);
        }
        /// <summary>Replaces the name, description and status of a category.</summary>
        /// <param name="id">Category id.</param>
        /// <param name="request">New values; isActive defaults to true.</param>
        /// <param name="updateHandler">Command handler (injected).</param>
        /// <param name="readHandler">Query handler (injected).</param>
        /// <param name="cancellationToken">Request cancellation.</param>
        /// <response code="200">The updated category.</response>
        /// <response code="400">Invalid fields.</response>
        /// <response code="404">There is no category with that id.</response>
        /// <response code="409">The name is taken, or it would deactivate a category with active products.</response>
        [HttpPut("{id:int}")]
        [Authorize(Policy = AccessScopes.Write)]
        [Consumes("application/json")]
        [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<CategoryResponse>> UpdateCategory(
            int id,
            UpdateCategoryRequest request,
            [FromServices] ICommandHandler<UpdateCategoryCommand, Unit> updateHandler,
            [FromServices] IQueryHandler<GetCategoryByIdQuery, CategoryResponse> readHandler,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            await updateHandler.HandleAsync(request.ToCommand(id), cancellationToken);

            return Ok(await readHandler.HandleAsync(new GetCategoryByIdQuery(id), cancellationToken));
        }
        /// <summary>Deactivates a category (it is never removed). Repeating it is harmless.</summary>
        /// <param name="id">Category id.</param>
        /// <param name="handler">Command handler (injected).</param>
        /// <param name="cancellationToken">Request cancellation.</param>
        /// <response code="204">The category is inactive.</response>
        /// <response code="404">There is no category with that id.</response>
        /// <response code="409">The category still has active products.</response>
        [HttpDelete("{id:int}")]
        [Authorize(Policy = AccessScopes.Write)]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> DeleteCategory(
            int id,
            [FromServices] ICommandHandler<DeleteCategoryCommand, Unit> handler,
            CancellationToken cancellationToken)
        {
            await handler.HandleAsync(new DeleteCategoryCommand(id), cancellationToken);

            return NoContent();
        }
    }
}

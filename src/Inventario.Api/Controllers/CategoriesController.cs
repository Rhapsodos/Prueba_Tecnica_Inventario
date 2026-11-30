using Inventario.Api.Contracts;
using Inventario.Application.Abstractions;
using Inventario.Application.Categories;
using Inventario.Application.Categories.Commands;
using Inventario.Application.Categories.Queries;
using Microsoft.AspNetCore.Mvc;
namespace Inventario.Api.Controllers
{
    [ApiController]
    [Route("api/categories")]
    [Produces("application/json")]
    public sealed class CategoriesController : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<CategoryResponse>>> GetCategories(
            [FromQuery] bool includeInactive,
            [FromServices] IQueryHandler<GetCategoriesQuery, IReadOnlyList<CategoryResponse>> handler,
            CancellationToken cancellationToken) =>
            Ok(await handler.HandleAsync(new GetCategoriesQuery(includeInactive), cancellationToken));
        [HttpGet("{id:int}")]
        [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
        public async Task<ActionResult<CategoryResponse>> GetCategoryById(
            int id,
            [FromServices] IQueryHandler<GetCategoryByIdQuery, CategoryResponse> handler,
            CancellationToken cancellationToken) =>
            Ok(await handler.HandleAsync(new GetCategoryByIdQuery(id), cancellationToken));
        [HttpPost]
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
        [HttpPut("{id:int}")]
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
        [HttpDelete("{id:int}")]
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

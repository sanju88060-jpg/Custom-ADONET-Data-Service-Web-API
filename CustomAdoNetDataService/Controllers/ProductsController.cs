using CustomAdoNetDataService.Models;
using CustomAdoNetDataService.Services;
using Microsoft.AspNetCore.Mvc;

namespace CustomAdoNetDataService.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController : ControllerBase
{
    private readonly ICachedProductService _cachedProductService;

    public ProductsController(ICachedProductService cachedProductService)
    {
        _cachedProductService = cachedProductService;
    }

    // GET /api/products -> Cached disconnected DataSet retrieval
    [HttpGet]
    [ProducesResponseType(typeof(List<ProductDto>), StatusCodes.Status200OK)]
    public ActionResult<List<ProductDto>> GetAll()
    {
        var products = _cachedProductService.GetAllProductsCached();
        return Ok(products);
    }

    // GET /api/products/{id} -> Connected SqlDataReader retrieval
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProductDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var product = await _cachedProductService.GetProductByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return NotFound(new { message = $"Product with ID {id} was not found." });
        }

        return Ok(product);
    }

    // POST /api/products -> Creates product and invalidates cache
    [HttpPost]
    [ProducesResponseType(typeof(ProductDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ProductDto>> Create([FromBody] CreateProductRequest request, CancellationToken cancellationToken)
    {
        var created = await _cachedProductService.CreateProductAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.ProductId }, created);
    }

    // PUT /api/products/{id} -> Updates product and invalidates cache
    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductRequest request, CancellationToken cancellationToken)
    {
        bool updated = await _cachedProductService.UpdateProductAsync(id, request, cancellationToken);
        if (!updated)
        {
            return NotFound(new { message = $"Product with ID {id} was not found." });
        }

        return NoContent();
    }

    // DELETE /api/products/{id} -> Deletes product and invalidates cache
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        bool deleted = await _cachedProductService.DeleteProductAsync(id, cancellationToken);
        if (!deleted)
        {
            return NotFound(new { message = $"Product with ID {id} was not found." });
        }

        return NoContent();
    }
}

using CustomAdoNetDataService.Models;
using CustomAdoNetDataService.Services;
using Microsoft.AspNetCore.Mvc;

namespace CustomAdoNetDataService.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class OrdersController : ControllerBase
{
    private readonly ICachedProductService _cachedProductService;

    public OrdersController(ICachedProductService cachedProductService)
    {
        _cachedProductService = cachedProductService;
    }

    // POST /api/orders -> Executes multi-table transaction and invalidates product cache
    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> CreateOrder([FromBody] CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var order = await _cachedProductService.PlaceOrderAndInvalidateCacheAsync(request, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, order);
    }
}

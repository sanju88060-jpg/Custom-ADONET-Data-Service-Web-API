using CustomAdoNetDataService.Models;

namespace CustomAdoNetDataService.Repositories;

public interface IOrderRepository
{
    Task<OrderResponse> PlaceOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);
}

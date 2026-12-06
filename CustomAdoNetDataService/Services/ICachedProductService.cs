using CustomAdoNetDataService.Models;

namespace CustomAdoNetDataService.Services;

public interface ICachedProductService
{
    List<ProductDto> GetAllProductsCached();
    Task<ProductDto?> GetProductByIdAsync(int productId, CancellationToken cancellationToken = default);
    Task<ProductDto> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateProductAsync(int productId, UpdateProductRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteProductAsync(int productId, CancellationToken cancellationToken = default);
    Task<OrderResponse> PlaceOrderAndInvalidateCacheAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);
    void InvalidateProductsCache();
}

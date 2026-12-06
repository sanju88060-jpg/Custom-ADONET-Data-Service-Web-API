using CustomAdoNetDataService.Models;
using CustomAdoNetDataService.Repositories;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace CustomAdoNetDataService.Services;

public sealed class CachedProductService : ICachedProductService
{
    private const string ProductsListCacheKey = "Products_All_Disconnected";

    private readonly IProductRepository _productRepository;
    private readonly IOrderRepository _orderRepository;
    private readonly IMemoryCache _cache;
    private readonly CacheSettings _cacheSettings;

    public CachedProductService(
        IProductRepository productRepository,
        IOrderRepository orderRepository,
        IMemoryCache cache,
        IOptions<CacheSettings> cacheOptions)
    {
        _productRepository = productRepository;
        _orderRepository = orderRepository;
        _cache = cache;
        _cacheSettings = cacheOptions.Value;
    }

    public List<ProductDto> GetAllProductsCached()
    {
        if (_cache.TryGetValue(ProductsListCacheKey, out List<ProductDto>? cachedProducts) && cachedProducts is not null)
        {
            return cachedProducts;
        }

        // Populate from disconnected ADO.NET DataSet retrieval and apply configurable expiration
        var freshProducts = _productRepository.GetAllProductsDisconnected();
        int expirationSeconds = Math.Max(1, _cacheSettings.ProductsCacheExpirationSeconds);

        var entryOptions = new MemoryCacheEntryOptions()
            .SetAbsoluteExpiration(TimeSpan.FromSeconds(expirationSeconds));

        _cache.Set(ProductsListCacheKey, freshProducts, entryOptions);
        return freshProducts;
    }

    public Task<ProductDto?> GetProductByIdAsync(int productId, CancellationToken cancellationToken = default)
    {
        return _productRepository.GetByIdAsync(productId, cancellationToken);
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var created = await _productRepository.CreateAsync(request, cancellationToken);
        InvalidateProductsCache();
        return created;
    }

    public async Task<bool> UpdateProductAsync(int productId, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        bool updated = await _productRepository.UpdateAsync(productId, request, cancellationToken);
        if (updated)
        {
            InvalidateProductsCache();
        }

        return updated;
    }

    public async Task<bool> DeleteProductAsync(int productId, CancellationToken cancellationToken = default)
    {
        bool deleted = await _productRepository.DeleteAsync(productId, cancellationToken);
        if (deleted)
        {
            InvalidateProductsCache();
        }

        return deleted;
    }

    public async Task<OrderResponse> PlaceOrderAndInvalidateCacheAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        var order = await _orderRepository.PlaceOrderAsync(request, cancellationToken);
        // Stock quantities changed across products; invalidate cached product list
        InvalidateProductsCache();
        return order;
    }

    public void InvalidateProductsCache()
    {
        _cache.Remove(ProductsListCacheKey);
    }
}

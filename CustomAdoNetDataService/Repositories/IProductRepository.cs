using CustomAdoNetDataService.Models;

namespace CustomAdoNetDataService.Repositories;

public interface IProductRepository
{
    // Connected ADO.NET CRUD operations using SqlConnection, SqlCommand, and SqlDataReader
    Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default);
    Task<ProductDto?> GetByIdAsync(int productId, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(int productId, UpdateProductRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int productId, CancellationToken cancellationToken = default);

    // Disconnected ADO.NET retrieval using SqlDataAdapter and DataSet
    List<ProductDto> GetAllProductsDisconnected();
}

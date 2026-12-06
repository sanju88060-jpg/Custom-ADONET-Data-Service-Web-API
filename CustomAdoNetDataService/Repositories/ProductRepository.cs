using System.Data;
using CustomAdoNetDataService.Exceptions;
using CustomAdoNetDataService.Models;
using Microsoft.Data.SqlClient;

namespace CustomAdoNetDataService.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly string _connectionString;

    public ProductRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");
    }

    // Connected CREATE using SqlConnection + SqlCommand + parameterized query
    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO dbo.Products (Name, Price, StockQuantity, UpdatedAt)
            OUTPUT INSERTED.ProductId, INSERTED.Name, INSERTED.Price, INSERTED.StockQuantity, INSERTED.UpdatedAt
            VALUES (@Name, @Price, @StockQuantity, SYSUTCDATETIME());";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);

        command.Parameters.Add(new SqlParameter("@Name", SqlDbType.NVarChar, 150) { Value = request.Name.Trim() });
        command.Parameters.Add(new SqlParameter("@Price", SqlDbType.Decimal)
        {
            Precision = 18,
            Scale = 2,
            Value = request.Price
        });
        command.Parameters.Add(new SqlParameter("@StockQuantity", SqlDbType.Int) { Value = request.StockQuantity });

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("Failed to insert product and retrieve generated record.");
        }

        return MapProduct(reader);
    }

    // Connected READ BY ID using SqlConnection + SqlCommand + SqlDataReader (CommandBehavior.SingleRow)
    public async Task<ProductDto?> GetByIdAsync(int productId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT ProductId, Name, Price, StockQuantity, UpdatedAt
            FROM dbo.Products
            WHERE ProductId = @ProductId;";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@ProductId", SqlDbType.Int) { Value = productId });

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapProduct(reader);
    }

    // Connected UPDATE using SqlConnection + SqlCommand + parameterized query
    public async Task<bool> UpdateAsync(int productId, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE dbo.Products
            SET Name = @Name,
                Price = @Price,
                StockQuantity = @StockQuantity,
                UpdatedAt = SYSUTCDATETIME()
            WHERE ProductId = @ProductId;";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);

        command.Parameters.Add(new SqlParameter("@ProductId", SqlDbType.Int) { Value = productId });
        command.Parameters.Add(new SqlParameter("@Name", SqlDbType.NVarChar, 150) { Value = request.Name.Trim() });
        command.Parameters.Add(new SqlParameter("@Price", SqlDbType.Decimal)
        {
            Precision = 18,
            Scale = 2,
            Value = request.Price
        });
        command.Parameters.Add(new SqlParameter("@StockQuantity", SqlDbType.Int) { Value = request.StockQuantity });

        await connection.OpenAsync(cancellationToken);
        int affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }

    // Connected DELETE using SqlConnection + SqlCommand; maps FK violation (547) to ConflictException
    public async Task<bool> DeleteAsync(int productId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.Products
            WHERE ProductId = @ProductId;";

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add(new SqlParameter("@ProductId", SqlDbType.Int) { Value = productId });

        try
        {
            await connection.OpenAsync(cancellationToken);
            int affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
            return affectedRows > 0;
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            throw new ConflictException($"Cannot delete product {productId} because it is referenced by existing orders.");
        }
    }

    // Disconnected ADO.NET retrieval using SqlDataAdapter and DataSet; adapter manages connection open/close
    public List<ProductDto> GetAllProductsDisconnected()
    {
        const string sql = @"
            SELECT ProductId, Name, Price, StockQuantity, UpdatedAt
            FROM dbo.Products
            ORDER BY ProductId ASC;";

        using var adapter = new SqlDataAdapter(sql, _connectionString);
        using var dataSet = new DataSet("EcommerceDataSet");

        adapter.Fill(dataSet, "Products");

        var products = new List<ProductDto>();
        if (!dataSet.Tables.Contains("Products"))
        {
            return products;
        }

        foreach (DataRow row in dataSet.Tables["Products"]!.Rows)
        {
            products.Add(new ProductDto
            {
                ProductId = Convert.ToInt32(row["ProductId"]),
                Name = Convert.ToString(row["Name"]) ?? string.Empty,
                Price = Convert.ToDecimal(row["Price"]),
                StockQuantity = Convert.ToInt32(row["StockQuantity"]),
                UpdatedAt = Convert.ToDateTime(row["UpdatedAt"])
            });
        }

        return products;
    }

    private static ProductDto MapProduct(SqlDataReader reader)
    {
        int ordId = reader.GetOrdinal("ProductId");
        int ordName = reader.GetOrdinal("Name");
        int ordPrice = reader.GetOrdinal("Price");
        int ordStock = reader.GetOrdinal("StockQuantity");
        int ordUpdated = reader.GetOrdinal("UpdatedAt");

        return new ProductDto
        {
            ProductId = reader.GetInt32(ordId),
            Name = reader.GetString(ordName),
            Price = reader.GetDecimal(ordPrice),
            StockQuantity = reader.GetInt32(ordStock),
            UpdatedAt = reader.GetDateTime(ordUpdated)
        };
    }
}

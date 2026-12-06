using System.Data;
using CustomAdoNetDataService.Exceptions;
using CustomAdoNetDataService.Models;
using Microsoft.Data.SqlClient;

namespace CustomAdoNetDataService.Repositories;

public sealed class OrderRepository : IOrderRepository
{
    private readonly string _connectionString;

    public OrderRepository(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing.");
    }

    public async Task<OrderResponse> PlaceOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ArgumentException("Order must contain at least one item.");
        }

        // Aggregate duplicate ProductIds cleanly so stock checks and deductions are exact
        var aggregatedItems = request.Items
            .GroupBy(i => i.ProductId)
            .Select(g => new OrderItemRequest
            {
                ProductId = g.Key,
                Quantity = g.Sum(x => x.Quantity)
            })
            .ToList();

        if (aggregatedItems.Any(i => i.ProductId <= 0 || i.Quantity <= 0))
        {
            throw new ArgumentException("Each order item must have a valid ProductId and Quantity greater than zero.");
        }

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        // Begin atomic transaction across Products, Orders, and OrderItems
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);

        try
        {
            var verifiedLines = new List<(int ProductId, int Quantity, decimal UnitPrice)>();
            decimal totalAmount = 0m;

            const string selectProductSql = @"
                SELECT Price, StockQuantity
                FROM dbo.Products WITH (UPDLOCK, ROWLOCK)
                WHERE ProductId = @ProductId;";

            // Step 1: Lock & validate each product and calculate total server-side
            foreach (var item in aggregatedItems)
            {
                await using var selectCmd = new SqlCommand(selectProductSql, connection, transaction);
                selectCmd.Parameters.Add(new SqlParameter("@ProductId", SqlDbType.Int) { Value = item.ProductId });

                decimal unitPrice;
                int availableStock;

                await using (var reader = await selectCmd.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken))
                {
                    if (!await reader.ReadAsync(cancellationToken))
                    {
                        throw new NotFoundException($"Product with ID {item.ProductId} was not found.");
                    }

                    unitPrice = reader.GetDecimal(reader.GetOrdinal("Price"));
                    availableStock = reader.GetInt32(reader.GetOrdinal("StockQuantity"));
                }

                if (availableStock < item.Quantity)
                {
                    throw new InsufficientStockException(
                        $"Insufficient stock for Product {item.ProductId}. Requested: {item.Quantity}, Available: {availableStock}.");
                }

                verifiedLines.Add((item.ProductId, item.Quantity, unitPrice));
                totalAmount += unitPrice * item.Quantity;
            }

            // Step 2: Insert into Orders and retrieve generated OrderId
            const string insertOrderSql = @"
                INSERT INTO dbo.Orders (CustomerName, OrderDate, TotalAmount)
                OUTPUT INSERTED.OrderId, INSERTED.OrderDate
                VALUES (@CustomerName, SYSUTCDATETIME(), @TotalAmount);";

            int orderId;
            DateTime orderDate;

            await using (var insertOrderCmd = new SqlCommand(insertOrderSql, connection, transaction))
            {
                insertOrderCmd.Parameters.Add(new SqlParameter("@CustomerName", SqlDbType.NVarChar, 150) { Value = request.CustomerName.Trim() });
                insertOrderCmd.Parameters.Add(new SqlParameter("@TotalAmount", SqlDbType.Decimal)
                {
                    Precision = 18,
                    Scale = 2,
                    Value = totalAmount
                });

                await using var orderReader = await insertOrderCmd.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken);
                if (!await orderReader.ReadAsync(cancellationToken))
                {
                    throw new InvalidOperationException("Failed to create order header.");
                }

                orderId = orderReader.GetInt32(0);
                orderDate = orderReader.GetDateTime(1);
            }

            // Step 3: Insert OrderItems and decrement Products.StockQuantity
            const string insertItemSql = @"
                INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice)
                VALUES (@OrderId, @ProductId, @Quantity, @UnitPrice);";

            const string decrementStockSql = @"
                UPDATE dbo.Products
                SET StockQuantity = StockQuantity - @Quantity,
                    UpdatedAt = SYSUTCDATETIME()
                WHERE ProductId = @ProductId;";

            var responseItems = new List<OrderItemSummaryDto>();

            foreach (var line in verifiedLines)
            {
                await using var itemCmd = new SqlCommand(insertItemSql, connection, transaction);
                itemCmd.Parameters.Add(new SqlParameter("@OrderId", SqlDbType.Int) { Value = orderId });
                itemCmd.Parameters.Add(new SqlParameter("@ProductId", SqlDbType.Int) { Value = line.ProductId });
                itemCmd.Parameters.Add(new SqlParameter("@Quantity", SqlDbType.Int) { Value = line.Quantity });
                itemCmd.Parameters.Add(new SqlParameter("@UnitPrice", SqlDbType.Decimal)
                {
                    Precision = 18,
                    Scale = 2,
                    Value = line.UnitPrice
                });
                await itemCmd.ExecuteNonQueryAsync(cancellationToken);

                await using var stockCmd = new SqlCommand(decrementStockSql, connection, transaction);
                stockCmd.Parameters.Add(new SqlParameter("@ProductId", SqlDbType.Int) { Value = line.ProductId });
                stockCmd.Parameters.Add(new SqlParameter("@Quantity", SqlDbType.Int) { Value = line.Quantity });
                int updatedRows = await stockCmd.ExecuteNonQueryAsync(cancellationToken);

                if (updatedRows == 0)
                {
                    throw new InvalidOperationException($"Failed to decrement stock for Product {line.ProductId}.");
                }

                responseItems.Add(new OrderItemSummaryDto
                {
                    ProductId = line.ProductId,
                    Quantity = line.Quantity,
                    UnitPrice = line.UnitPrice,
                    LineTotal = line.UnitPrice * line.Quantity
                });
            }

            // Commit only after all multi-table operations succeed
            await transaction.CommitAsync(cancellationToken);

            return new OrderResponse
            {
                OrderId = orderId,
                CustomerName = request.CustomerName.Trim(),
                OrderDate = orderDate,
                TotalAmount = totalAmount,
                Items = responseItems
            };
        }
        catch
        {
            // Roll back on any domain or database error so partial writes never persist
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
            catch
            {
                // Ignore rollback failure if connection already faulted
            }

            throw;
        }
    }
}

# Develop a Custom ADO.NET Data Service with Caching and Web API Endpoints

An ASP.NET Core (.NET 8) REST Web API solution implementing a layered ADO.NET data access layer with both **connected** (`SqlConnection`, `SqlCommand`, `SqlDataReader`) and **disconnected** (`SqlDataAdapter`, `DataSet`) models, ACID multi-table transactions (`SqlTransaction`), configurable in-memory caching (`IMemoryCache`), and centralized JSON exception handling.

## Architecture Overview

```text
Client / Swagger UI
       |
       v
Controllers (ProductsController, OrdersController)
       |
       v
Caching Service (ICachedProductService / CachedProductService -> IMemoryCache)
       |
       +-- ProductRepository (Connected CRUD + Disconnected DataSet)
       +-- OrderRepository   (Multi-Table Transaction: Commit / Rollback)
       |
       v
SQL Server (Products, Orders, OrderItems)
```

## Key Features Implemented

1. **Connected ADO.NET CRUD (`ProductRepository`)**
   - Uses `Microsoft.Data.SqlClient` (`SqlConnection`, `SqlCommand`, `SqlDataReader`) with explicit `SqlParameter` types (`SqlDbType`) to prevent SQL injection.
   - Handles Create, Read by ID (`CommandBehavior.SingleRow`), Update, and Delete (including `409 Conflict` when a product is referenced by existing orders).
2. **Disconnected ADO.NET Retrieval (`GetAllProductsDisconnected`)**
   - Uses `SqlDataAdapter` and `DataSet` (`adapter.Fill(dataSet, "Products")`) to load product data and map `DataRow` entries into `List<ProductDto>`.
3. **Multi-Table Transaction Handling (`OrderRepository.PlaceOrderAsync`)**
   - Executes stock validation (`WITH (UPDLOCK, ROWLOCK)`), server-side `TotalAmount` calculation, `Orders` insertion, `OrderItems` insertion, and `Products.StockQuantity` decrement inside a single `SqlTransaction`.
   - Commits only if every step succeeds; rolls back (`RollbackAsync`) on any validation, stock, or SQL error.
4. **Configurable Caching & Invalidation (`CachedProductService`)**
   - Reads `CacheSettings:ProductsCacheExpirationSeconds` from `appsettings.json`.
   - Invalidates cached product list entries whenever a product is created, updated, deleted, or when an order updates stock.
5. **REST Endpoints & Global Exception Middleware**
   - `GET /api/products`
   - `GET /api/products/{id:int}`
   - `POST /api/products`
   - `PUT /api/products/{id:int}`
   - `DELETE /api/products/{id:int}`
   - `POST /api/orders`

## How to Run Locally

1. **Prerequisites:**
   - .NET 8 SDK
   - SQL Server (Express / Developer / LocalDB)
2. **Database Setup:**
   - Execute `schema.sql` in SQL Server Management Studio (SSMS) or `sqlcmd` to create `EcommerceAdoNetDb`, tables (`Products`, `Orders`, `OrderItems`), constraints, and seed records.
3. **Configuration:**
   - Update `ConnectionStrings:DefaultConnection` in `appsettings.json` if your SQL Server instance name differs.
4. **Run API:**
   ```bash
   dotnet restore
   dotnet build
   dotnet run
   ```
5. **Test via Swagger:**
   - Open `https://localhost:<port>/swagger` in your browser.

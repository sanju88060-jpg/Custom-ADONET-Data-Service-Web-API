IF DB_ID(N'EcommerceAdoNetDb') IS NULL
BEGIN
    CREATE DATABASE EcommerceAdoNetDb;
END
GO

USE EcommerceAdoNetDb;
GO

IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NOT NULL DROP TABLE dbo.OrderItems;
IF OBJECT_ID(N'dbo.Orders', N'U') IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID(N'dbo.Products', N'U') IS NOT NULL DROP TABLE dbo.Products;
GO

CREATE TABLE dbo.Products
(
    ProductId     INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
    Name          NVARCHAR(150)     NOT NULL,
    Price         DECIMAL(18,2)     NOT NULL CONSTRAINT CK_Products_Price CHECK (Price >= 0),
    StockQuantity INT               NOT NULL CONSTRAINT CK_Products_Stock CHECK (StockQuantity >= 0),
    UpdatedAt     DATETIME2         NOT NULL CONSTRAINT DF_Products_UpdatedAt DEFAULT SYSUTCDATETIME()
);
GO

CREATE TABLE dbo.Orders
(
    OrderId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
    CustomerName NVARCHAR(150)     NOT NULL,
    OrderDate    DATETIME2         NOT NULL CONSTRAINT DF_Orders_OrderDate DEFAULT SYSUTCDATETIME(),
    TotalAmount  DECIMAL(18,2)     NOT NULL CONSTRAINT CK_Orders_TotalAmount CHECK (TotalAmount >= 0)
);
GO

CREATE TABLE dbo.OrderItems
(
    OrderItemId INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_OrderItems PRIMARY KEY,
    OrderId     INT               NOT NULL CONSTRAINT FK_OrderItems_Orders FOREIGN KEY REFERENCES dbo.Orders(OrderId),
    ProductId   INT               NOT NULL CONSTRAINT FK_OrderItems_Products FOREIGN KEY REFERENCES dbo.Products(ProductId),
    Quantity    INT               NOT NULL CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0),
    UnitPrice   DECIMAL(18,2)     NOT NULL CONSTRAINT CK_OrderItems_UnitPrice CHECK (UnitPrice >= 0)
);
GO

CREATE INDEX IX_OrderItems_OrderId ON dbo.OrderItems(OrderId);
CREATE INDEX IX_OrderItems_ProductId ON dbo.OrderItems(ProductId);
GO

-- Sample seed data
INSERT INTO dbo.Products (Name, Price, StockQuantity)
VALUES
    (N'Wireless Mechanical Keyboard', 3499.00, 25),
    (N'USB-C Hub 7-in-1', 1899.50, 40),
    (N'Ergonomic Mouse', 1299.00, 15),
    (N'27-inch IPS Monitor', 16499.00, 10);

INSERT INTO dbo.Orders (CustomerName, TotalAmount)
VALUES
    (N'Aarav Sharma', 4798.00);

INSERT INTO dbo.OrderItems (OrderId, ProductId, Quantity, UnitPrice)
VALUES
    (1, 1, 1, 3499.00),
    (1, 3, 1, 1299.00);
GO

-- QuickBite Real-Time Delivery Processing System
-- Run this script against your Azure SQL Database (FoodeliverySystemdb) before starting the application.

CREATE TABLE Orders (
    OrderID NVARCHAR(50) PRIMARY KEY,
    CustomerName NVARCHAR(100) NOT NULL,
    RestaurantName NVARCHAR(100) NOT NULL,
    FoodItems NVARCHAR(MAX) NOT NULL,
    OrderAmount DECIMAL(10,2) NOT NULL,
    DeliveryAddress NVARCHAR(255) NOT NULL,
    OrderTime DATETIME NOT NULL,
    OrderStatus NVARCHAR(50) NOT NULL,
    DriverStatus NVARCHAR(50) NOT NULL,
    PaymentStatus NVARCHAR(50) NOT NULL,
    CreatedAt DATETIME DEFAULT GETDATE()
);

CREATE TABLE ProcessedOrders (
    ProcessedID INT IDENTITY(1,1) PRIMARY KEY,
    OrderID NVARCHAR(50),
    ProcessedStatus NVARCHAR(50),
    ProcessingNotes NVARCHAR(255),
    ProcessingTime DATETIME DEFAULT GETDATE()
);

CREATE TABLE OrderAnalytics (
    AnalyticsID INT IDENTITY(1,1) PRIMARY KEY,
    RestaurantName NVARCHAR(100),
    TotalOrders INT,
    TotalRevenue DECIMAL(10,2),
    LastUpdated DATETIME DEFAULT GETDATE()
);

CREATE TABLE ErrorLogs (
    ErrorID INT IDENTITY(1,1) PRIMARY KEY,
    OrderID NVARCHAR(50),
    ErrorMessage NVARCHAR(255),
    ErrorData NVARCHAR(MAX),
    ErrorTime DATETIME DEFAULT GETDATE()
);

CREATE INDEX IX_Orders_RestaurantName ON Orders(RestaurantName);
CREATE INDEX IX_Orders_OrderStatus ON Orders(OrderStatus);
CREATE INDEX IX_Orders_OrderTime ON Orders(OrderTime);
CREATE INDEX IX_Orders_PaymentStatus ON Orders(PaymentStatus);

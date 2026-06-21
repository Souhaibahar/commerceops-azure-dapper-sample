IF DB_ID(N'CommerceOps') IS NULL
BEGIN
    CREATE DATABASE CommerceOps;
END;
GO

USE CommerceOps;
GO

CREATE TABLE dbo.Suppliers
(
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Suppliers PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL,
    Status NVARCHAR(50) NOT NULL,
    CreatedAtUtc DATETIMEOFFSET(7) NOT NULL
);
GO

CREATE TABLE dbo.Products
(
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
    Sku NVARCHAR(80) NOT NULL,
    Name NVARCHAR(250) NOT NULL,
    Brand NVARCHAR(150) NOT NULL,
    Description NVARCHAR(1000) NOT NULL,
    Status NVARCHAR(50) NOT NULL,
    CurrentPrice DECIMAL(18, 2) NOT NULL,
    ReorderPoint INT NOT NULL,
    UpdatedAtUtc DATETIMEOFFSET(7) NOT NULL,
    CONSTRAINT UQ_Products_Sku UNIQUE (Sku)
);
GO

CREATE TABLE dbo.SupplierOffers
(
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SupplierOffers PRIMARY KEY,
    SupplierId BIGINT NOT NULL,
    ProductId BIGINT NOT NULL,
    SupplierSku NVARCHAR(100) NOT NULL,
    UnitCost DECIMAL(18, 2) NOT NULL,
    LeadTimeDays INT NOT NULL,
    IsPreferred BIT NOT NULL,
    UpdatedAtUtc DATETIMEOFFSET(7) NOT NULL,
    CONSTRAINT FK_SupplierOffers_Suppliers FOREIGN KEY (SupplierId) REFERENCES dbo.Suppliers(Id),
    CONSTRAINT FK_SupplierOffers_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id)
);
GO

CREATE TABLE dbo.InventorySnapshots
(
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_InventorySnapshots PRIMARY KEY,
    ProductId BIGINT NOT NULL,
    QuantityOnHand INT NOT NULL,
    SnapshotAtUtc DATETIMEOFFSET(7) NOT NULL,
    CONSTRAINT FK_InventorySnapshots_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id)
);
GO

CREATE TABLE dbo.SalesVelocitySnapshots
(
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SalesVelocitySnapshots PRIMARY KEY,
    ProductId BIGINT NOT NULL,
    SnapshotDate DATE NOT NULL,
    QuantitySold INT NOT NULL,
    CONSTRAINT FK_SalesVelocitySnapshots_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id)
);
GO

CREATE TABLE dbo.ProductImportRuns
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ProductImportRuns PRIMARY KEY,
    SupplierId BIGINT NOT NULL,
    SourceFileName NVARCHAR(300) NOT NULL,
    Status NVARCHAR(50) NOT NULL,
    TotalRows INT NOT NULL CONSTRAINT DF_ProductImportRuns_TotalRows DEFAULT 0,
    ProcessedRows INT NOT NULL CONSTRAINT DF_ProductImportRuns_ProcessedRows DEFAULT 0,
    FailedRows INT NOT NULL CONSTRAINT DF_ProductImportRuns_FailedRows DEFAULT 0,
    CreatedAtUtc DATETIMEOFFSET(7) NOT NULL,
    CompletedAtUtc DATETIMEOFFSET(7) NULL,
    CorrelationId NVARCHAR(100) NOT NULL,
    CONSTRAINT FK_ProductImportRuns_Suppliers FOREIGN KEY (SupplierId) REFERENCES dbo.Suppliers(Id)
);
GO

CREATE TABLE dbo.ProductImportItems
(
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProductImportItems PRIMARY KEY,
    ImportRunId UNIQUEIDENTIFIER NOT NULL,
    RowNumber INT NOT NULL,
    Sku NVARCHAR(80) NOT NULL,
    Status NVARCHAR(50) NOT NULL,
    ErrorMessage NVARCHAR(1000) NULL,
    ProcessedAtUtc DATETIMEOFFSET(7) NULL,
    CONSTRAINT FK_ProductImportItems_ProductImportRuns FOREIGN KEY (ImportRunId) REFERENCES dbo.ProductImportRuns(Id)
);
GO

CREATE TABLE dbo.ProcurementForecastRuns
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ProcurementForecastRuns PRIMARY KEY,
    ForecastDate DATE NOT NULL,
    Status NVARCHAR(50) NOT NULL,
    CreatedAtUtc DATETIMEOFFSET(7) NOT NULL,
    CompletedAtUtc DATETIMEOFFSET(7) NULL,
    CorrelationId NVARCHAR(100) NOT NULL
);
GO

CREATE TABLE dbo.ProcurementRecommendations
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_ProcurementRecommendations PRIMARY KEY,
    ForecastRunId UNIQUEIDENTIFIER NOT NULL,
    ProductId BIGINT NOT NULL,
    Sku NVARCHAR(80) NOT NULL,
    ProductName NVARCHAR(250) NOT NULL,
    CurrentOnHand INT NOT NULL,
    DailySalesVelocity DECIMAL(18, 4) NOT NULL,
    SupplierLeadTimeDays INT NOT NULL,
    RecommendedOrderQuantity INT NOT NULL,
    EstimatedStockoutDays DECIMAL(18, 2) NOT NULL,
    EstimatedOrderCost DECIMAL(18, 2) NOT NULL,
    CreatedAtUtc DATETIMEOFFSET(7) NOT NULL,
    CONSTRAINT FK_ProcurementRecommendations_Runs FOREIGN KEY (ForecastRunId) REFERENCES dbo.ProcurementForecastRuns(Id),
    CONSTRAINT FK_ProcurementRecommendations_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(Id)
);
GO

CREATE TABLE dbo.OutboxMessages
(
    Id UNIQUEIDENTIFIER NOT NULL CONSTRAINT PK_OutboxMessages PRIMARY KEY,
    MessageType NVARCHAR(200) NOT NULL,
    Payload NVARCHAR(MAX) NOT NULL,
    Status NVARCHAR(50) NOT NULL,
    CreatedAtUtc DATETIMEOFFSET(7) NOT NULL,
    ProcessedAtUtc DATETIMEOFFSET(7) NULL,
    RetryCount INT NOT NULL CONSTRAINT DF_OutboxMessages_RetryCount DEFAULT 0
);
GO

CREATE TABLE dbo.IdempotencyKeys
(
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_IdempotencyKeys PRIMARY KEY,
    OperationName NVARCHAR(100) NOT NULL,
    IdempotencyKey NVARCHAR(200) NOT NULL,
    ResourceId UNIQUEIDENTIFIER NULL,
    CreatedAtUtc DATETIMEOFFSET(7) NOT NULL,
    CONSTRAINT UQ_IdempotencyKeys_Operation_Key UNIQUE (OperationName, IdempotencyKey)
);
GO

CREATE TABLE dbo.IntegrationAuditLog
(
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_IntegrationAuditLog PRIMARY KEY,
    CorrelationId NVARCHAR(100) NOT NULL,
    MessageType NVARCHAR(200) NOT NULL,
    Direction NVARCHAR(20) NOT NULL,
    Status NVARCHAR(50) NOT NULL,
    Detail NVARCHAR(1000) NULL,
    CreatedAtUtc DATETIMEOFFSET(7) NOT NULL
);
GO

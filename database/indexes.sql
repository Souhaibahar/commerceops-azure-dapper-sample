USE CommerceOps;
GO

CREATE INDEX IX_Products_Status_Sku
ON dbo.Products (Status, Sku)
INCLUDE (Name, Brand, CurrentPrice, UpdatedAtUtc);
GO

CREATE INDEX IX_InventorySnapshots_Product_Snapshot
ON dbo.InventorySnapshots (ProductId, SnapshotAtUtc DESC)
INCLUDE (QuantityOnHand);
GO

CREATE INDEX IX_SupplierOffers_Product_Preferred
ON dbo.SupplierOffers (ProductId, IsPreferred, UpdatedAtUtc DESC)
INCLUDE (SupplierId, UnitCost, LeadTimeDays);
GO

CREATE INDEX IX_SalesVelocitySnapshots_Product_Date
ON dbo.SalesVelocitySnapshots (ProductId, SnapshotDate)
INCLUDE (QuantitySold);
GO

CREATE INDEX IX_ProductImportRuns_Correlation
ON dbo.ProductImportRuns (CorrelationId)
INCLUDE (Status, CreatedAtUtc, CompletedAtUtc);
GO

CREATE INDEX IX_OutboxMessages_Status_Created
ON dbo.OutboxMessages (Status, CreatedAtUtc)
INCLUDE (MessageType, RetryCount);
GO

CREATE INDEX IX_ProcurementRecommendations_Stockout
ON dbo.ProcurementRecommendations (EstimatedStockoutDays, CreatedAtUtc DESC)
INCLUDE (Sku, ProductName, RecommendedOrderQuantity);
GO

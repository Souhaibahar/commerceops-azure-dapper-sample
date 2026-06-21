USE CommerceOps;
GO

INSERT INTO dbo.Suppliers (Name, Status, CreatedAtUtc)
VALUES
    (N'Northwind Supply', N'Active', SYSUTCDATETIME()),
    (N'Contoso Wholesale', N'Active', SYSUTCDATETIME());
GO

INSERT INTO dbo.Products (Sku, Name, Brand, Description, Status, CurrentPrice, ReorderPoint, UpdatedAtUtc)
VALUES
    (N'SKU-100', N'Travel Backpack', N'Northwind', N'Carry-on backpack with laptop compartment.', N'Active', 74.95, 20, SYSUTCDATETIME()),
    (N'SKU-200', N'Insulated Bottle', N'Contoso', N'Stainless steel insulated bottle.', N'Active', 21.50, 50, SYSUTCDATETIME()),
    (N'SKU-300', N'Laptop Sleeve', N'Fabrikam', N'Protective sleeve for 14 inch laptops.', N'Active', 32.00, 10, SYSUTCDATETIME());
GO

INSERT INTO dbo.SupplierOffers (SupplierId, ProductId, SupplierSku, UnitCost, LeadTimeDays, IsPreferred, UpdatedAtUtc)
SELECT s.Id, p.Id, CONCAT(N'SUP-', p.Sku), p.CurrentPrice * 0.55, 7, 1, SYSUTCDATETIME()
FROM dbo.Products p
CROSS APPLY (SELECT TOP (1) Id FROM dbo.Suppliers ORDER BY Id) s;
GO

INSERT INTO dbo.InventorySnapshots (ProductId, QuantityOnHand, SnapshotAtUtc)
SELECT Id,
       CASE Sku WHEN N'SKU-100' THEN 12 WHEN N'SKU-200' THEN 200 ELSE 25 END,
       SYSUTCDATETIME()
FROM dbo.Products;
GO

INSERT INTO dbo.SalesVelocitySnapshots (ProductId, SnapshotDate, QuantitySold)
SELECT p.Id, DATEADD(day, -v.DayOffset, CONVERT(date, SYSUTCDATETIME())), v.QuantitySold
FROM dbo.Products p
CROSS APPLY
(
    VALUES
        (1, CASE p.Sku WHEN N'SKU-100' THEN 6 WHEN N'SKU-200' THEN 5 ELSE 1 END),
        (2, CASE p.Sku WHEN N'SKU-100' THEN 5 WHEN N'SKU-200' THEN 4 ELSE 1 END),
        (3, CASE p.Sku WHEN N'SKU-100' THEN 7 WHEN N'SKU-200' THEN 6 ELSE 1 END)
) v(DayOffset, QuantitySold);
GO

SELECT
    p.Id AS ProductId,
    p.Sku,
    p.Name AS ProductName,
    COALESCE(inv.QuantityOnHand, 0) AS CurrentOnHand,
    p.ReorderPoint,
    COALESCE(velocity.DailySalesVelocity, 0) AS DailySalesVelocity,
    COALESCE(offer.LeadTimeDays, 7) AS SupplierLeadTimeDays,
    COALESCE(offer.UnitCost, 0) AS UnitCost
FROM dbo.Products p
OUTER APPLY
(
    SELECT TOP (1) i.QuantityOnHand
    FROM dbo.InventorySnapshots i
    WHERE i.ProductId = p.Id
    ORDER BY i.SnapshotAtUtc DESC
) inv
OUTER APPLY
(
    SELECT TOP (1) so.LeadTimeDays, so.UnitCost
    FROM dbo.SupplierOffers so
    WHERE so.ProductId = p.Id
      AND so.IsPreferred = 1
    ORDER BY so.UpdatedAtUtc DESC
) offer
OUTER APPLY
(
    SELECT AVG(CAST(s.QuantitySold AS decimal(18, 4))) AS DailySalesVelocity
    FROM dbo.SalesVelocitySnapshots s
    WHERE s.ProductId = p.Id
      AND s.SnapshotDate >= DATEADD(day, -14, CONVERT(date, SYSUTCDATETIME()))
) velocity
WHERE p.Status = 'Active';

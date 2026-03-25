namespace CleanBrilliant.Domain.Entity
{
    public enum MovementCategory
    {
        FAST,
        SLOW,
        NON_MOVING
    }

    public class InventoryMovementSnapshot
    {
        public int InventorySnapshotId { get; private set; }
        public int ProductId { get; private set; }
        public DateOnly PeriodStart { get; private set; }
        public DateOnly PeriodEnd { get; private set; }
        public int TotalOutboundQty { get; private set; }
        public decimal SalesVelocity { get; private set; }
        public int DaysInStock { get; private set; }
        public int DaysSinceLastOutbound { get; private set; }
        public int CurrentStock { get; private set; }
        public DateOnly? LastOutboundDate { get; private set; }
        public MovementCategory MovementCategory { get; private set; }
        public DateTime GeneratedAt { get; private set; }

        private InventoryMovementSnapshot() { }

        public InventoryMovementSnapshot(
            int productId,
            DateOnly periodStart,
            DateOnly periodEnd,
            int totalOutboundQty,
            decimal salesVelocity,
            int daysInStock,
            int? daysSinceLastOutbound,
            MovementCategory movementCategory,
            DateTime? generatedAt = null,
            int inventorySnapshotId = 0)
        {
            if (productId <= 0)
                throw new ArgumentException("ProductId must be greater than zero.");

            if (periodEnd < periodStart)
                throw new ArgumentException("PeriodEnd cannot be before PeriodStart.");

            if (totalOutboundQty < 0)
                throw new ArgumentException("TotalOutboundQty cannot be negative.");

            if (salesVelocity < 0)
                throw new ArgumentException("SalesVelocity cannot be negative.");

            if (daysInStock < 0)
                throw new ArgumentException("DaysInStock cannot be negative.");

            if (daysSinceLastOutbound.HasValue && daysSinceLastOutbound.Value < 0)
                throw new ArgumentException("DaysSinceLastOutbound cannot be negative.");

            InventorySnapshotId = inventorySnapshotId;
            ProductId = productId;
            PeriodStart = periodStart;
            PeriodEnd = periodEnd;
            TotalOutboundQty = totalOutboundQty;
            SalesVelocity = salesVelocity;
            DaysInStock = daysInStock;
            DaysSinceLastOutbound = daysSinceLastOutbound ?? daysInStock;
            MovementCategory = movementCategory;
            GeneratedAt = generatedAt ?? DateTime.UtcNow;
        }

        public int GetInventorySnapshotId() => InventorySnapshotId;
        public void SetInventorySnapshotId(int inventorySnapshotId) => InventorySnapshotId = inventorySnapshotId;

        public int GetProductId() => ProductId;
        public void SetProductId(int productId)
        {
            if (productId <= 0)
                throw new ArgumentException("ProductId must be greater than zero.");

            ProductId = productId;
        }

        public DateOnly GetPeriodStart() => PeriodStart;
        public void SetPeriodStart(DateOnly periodStart)
        {
            if (PeriodEnd != default && periodStart > PeriodEnd)
                throw new ArgumentException("PeriodStart cannot be after PeriodEnd.");

            PeriodStart = periodStart;
        }

        public DateOnly GetPeriodEnd() => PeriodEnd;
        public void SetPeriodEnd(DateOnly periodEnd)
        {
            if (periodEnd < PeriodStart)
                throw new ArgumentException("PeriodEnd cannot be before PeriodStart.");

            PeriodEnd = periodEnd;
        }

        public int GetTotalOutboundQty() => TotalOutboundQty;
        public void SetTotalOutboundQty(int totalOutboundQty)
        {
            if (totalOutboundQty < 0)
                throw new ArgumentException("TotalOutboundQty cannot be negative.");

            TotalOutboundQty = totalOutboundQty;
        }

        public decimal GetSalesVelocity() => SalesVelocity;
        public void SetSalesVelocity(decimal salesVelocity)
        {
            if (salesVelocity < 0)
                throw new ArgumentException("SalesVelocity cannot be negative.");

            SalesVelocity = salesVelocity;
        }

        public int GetDaysInStock() => DaysInStock;
        public void SetDaysInStock(int daysInStock)
        {
            if (daysInStock < 0)
                throw new ArgumentException("DaysInStock cannot be negative.");

            DaysInStock = daysInStock;
        }

        public int GetDaysSinceLastOutbound() => DaysSinceLastOutbound;
        public void SetDaysSinceLastOutbound(int daysSinceLastOutbound)
        {
            if (daysSinceLastOutbound < 0)
                throw new ArgumentException("DaysSinceLastOutbound cannot be negative.");

            DaysSinceLastOutbound = daysSinceLastOutbound;
        }

        public int GetCurrentStock() => CurrentStock;
        public void SetCurrentStock(int currentStock)
        {
            if (currentStock < 0)
                throw new ArgumentException("CurrentStock cannot be negative.");

            CurrentStock = currentStock;
        }

        public DateOnly? GetLastOutboundDate() => LastOutboundDate;
        public void SetLastOutboundDate(DateOnly? lastOutboundDate) => LastOutboundDate = lastOutboundDate;

        public MovementCategory GetMovementCategory() => MovementCategory;
        public void SetMovementCategory(MovementCategory movementCategory) => MovementCategory = movementCategory;

        public DateTime GetGeneratedAt() => GeneratedAt;
        public void SetGeneratedAt(DateTime generatedAt) => GeneratedAt = generatedAt;
    }
}

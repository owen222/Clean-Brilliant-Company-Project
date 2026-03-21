using CleanBrilliant.Domain.Enums;

namespace CleanBrilliant.Domain.Entity
{
    public class InventoryMovementSnapshot
    {
        // Properties (Fields)
        public int SnapshotId { get; set; } // Primary key
        public int ProductId { get; set; } // Linked to Product
        public DateTime PeriodStart { get; set; } // Start of the period
        public DateTime PeriodEnd { get; set; } // End of the period
        public int TotalOutboundQty { get; set; } // Total quantity moved out
        public float SalesVelocity { get; set; } // Sales velocity
        public int DaysInStock { get; set; } // Number of days the product was in stock
        public MovementCategory MovementCategory { get; set; } // Category of movement (fast, slow, non-moving)
        public DateTime GeneratedAt { get; set; } // Date of snapshot generation

        // Constructor

        public InventoryMovementSnapshot() { }

        public InventoryMovementSnapshot(int snapshotId, int productId, DateTime periodStart, DateTime periodEnd, 
                                          int totalOutboundQty, float salesVelocity, int daysInStock, MovementCategory movementCategory, 
                                          DateTime generatedAt)
        {
            SnapshotId = snapshotId;
            ProductId = productId;
            PeriodStart = periodStart;
            PeriodEnd = periodEnd;
            TotalOutboundQty = totalOutboundQty;
            SalesVelocity = salesVelocity;
            DaysInStock = daysInStock;
            MovementCategory = movementCategory;
            GeneratedAt = generatedAt;
        }

        // Example Method for displaying the snapshot details
        public string GetSnapshotDetails()
        {
            return $"Product: {ProductId}, Sales Velocity: {SalesVelocity}, Days In Stock: {DaysInStock}";
        }
    }
}
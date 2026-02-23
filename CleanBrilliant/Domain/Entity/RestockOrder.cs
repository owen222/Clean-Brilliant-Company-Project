using System;

namespace CleanBrilliant.Domain.Entity
{
    public enum RestockOrderStatus
    {
        DRAFT,
        SUBMITTED,
        CONFIRMED,
        FULFILLED,
        CANCELLED

    }

    public class RestockOrder
    {
        public int RestockOrderId { get; private set; }
        public DateOnly OrderDate { get; private set; }
        public DateOnly ExpectedDeliveryDate { get; private set; }
        public RestockOrderStatus Status { get; private set; }
        public int Quantity { get; private set; }
        public int SupplierId { get; private set; }
        public int ProductId { get; private set; }

        // Required by EF Core
        protected RestockOrder() { }

        public RestockOrder(
            int productId,
            int supplierId,
            int quantity,
            DateOnly expectedDeliveryDate,
            RestockOrderStatus status = RestockOrderStatus.DRAFT,
            DateOnly? orderDate = null,
            int restockOrderId = 0 // For EF Core to set the ID after insertion, can be ignored when creating new orders
        )
        {
            if (quantity <= 0)
                throw new ArgumentException("Quantity must be greater than zero.");

            var actualOrderDate = orderDate ?? DateOnly.FromDateTime(DateTime.Now);

            // Might move into Manager
            if (expectedDeliveryDate < actualOrderDate)
                throw new ArgumentException("Expected delivery date cannot be before order date.");

            RestockOrderId = restockOrderId;
            ProductId = productId;
            SupplierId = supplierId;
            Quantity = quantity;
            OrderDate = actualOrderDate;
            ExpectedDeliveryDate = expectedDeliveryDate;
            Status = status;
        }
    }
}
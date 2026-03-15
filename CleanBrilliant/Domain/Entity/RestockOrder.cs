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
        // Private attributes
        private int restockOrderId;
        private DateOnly orderDate;
        private DateOnly expectedDeliveryDate;
        private RestockOrderStatus status;
        private int quantity;
        private int supplierId;
        private int productId;

        // Required by EF Core
        protected RestockOrder() { }

        public RestockOrder(
            int productId,
            int supplierId,
            int quantity,
            DateOnly expectedDeliveryDate,
            RestockOrderStatus status = RestockOrderStatus.DRAFT,
            DateOnly? orderDate = null,
            int restockOrderId = 0
        )
        {
            if (quantity <= 0)
                throw new ArgumentException("Quantity must be greater than zero.");

            var actualOrderDate = orderDate ?? DateOnly.FromDateTime(DateTime.Now);

            if (expectedDeliveryDate < actualOrderDate)
                throw new ArgumentException("Expected delivery date cannot be before order date.");

            this.restockOrderId = restockOrderId;
            this.productId = productId;
            this.supplierId = supplierId;
            this.quantity = quantity;
            this.orderDate = actualOrderDate;
            this.expectedDeliveryDate = expectedDeliveryDate;
            this.status = status;
        }

        // Public Get methods
        public int Get_RestockOrderId() => restockOrderId;
        public DateOnly Get_OrderDate() => orderDate;
        public DateOnly Get_ExpectedDeliveryDate() => expectedDeliveryDate;
        public RestockOrderStatus Get_Status() => status;
        public int Get_Quantity() => quantity;
        public int Get_SupplierId() => supplierId;
        public int Get_ProductId() => productId;

        // Public Set methods (controlled mutation)

        public void Set_Status(RestockOrderStatus newStatus)
        {
            status = newStatus;
        }

        public void Set_ExpectedDeliveryDate(DateOnly newDate)
        {
            if (newDate < orderDate)
                throw new ArgumentException("Expected delivery date cannot be before order date.");

            expectedDeliveryDate = newDate;
        }

        public void Set_Quantity(int newQuantity)
        {
            if (newQuantity <= 0)
                throw new ArgumentException("Quantity must be greater than zero.");

            quantity = newQuantity;
        }
    }
}
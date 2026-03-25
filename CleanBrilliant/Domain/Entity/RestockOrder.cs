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
            this.restockOrderId = restockOrderId;
            this.productId = productId;
            this.supplierId = supplierId;
            this.quantity = quantity;
            this.orderDate = orderDate ?? DateOnly.FromDateTime(DateTime.Now);
            this.expectedDeliveryDate = expectedDeliveryDate;
            this.status = status;
        }

        // Use-case: gateway lookup by ID — use case only needs this one field
        public int GetRestockOrderId() => restockOrderId;

        // Use-case: Index / GetSubmittedOrders — status and orderDate are always retrieved
        // together when displaying or filtering orders by their current state
        public (RestockOrderStatus Status, DateOnly OrderDate) GetOrderStatusInfo() =>
            (status, orderDate);

        // Use-case: ListSupplierDeliveryTimeline — productId and expectedDeliveryDate are always
        // retrieved together to construct a single timeline entry
        public (int ProductId, DateOnly ExpectedDeliveryDate) GetDeliveryTimelineInfo() =>
            (productId, expectedDeliveryDate);

        // Use-case: RecordInboundReceipt — supplierId, productId, and orderedQuantity are all
        // needed together to create the inbound stock record and verify fulfillment
        public (int SupplierId, int ProductId, int OrderedQuantity) GetOrderReceiptInfo() =>
            (supplierId, productId, quantity);
    }
}

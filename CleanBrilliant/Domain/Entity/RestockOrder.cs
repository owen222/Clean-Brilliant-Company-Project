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
        private DateTime orderDate;
        private DateTime expectedDeliveryDate;
        private RestockOrderStatus status;
        private int quantity;
        private int supplierId;
        private int productId;

        public RestockOrder(
            int productId,
            int supplierId,
            int quantity,
            DateTime expectedDeliveryDate,
            RestockOrderStatus status = RestockOrderStatus.DRAFT,
            DateTime? orderDate = null,
            int restockOrderId = 0
        )
        {
            this.restockOrderId = restockOrderId;
            this.productId = productId;
            this.supplierId = supplierId;
            this.quantity = quantity;
            this.orderDate = orderDate ?? DateTime.UtcNow;
            this.expectedDeliveryDate = expectedDeliveryDate;
            this.status = status;
        }

        // Use-case: gateway lookup by ID — use case only needs this one field
        public int GetRestockOrderId() => restockOrderId;

        // Use-case: Index / GetSubmittedOrders — status and orderDate are always retrieved
        // together when displaying or filtering orders by their current state
        public (RestockOrderStatus Status, DateTime OrderDate) GetOrderStatusInfo() =>
            (status, orderDate);

        // Use-case: ListSupplierDeliveryTimeline — productId and expectedDeliveryDate are always
        // retrieved together to construct a single timeline entry
        public (int ProductId, DateTime ExpectedDeliveryDate) GetDeliveryTimelineInfo() =>
            (productId, expectedDeliveryDate);

        // Use-case: RecordInboundReceipt — supplierId, productId, and orderedQuantity are all
        // needed together to create the inbound stock record and verify fulfillment
        public (int SupplierId, int ProductId, int OrderedQuantity) GetOrderReceiptInfo() =>
            (supplierId, productId, quantity);

        // Use-case: UpdateRestockOrder — mutates the editable fields of a DRAFT order
        public void UpdateDetails(int newSupplierId, int newProductId, int newQuantity, DateTime newExpectedDeliveryDate)
        {
            supplierId = newSupplierId;
            productId = newProductId;
            quantity = newQuantity;
            expectedDeliveryDate = newExpectedDeliveryDate;
        }

        // Use-case: UpdateRestockOrder — retrieves the updated fields for the gateway to persist
        public (int SupplierId, int ProductId, int Quantity, DateTime ExpectedDeliveryDate) GetUpdateDetails() =>
            (supplierId, productId, quantity, expectedDeliveryDate);
    }
}

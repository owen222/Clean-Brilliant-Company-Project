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
        private int _restockOrderId;
        private DateTime _orderDate;
        private DateTime _expectedDeliveryDate;
        private RestockOrderStatus _status;
        private int _quantity;
        private int _supplierId;
        private int _productId;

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
            _restockOrderId = restockOrderId;
            _productId = productId;
            _supplierId = supplierId;
            _quantity = quantity;
            _orderDate = orderDate ?? DateTime.UtcNow;
            _expectedDeliveryDate = expectedDeliveryDate;
            _status = status;
        }

        // Private getters
        private int _getRestockOrderId() => _restockOrderId;
        private DateTime _getOrderDate() => _orderDate;
        private DateTime _getExpectedDeliveryDate() => _expectedDeliveryDate;
        private RestockOrderStatus _getStatus() => _status;
        private int _getQuantity() => _quantity;
        private int _getSupplierId() => _supplierId;
        private int _getProductId() => _productId;

        // Private setters
        private void _setSupplierId(int value) => _supplierId = value;
        private void _setProductId(int value) => _productId = value;
        private void _setQuantity(int value) => _quantity = value;
        private void _setExpectedDeliveryDate(DateTime value) => _expectedDeliveryDate = value;

        // Use-case: gateway lookup by ID — use case only needs this one field
        public int GetRestockOrderId() => _getRestockOrderId();

        // Use-case: Index / GetSubmittedOrders — status and orderDate are always retrieved
        // together when displaying or filtering orders by their current state
        public (RestockOrderStatus Status, DateTime OrderDate) GetOrderStatusInfo() =>
            (_getStatus(), _getOrderDate());

        // Use-case: ListSupplierDeliveryTimeline — productId and expectedDeliveryDate are always
        // retrieved together to construct a single timeline entry
        public (int ProductId, DateTime ExpectedDeliveryDate) GetDeliveryTimelineInfo() =>
            (_getProductId(), _getExpectedDeliveryDate());

        // Use-case: RecordInboundReceipt — supplierId, productId, and orderedQuantity are all
        // needed together to create the inbound stock record and verify fulfillment
        public (int SupplierId, int ProductId, int OrderedQuantity) GetOrderReceiptInfo() =>
            (_getSupplierId(), _getProductId(), _getQuantity());

        // Use-case: UpdateRestockOrder — mutates the editable fields of a DRAFT order
        public void UpdateDetails(int newSupplierId, int newProductId, int newQuantity, DateTime newExpectedDeliveryDate)
        {
            _setSupplierId(newSupplierId);
            _setProductId(newProductId);
            _setQuantity(newQuantity);
            _setExpectedDeliveryDate(newExpectedDeliveryDate);
        }

        // Use-case: UpdateRestockOrder — retrieves the updated fields for the gateway to persist
        public (int SupplierId, int ProductId, int Quantity, DateTime ExpectedDeliveryDate) GetUpdateDetails() =>
            (_getSupplierId(), _getProductId(), _getQuantity(), _getExpectedDeliveryDate());
    }
}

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

        // Private setters
        private void _setSupplierId(int value) => _supplierId = value;
        private void _setProductId(int value) => _productId = value;
        private void _setQuantity(int value) => _quantity = value;
        private void _setExpectedDeliveryDate(DateTime value) => _expectedDeliveryDate = value;

        // Public getters
        public int GetRestockOrderId() => _restockOrderId;
        public DateTime GetOrderDate() => _orderDate;
        public DateTime GetExpectedDeliveryDate() => _expectedDeliveryDate;
        public RestockOrderStatus GetStatus() => _status;
        public int GetQuantity() => _quantity;
        public int GetSupplierId() => _supplierId;
        public int GetProductId() => _productId;

        // Use-case: UpdateRestockOrder — mutates the editable fields of a DRAFT order
        public void UpdateDetails(int newSupplierId, int newProductId, int newQuantity, DateTime newExpectedDeliveryDate)
        {
            _setSupplierId(newSupplierId);
            _setProductId(newProductId);
            _setQuantity(newQuantity);
            _setExpectedDeliveryDate(newExpectedDeliveryDate);
        }
    }
}

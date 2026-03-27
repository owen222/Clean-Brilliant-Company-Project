using System;

namespace CleanBrilliant.Domain.Entity
{
    public class InboundStock
    {
        // Private attributes
        private int _inboundStockId;
        private int _restockOrderId;
        private int _productId;
        private int _supplierId;
        private int _quantity;
        private string _sourcePostalCode;
        private DateTime _expiryDate;
        private DateTime _arrivalDate;
        private DateTime _manufacturingDate;

        public InboundStock(
            int restockOrderId,
            int productId,
            int supplierId,
            int quantity,
            string sourcePostalCode,
            DateTime expiryDate,
            DateTime manufacturingDate,
            DateTime? arrivalDate = null
        )
        {
            _restockOrderId = restockOrderId;
            _productId = productId;
            _supplierId = supplierId;
            _quantity = quantity;
            _sourcePostalCode = sourcePostalCode;
            _expiryDate = expiryDate;
            _manufacturingDate = manufacturingDate;
            _arrivalDate = arrivalDate ?? DateTime.UtcNow;
        }

        // Private getters
        private int _getRestockOrderId() => _restockOrderId;
        private int _getProductId() => _productId;
        private int _getSupplierId() => _supplierId;
        private int _getQuantity() => _quantity;
        private string _getSourcePostalCode() => _sourcePostalCode;
        private DateTime _getExpiryDate() => _expiryDate;
        private DateTime _getArrivalDate() => _arrivalDate;
        private DateTime _getManufacturingDate() => _manufacturingDate;

        // Use-case: GetInBoundInformation — productId and quantity are always retrieved together
        // to aggregate total stock received per product
        public (int ProductId, int Quantity) GetProductStockEntry() =>
            (_getProductId(), _getQuantity());

        // Use-case: ViewinboundReceipts — restockOrderId, supplierId, sourcePostalCode,
        // expiryDate, and manufacturingDate are all needed together to display a full inbound receipt record
        public (int RestockOrderId, int SupplierId, string SourcePostalCode, DateTime ExpiryDate, DateTime ManufacturingDate) GetInboundReceiptDetails() =>
            (_getRestockOrderId(), _getSupplierId(), _getSourcePostalCode(), _getExpiryDate(), _getManufacturingDate());

        // Use-case: ListSupplierDeliveryTimeline — use case only needs this one field for earliest delivery comparison
        public DateTime GetArrivalDate() => _getArrivalDate();

        // Use-case: RecordInboundReceipt — use case only needs this one field to sum received against ordered quantity
        public int GetQuantity() => _getQuantity();
    }
}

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

        // Private setters
        private void _setRestockOrderId(int value) => _restockOrderId = value;
        private void _setProductId(int value) => _productId = value;
        private void _setSupplierId(int value) => _supplierId = value;
        private void _setQuantity(int value) => _quantity = value;
        private void _setSourcePostalCode(string value) => _sourcePostalCode = value;
        private void _setExpiryDate(DateTime value) => _expiryDate = value;
        private void _setArrivalDate(DateTime value) => _arrivalDate = value;
        private void _setManufacturingDate(DateTime value) => _manufacturingDate = value;

        // Public getters
        public int GetRestockOrderId() => _restockOrderId;
        public int GetProductId() => _productId;
        public int GetSupplierId() => _supplierId;
        public int GetQuantity() => _quantity;
        public string GetSourcePostalCode() => _sourcePostalCode;
        public DateTime GetExpiryDate() => _expiryDate;
        public DateTime GetArrivalDate() => _arrivalDate;
        public DateTime GetManufacturingDate() => _manufacturingDate;
    }
}

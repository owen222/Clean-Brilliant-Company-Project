using System;

namespace CleanBrilliant.Domain.Entity
{
    public class InboundStock
    {
        // Private attributes
        private int inboundStockId = 0;
        private int restockOrderId;
        private int productId;
        private int supplierId;
        private int quantity;
        private string sourcePostalCode = string.Empty;
        private DateOnly expiryDate;
        private DateOnly arrivalDate;

        // Required by EF Core
        protected InboundStock() { }

        public InboundStock(
            int restockOrderId,
            int productId,
            int supplierId,
            int quantity,
            string sourcePostalCode,
            DateOnly expiryDate,
            DateOnly? arrivalDate = null
        )
        {
            if (quantity <= 0)
                throw new ArgumentException("Quantity must be greater than zero.");

            if (string.IsNullOrWhiteSpace(sourcePostalCode))
                throw new ArgumentException("Source postal code cannot be empty.");

            this.restockOrderId = restockOrderId;
            this.productId = productId;
            this.supplierId = supplierId;
            this.quantity = quantity;
            this.sourcePostalCode = sourcePostalCode;
            this.expiryDate = expiryDate;
            this.arrivalDate = arrivalDate ?? DateOnly.FromDateTime(DateTime.Now);
        }

        // Public Get methods
        public int Get_InboundStockId() => inboundStockId;
        public int Get_RestockOrderId() => restockOrderId;
        public int Get_ProductId() => productId;
        public int Get_SupplierId() => supplierId;
        public int Get_Quantity() => quantity;
        public string Get_SourcePostalCode() => sourcePostalCode;
        public DateOnly Get_ExpiryDate() => expiryDate;
        public DateOnly Get_ArrivalDate() => arrivalDate;

        // Public Set methods (controlled updates)
        public void Set_Quantity(int newQuantity)
        {
            if (newQuantity <= 0)
                throw new ArgumentException("Quantity must be greater than zero.");

            quantity = newQuantity;
        }

        public void Set_ExpiryDate(DateOnly newExpiryDate)
        {
            if (newExpiryDate < arrivalDate)
                throw new ArgumentException("Expiry date cannot be before arrival date.");

            expiryDate = newExpiryDate;
        }

        public void Set_SourcePostalCode(string newPostalCode)
        {
            if (string.IsNullOrWhiteSpace(newPostalCode))
                throw new ArgumentException("Source postal code cannot be empty.");

            sourcePostalCode = newPostalCode;
        }
    }
}

using System;

namespace CleanBrilliant.Domain.Entity
{
    public class InboundStock
    {
        public int InboundStockId { get; private set; }
        public int RestockOrderId { get; private set; }
        public int ProductId { get; private set; }
        public int SupplierId { get; private set; }
        public int Quantity { get; private set; }
        public string SourcePostalCode { get; private set; }
        public DateOnly ExpiryDate { get; private set; }
        public DateOnly ArrivalDate { get; private set; }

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

            RestockOrderId = restockOrderId;
            ProductId = productId;
            SupplierId = supplierId;
            Quantity = quantity;
            SourcePostalCode = sourcePostalCode;
            ExpiryDate = expiryDate;
            ArrivalDate = arrivalDate ?? DateOnly.FromDateTime(DateTime.Now);
        }
    }
}
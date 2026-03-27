using System;

namespace CleanBrilliant.Domain.Entity
{
    public class InboundStock
    {
        // Private attributes
        private int inboundStockId;
        private int restockOrderId;
        private int productId;
        private int supplierId;
        private int quantity;
        private string sourcePostalCode;
        private DateTime expiryDate;
        private DateTime arrivalDate;
        private DateTime manufacturingDate;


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
            this.restockOrderId = restockOrderId;
            this.productId = productId;
            this.supplierId = supplierId;
            this.quantity = quantity;
            this.sourcePostalCode = sourcePostalCode;
            this.expiryDate = expiryDate;
            this.manufacturingDate = manufacturingDate;
            this.arrivalDate = arrivalDate ?? DateTime.UtcNow;
        }

        // Use-case: GetInBoundInformation — productId and quantity are always retrieved together
        // to aggregate total stock received per product
        public (int ProductId, int Quantity) GetProductStockEntry() => (productId, quantity);

        // Use-case: ViewinboundReceipts — restockOrderId, supplierId, sourcePostalCode,
        // expiryDate, and manufacturingDate are all needed together to display a full inbound receipt record
        public (int RestockOrderId, int SupplierId, string SourcePostalCode, DateTime ExpiryDate, DateTime ManufacturingDate) GetInboundReceiptDetails() =>
            (restockOrderId, supplierId, sourcePostalCode, expiryDate, manufacturingDate);

        // Use-case: ListSupplierDeliveryTimeline — use case only needs this one field for earliest delivery comparison
        public DateTime GetArrivalDate() => arrivalDate;

        // Use-case: RecordInboundReceipt — use case only needs this one field to sum received against ordered quantity
        public int GetQuantity() => quantity;
    }
}

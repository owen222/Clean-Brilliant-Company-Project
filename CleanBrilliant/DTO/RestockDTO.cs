namespace CleanBrilliant.DTO
{
    public class RestockOrderDTO
    {
        public int SupplierId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public DateTime ExpectedDelivery { get; set; }
    }
    public class UpdateRestockOrderDTO
    {
        public int SupplierId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public DateTime ExpectedDelivery { get; set; }
    }

    public class RecordInboundDto
    {
        public int RestockOrderId { get; set; }
        public string SourcePostalCode { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public DateTime ExpiryDate { get; set; }
        public DateTime ManufacturingDate { get; set; }
    }
}

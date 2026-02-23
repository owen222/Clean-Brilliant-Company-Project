namespace CleanBrilliant.DTO
{
    public class RestockOrderDTO
    {
        public int SupplierId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public DateOnly ExpectedDelivery { get; set; }
    }
    public class RecordInboundDto
    {
        public int SupplierId { get; set; }
        public int RestockOrderId { get; set; }
        public int ProductId { get; set; }
        public string SourcePostalCode { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public DateOnly ExpiryDate { get; set; }
    }
}

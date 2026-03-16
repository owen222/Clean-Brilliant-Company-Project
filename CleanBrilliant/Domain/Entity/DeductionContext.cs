namespace CleanBrilliant.Domain.Entity
{
    public class DeductionContext
    {
        public int Quantity { get; }
        public string Reason { get; }

        public DeductionContext(int quantity, string reason = "")
        {
            Quantity = quantity;
            Reason = reason;
        }
    }
}

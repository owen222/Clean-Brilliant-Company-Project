namespace CleanBrilliant.Domain.Entity
{
    public class DefectItem
    {
        public int SerialNumberID { get; private set; }
        public int ProductID { get; private set; }
        public int ProductBatchID { get; private set; }
        public decimal Repricing { get; private set; }

        public DefectItem(int serialNumberID, int productID, int productBatchID, decimal repricing)
        {
            SerialNumberID = serialNumberID;
            ProductID = productID;
            ProductBatchID = productBatchID;
            Repricing = repricing;
        }

        // Domain behaviours
        public int GetSerialNumberID() => SerialNumberID;
        public int GetProductID() => ProductID;
        public int GetProductBatchID() => ProductBatchID;
        public decimal GetRepricing() => Repricing;
        
        public void SetSerialNumberID(int serialNumberID) => SerialNumberID = serialNumberID;
        public void SetProductID(int productID) => ProductID = productID;
        public void SetProductBatchID(int batchID) => ProductBatchID = batchID;
        public void SetRepricing(decimal repricing) =>Repricing = repricing;
    }
}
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
        public int GetIngredientId() => SerialNumberID;
        public string GetName() => ProductID.ToString();
        public int GetVolume() => ProductBatchID;
        
        public void SetIngredientId(int ingredientId) => SerialNumberID = ingredientId;
        public void SetName(string name) => ProductID = int.Parse(name);
        public void SetVolume(int volume) => ProductBatchID = volume;
    }
}
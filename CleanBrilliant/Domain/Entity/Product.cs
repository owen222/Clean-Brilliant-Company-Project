namespace CleanBrilliant.Domain.Entity
{
    public class Product
    {
        // Private attributes
        private int _productID;
        private string _name;
        private string _description;
        private int _categoryId;
        private decimal _volume;
        private int _weight;
        private string _ingredients;
        private decimal _unitCost;
        private decimal _sellPrice;

        private Product()
        {
            _name = "";
            _description = "";
            _ingredients = "";
        }

        public Product(int productId, string name, string description, int categoryId, decimal volume, int weight, string ingredients, decimal unitCost, decimal sellPrice)
        {
            _productID = productId;
            _name = name;
            _description = description;
            _categoryId = categoryId;
            _volume = volume;
            _weight = weight;
            _ingredients = ingredients;
            _unitCost = unitCost;
            _sellPrice = sellPrice;
        }

        // Private setters
        private void _setProductID(int productID) => _productID = productID;
        private void _setName(string name) => _name = name;
        private void _setDescription(string description) => _description = description;
        private void _setCategoryId(int categoryId) => _categoryId = categoryId;
        private void _setVolume(decimal volume) => _volume = volume;
        private void _setWeight(int weight) => _weight = weight;
        private void _setIngredients(string ingredients) => _ingredients = ingredients;
        private void _setUnitCost(decimal unitCost) => _unitCost = unitCost;
        private void _setSellPrice(decimal sellPrice) => _sellPrice = sellPrice;

        // Public getters
        public int GetProductId() => _productID;
        public string GetName() => _name;
        public string GetDescription() => _description;
        public int GetCategoryId() => _categoryId;
        public decimal GetVolume() => _volume;
        public int GetWeight() => _weight;
        public string GetIngredients() => _ingredients;
        public decimal GetUnitCost() => _unitCost;
        public decimal GetSellPrice() => _sellPrice;

        // Public method to update product details using private setters
        public void SetProductDetails(string name, string description, int categoryId, decimal volume, int weight, string ingredients, decimal unitCost, decimal sellPrice)
        {
            _setName(name);
            _setDescription(description);
            _setCategoryId(categoryId);
            _setVolume(volume);
            _setWeight(weight);
            _setIngredients(ingredients);
            _setUnitCost(unitCost);
            _setSellPrice(sellPrice);
        }
       
    }
}

namespace CleanBrilliant.Domain.Entity
{
    public class Product
    {
        // Private attributes
        private int _productId;
        private string _name;
        private string _description;
        private int _categoryId;
        private decimal _volume;
        private int _weight;
        private string _ingredients;
        private decimal _unitCost;
        private decimal _sellPrice;
        // private float _toxicPercentage;

        private Product()
        {
            _name = "";
            _description = "";
            _ingredients = "";
        }

        public Product(int productId, string name, string description, int categoryId, decimal volume, int weight, string ingredients, decimal unitCost, decimal sellPrice/*, float toxicPercentage*/)
        {
            _productId = productId;
            _name = name;
            _description = description;
            _categoryId = categoryId;
            _volume = volume;
            _weight = weight;
            _ingredients = ingredients;
            _unitCost = unitCost;
            _sellPrice = sellPrice;
            // _toxicPercentage = toxicPercentage;
        }

        // Private getters
        private int _getProductId() => _productId;
        private string _getName() => _name;
        private string _getDescription() => _description;
        private int _getCategoryId() => _categoryId;
        private decimal _getVolume() => _volume;
        private int _getWeight() => _weight;
        private string _getIngredients() => _ingredients;
        private decimal _getUnitCost() => _unitCost;
        private decimal _getSellPrice() => _sellPrice;
        // private float _getToxicPercentage() => _toxicPercentage;

        // Private setters
        private void _setName(string name) => _name = name;
        private void _setDescription(string description) => _description = description;
        private void _setCategoryId(int categoryId) => _categoryId = categoryId;
        private void _setVolume(decimal volume) => _volume = volume;
        private void _setWeight(int weight) => _weight = weight;
        private void _setIngredients(string ingredients) => _ingredients = ingredients;
        private void _setUnitCost(decimal unitCost) => _unitCost = unitCost;
        private void _setSellPrice(decimal sellPrice) => _sellPrice = sellPrice;
        // private void _setToxicPercentage(float toxicPercentage) => _toxicPercentage = toxicPercentage;

        // Public methods to access getters
        public int GetProductId() => _getProductId();
        public string GetName() => _getName();
        public string GetDescription() => _getDescription();
        public int GetCategoryId() => _getCategoryId();
        public decimal GetVolume() => _getVolume();
        public int GetWeight() => _getWeight();
        public string GetIngredients() => _getIngredients();
        public decimal GetUnitCost() => _getUnitCost();
        public decimal GetSellPrice() => _getSellPrice();
        // public float GetToxicPercentage() => _getToxicPercentage();

        // Public methods to access setters
       
    }
}

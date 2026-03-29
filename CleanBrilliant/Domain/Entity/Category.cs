namespace CleanBrilliant.Domain.Entity
{
    public class Category
    {
        // Private attributes
        private int _categoryID;
        private string _name;
        private string _description;

        private Category()
        {
            _name = "";
            _description = "";
        }

        public Category(int categoryID, string name, string description)
        {
            _categoryID = categoryID;
            _name = name;
            _description = description;
        }

        // Public getters
        public int GetCategoryID() => _categoryID;
        public string GetName() => _name;
        public string GetDescription() => _description;

        // Private setters
        private void _setCategoryID(int categoryID) => _categoryID = categoryID;
        private void _setName(string name) => _name = name;
        private void _setDescription(string description) => _description = description;

        // Public methods to access setters
        public void SetCategoryDetails(string name, string description)
        {
            _setName(name);
            _setDescription(description);
        }
    }
}

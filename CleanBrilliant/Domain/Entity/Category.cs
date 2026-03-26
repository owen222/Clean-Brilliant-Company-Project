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

        // Private getters
        private int _getCategoryID() => _categoryID;
        private string _getName() => _name;
        private string _getDescription() => _description;

        // Private setters
        private void _setCategoryID(int categoryID) => _categoryID = categoryID;
        private void _setName(string name) => _name = name;
        private void _setDescription(string description) => _description = description;

        // Public methods to access getters
        public int GetCategoryID() => _getCategoryID();
        public string GetName() => _getName();
        public string GetDescription() => _getDescription();

        // Public methods to access setters
        public void SetName(string name) => _setName(name);
        public void SetDescription(string description) => _setDescription(description);
    }
}

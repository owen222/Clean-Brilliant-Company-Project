namespace CleanBrilliant.Domain.Entity
{
    public class Category
    {
        public int CategoryId { get; private set; }
        public string Name { get; private set; } = "";
        public string Description { get; private set; } = "";

        
        private Category() { }

        public Category(int categoryId, string name, string description)
        {
            CategoryId = categoryId;
            Name = name;
            Description = description;
        }

        // Domain behaviours (optional)
        public void Rename(string name) => Name = name;
        public void SetDescription(string description) => Description = description;
    }
}

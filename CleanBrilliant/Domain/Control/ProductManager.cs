using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.DTO;
using System.Data;

namespace CleanBrilliant.Domain.Control
{
    public class ProductManager
    {
        private readonly IProductGateway _gateway;

        public ProductManager(IProductGateway gateway)
        {
            _gateway = gateway;
        }

        // CRUD operations

        // + listProducts(): List<Product>
        public async Task<List<Product>> ListProducts()
        {
            var list = new List<Product>();

            var ds = await _gateway.GetAll();
            if (ds.Tables.Count > 0)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    list.Add(MapRowToProduct(row));
                }
            }

            return list;
        }

        // + getProduct(productId: Int): Product
        public async Task<Product> GetProduct(int productId)
        {
            var ds = await _gateway.GetById(productId);

            if (ds.Tables.Count == 0 || ds.Tables[0].Rows.Count == 0)
                throw new KeyNotFoundException($"Product not found: {productId}");

            return MapRowToProduct(ds.Tables[0].Rows[0]);
        }

        // + searchProducts(keyword: String): List<Product>
        public async Task<List<Product>> SearchProducts(string keyword)
        {
            var list = new List<Product>();

            var ds = await _gateway.Search(keyword);
            if (ds.Tables.Count > 0)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    list.Add(MapRowToProduct(row));
                }
            }

            return list;
        }

        // + listProductsByCategory(categoryId: Int): List<Product>
        public async Task<List<Product>> ListProductsByCategory(int categoryId)
        {
            var list = new List<Product>();

            var ds = await _gateway.GetByCategory(categoryId);
            if (ds.Tables.Count > 0)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    list.Add(MapRowToProduct(row));
                }
            }

            return list;
        }

        // + createProduct(product: Product): Int
        public Task<int> CreateProduct(Product product)
        {
            return _gateway.Create(
                product.Name,
                product.Description,
                product.CategoryId,
                product.Volume,
                product.Weight,
                product.Ingredients,
                product.UnitCost,
                product.SellPrice
            );
        }

        // + updateProduct(product: Product): void
        public async Task UpdateProduct(Product product)
        {
            var success = await _gateway.Update(
                product.ProductId,
                product.Name,
                product.Description,
                product.CategoryId,
                product.Volume,
                product.Weight,
                product.Ingredients,
                product.UnitCost,
                product.SellPrice
            );
            if (!success)
                throw new InvalidOperationException($"Failed to update product {product.ProductId}");
        }

        // + deleteProduct(productId: Int): void
        public async Task DeleteProduct(int productId)
        {
            var success = await _gateway.Delete(productId);
            if (!success)
                throw new InvalidOperationException($"Failed to delete product {productId}");
        }

        // For external use

        // + listProductCatalog(): List<ProductDTO>
        public async Task<List<ProductDTO>> ListProductCatalog()
        {
            var list = new List<ProductDTO>();

            var ds = await _gateway.GetAll();
            if (ds.Tables.Count > 0)
            {
                foreach (DataRow row in ds.Tables[0].Rows)
                {
                    list.Add(new ProductDTO
                    {
                        Id = Convert.ToInt32(row["product_id"]),
                        Name = row["name"].ToString() ?? string.Empty,
                        Description = row["description"].ToString() ?? string.Empty,
                        CategoryId = Convert.ToInt32(row["category_id"]),
                        Volume = Convert.ToDecimal(row["volume"]),
                        Weight = Convert.ToInt32(row["weight"]),
                        Ingredients = row["ingredients"].ToString() ?? string.Empty,
                        UnitCost = Convert.ToDecimal(row["unit_cost"]),
                        SellPrice = Convert.ToDecimal(row["sell_price"])
                        // ToxicPercentage = Convert.ToSingle(row["toxic_percentage"])
                    });
                }
            }

            return list;
        }

        // + productExists(productId: Int): Boolean
        public Task<bool> ProductExists(int productId)
        {
            return _gateway.Exists(productId);
        }

        // // + updateProductToxicPercentage(productID: Int, toxicPercentage: Float): void
        // public async Task UpdateProductToxicPercentage(int productId, float toxicPercentage)
        // {
        //     var success = await _gateway.UpdateToxicPercentage(productId, toxicPercentage);
        //     if (!success)
        //         throw new InvalidOperationException($"Failed to update toxic percentage for product {productId}");
        // }

        // Helper method to map DataRow to Product entity
        private Product MapRowToProduct(DataRow row)
        {
            return new Product(
                productId: Convert.ToInt32(row["product_id"]),
                name: row["name"].ToString() ?? string.Empty,
                description: row["description"].ToString() ?? string.Empty,
                categoryId: Convert.ToInt32(row["category_id"]),
                volume: Convert.ToDecimal(row["volume"]),
                weight: Convert.ToInt32(row["weight"]),
                ingredients: row["ingredients"].ToString() ?? string.Empty,
                unitCost: Convert.ToDecimal(row["unit_cost"]),
                sellPrice: Convert.ToDecimal(row["sell_price"])
                // toxicPercentage: Convert.ToSingle(row["toxic_percentage"])
            );
        }
    }
}

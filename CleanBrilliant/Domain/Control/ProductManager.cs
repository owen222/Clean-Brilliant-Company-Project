using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.DTO;
using CleanBrilliant.Stub;
using System.Data;
using System.Text.Json;

namespace CleanBrilliant.Domain.Control
{
    public class ProductManager : IProductQuery
    {
        private static readonly object ProductCacheLock = new();
        private static readonly string ProductCachePath =
            Path.Combine(AppContext.BaseDirectory, "App_Data", "product-catalog-cache.json");
        private static readonly JsonSerializerOptions ProductCacheJsonOptions = new(JsonSerializerDefaults.Web)
        {
            WriteIndented = true
        };

        private readonly IProductGateway _gateway;
        private readonly IProductDetailWriter _productDetailWriter;
        private readonly ICategoryQuery _categoryQuery;

        public ProductManager(IProductGateway gateway, IProductDetailWriter productDetailWriter, ICategoryQuery categoryQuery)
        {
            _gateway = gateway;
            _productDetailWriter = productDetailWriter;
            _categoryQuery = categoryQuery;
        }

        // CRUD operations

        // + listProducts(): List<Product>
        public async Task<List<Product>> ListProducts()
        {
            try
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

                CacheProducts(list);
                return list;
            }
            catch
            {
                return TryGetCachedProducts(out var cachedProducts)
                    ? cachedProducts
                    : new List<Product>();
            }
        }

        // + getProduct(productId: Int): Product
        public async Task<Product> GetProduct(int productId)
        {
            try
            {
                var ds = await _gateway.GetById(productId);
                if (ds.Tables.Count > 0 && ds.Tables[0].Rows.Count > 0)
                {
                    var product = MapRowToProduct(ds.Tables[0].Rows[0]);
                    CacheProducts(new List<Product> { product });
                    return product;
                }
            }
            catch
            {
            }

            if (TryGetCachedProducts(out var cachedProducts))
            {
                var cachedProduct = cachedProducts.FirstOrDefault(product => product.GetProductId() == productId);
                if (cachedProduct is not null)
                    return cachedProduct;
            }

            throw new KeyNotFoundException($"Product not found: {productId}");
        }

        // + searchProducts(keyword: String): List<Product>
        public async Task<List<Product>> SearchProducts(string keyword)
        {
            try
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

                CacheProducts(list);
                return list;
            }
            catch
            {
                if (!TryGetCachedProducts(out var cachedProducts))
                    return new List<Product>();

                return cachedProducts
                    .Where(product =>
                        product.GetName().Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                        product.GetDescription().Contains(keyword, StringComparison.OrdinalIgnoreCase) ||
                        product.GetIngredients().Contains(keyword, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }
        }

        // + listProductsByCategory(categoryId: Int): List<Product>
        public async Task<List<Product>> ListProductsByCategory(int categoryId)
        {
            try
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

                CacheProducts(list);
                return list;
            }
            catch
            {
                if (!TryGetCachedProducts(out var cachedProducts))
                    return new List<Product>();

                return cachedProducts
                    .Where(product => product.GetCategoryId() == categoryId)
                    .ToList();
            }
        }

        // + createProduct(product: Product): Int
        public async Task<int> CreateProduct(Product product)
        {
            if (!await _categoryQuery.CategoryExists(product.GetCategoryId()))
                throw new InvalidOperationException($"Category not found: {product.GetCategoryId()}");

            var newProductId = await _gateway.Create(
                product.GetName(),
                product.GetDescription(),
                product.GetCategoryId(),
                product.GetVolume(),
                product.GetWeight(),
                product.GetIngredients(),
                product.GetUnitCost(),
                product.GetSellPrice()
            );

            _productDetailWriter.CreateProductDetail(newProductId, (float)product.GetVolume(), []);

            return newProductId;
        }

        // + updateProduct(product: Product): void
        public async Task UpdateProduct(Product product)
        {
            if (!await _categoryQuery.CategoryExists(product.GetCategoryId()))
                throw new InvalidOperationException($"Category not found: {product.GetCategoryId()}");

            var success = await _gateway.Update(
                product.GetProductId(),
                product.GetName(),
                product.GetDescription(),
                product.GetCategoryId(),
                product.GetVolume(),
                product.GetWeight(),
                product.GetIngredients(),
                product.GetUnitCost(),
                product.GetSellPrice()
            );
            if (!success)
                throw new InvalidOperationException($"Failed to update product {product.GetProductId()}");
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
            return (await ListProducts())
                .Select(product => new ProductDTO
                {
                    Id = product.GetProductId(),
                    Name = product.GetName(),
                    Description = product.GetDescription(),
                    CategoryId = product.GetCategoryId(),
                    Volume = product.GetVolume(),
                    Weight = product.GetWeight(),
                    Ingredients = product.GetIngredients(),
                    UnitCost = product.GetUnitCost(),
                    SellPrice = product.GetSellPrice()
                })
                .ToList();
        }

        // + productExists(productId: Int): Boolean
        public Task<bool> ProductExists(int productId)
        {
            return ProductExistsCore(productId);
        }

        private async Task<bool> ProductExistsCore(int productId)
        {
            try
            {
                return await _gateway.Exists(productId);
            }
            catch
            {
                return TryGetCachedProducts(out var cachedProducts)
                    && cachedProducts.Any(product => product.GetProductId() == productId);
            }
        }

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

        private static void CacheProducts(IEnumerable<Product> products)
        {
            var incomingProducts = products.ToList();
            if (incomingProducts.Count == 0)
                return;

            List<ProductCacheItem> cacheItems;
            lock (ProductCacheLock)
            {
                cacheItems = TryReadCachedProductItems();
                foreach (var product in incomingProducts)
                {
                    var cacheItem = new ProductCacheItem
                    {
                        ProductId = product.GetProductId(),
                        Name = product.GetName(),
                        Description = product.GetDescription(),
                        CategoryId = product.GetCategoryId(),
                        Volume = product.GetVolume(),
                        Weight = product.GetWeight(),
                        Ingredients = product.GetIngredients(),
                        UnitCost = product.GetUnitCost(),
                        SellPrice = product.GetSellPrice()
                    };

                    var existingIndex = cacheItems.FindIndex(item => item.ProductId == product.GetProductId());
                    if (existingIndex >= 0)
                        cacheItems[existingIndex] = cacheItem;
                    else
                        cacheItems.Add(cacheItem);
                }

                PersistCachedProductItems(cacheItems);
            }
        }

        private static bool TryGetCachedProducts(out List<Product> products)
        {
            lock (ProductCacheLock)
            {
                var cacheItems = TryReadCachedProductItems();
                if (cacheItems.Count == 0)
                {
                    products = new List<Product>();
                    return false;
                }

                products = cacheItems
                    .OrderBy(item => item.ProductId)
                    .Select(item => new Product(
                        item.ProductId,
                        item.Name,
                        item.Description,
                        item.CategoryId,
                        item.Volume,
                        item.Weight,
                        item.Ingredients,
                        item.UnitCost,
                        item.SellPrice))
                    .ToList();

                return true;
            }
        }

        private static List<ProductCacheItem> TryReadCachedProductItems()
        {
            try
            {
                if (!File.Exists(ProductCachePath))
                    return new List<ProductCacheItem>();

                var items = JsonSerializer.Deserialize<List<ProductCacheItem>>(
                    File.ReadAllText(ProductCachePath),
                    ProductCacheJsonOptions);

                return items ?? new List<ProductCacheItem>();
            }
            catch
            {
                return new List<ProductCacheItem>();
            }
        }

        private static void PersistCachedProductItems(List<ProductCacheItem> items)
        {
            try
            {
                var directory = Path.GetDirectoryName(ProductCachePath);
                if (!string.IsNullOrWhiteSpace(directory))
                    Directory.CreateDirectory(directory);

                File.WriteAllText(
                    ProductCachePath,
                    JsonSerializer.Serialize(
                        items.OrderBy(item => item.ProductId).ToList(),
                        ProductCacheJsonOptions));
            }
            catch
            {
            }
        }

        private sealed class ProductCacheItem
        {
            public int ProductId { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
            public int CategoryId { get; set; }
            public decimal Volume { get; set; }
            public int Weight { get; set; }
            public string Ingredients { get; set; } = string.Empty;
            public decimal UnitCost { get; set; }
            public decimal SellPrice { get; set; }
        }
    }
}

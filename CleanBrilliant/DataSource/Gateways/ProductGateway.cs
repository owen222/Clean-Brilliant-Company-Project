using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using Npgsql;
using System.Data;

namespace CleanBrilliant.Data.Gateways
{
    public class ProductGateway : IProductGateway
    {
        private readonly string _connString;

        public ProductGateway(IConfiguration config)
        {
            _connString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Missing ConnectionStrings:DefaultConnection in appsettings.json");
        }

        public async Task<DataSet> GetAll()
        {
            const string sql = @"
                SELECT product_id, name, description, category_id, volume, weight, 
                       ingredients, unit_cost, sell_price /* , toxic_percentage */
                FROM product
                ORDER BY product_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }

        public async Task<DataSet> GetById(int productId)
        {
            const string sql = @"
                SELECT product_id, name, description, category_id, volume, weight, 
                       ingredients, unit_cost, sell_price /* , toxic_percentage */
                FROM product
                WHERE product_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", productId);

            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }

        public async Task<DataSet> GetByCategory(int categoryId)
        {
            const string sql = @"
                SELECT product_id, name, description, category_id, volume, weight, 
                       ingredients, unit_cost, sell_price /* , toxic_percentage */
                FROM product
                WHERE category_id = @categoryId
                ORDER BY product_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("categoryId", categoryId);

            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }

        public async Task<DataSet> Search(string keyword)
        {
            const string sql = @"
                SELECT product_id, name, description, category_id, volume, weight, 
                       ingredients, unit_cost, sell_price /* , toxic_percentage */
                FROM product
                WHERE name ILIKE @keyword 
                   OR description ILIKE @keyword
                   OR ingredients ILIKE @keyword
                ORDER BY product_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("keyword", $"%{keyword}%");

            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }

        public async Task<int> Create(Product product)
        {
            const string sql = @"
                INSERT INTO product (name, description, category_id, volume, weight, 
                                   ingredients, unit_cost, sell_price /* , toxic_percentage */)
                VALUES (@name, @description, @categoryId, @volume, @weight, 
                        @ingredients, @unitCost, @sellPrice /* , @toxicPercentage */)
                RETURNING product_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("name", product.Name);
            cmd.Parameters.AddWithValue("description", product.Description);
            cmd.Parameters.AddWithValue("categoryId", product.CategoryId);
            cmd.Parameters.AddWithValue("volume", product.Volume);
            cmd.Parameters.AddWithValue("weight", product.Weight);
            cmd.Parameters.AddWithValue("ingredients", product.Ingredients);
            cmd.Parameters.AddWithValue("unitCost", product.UnitCost);
            cmd.Parameters.AddWithValue("sellPrice", product.SellPrice);
            // cmd.Parameters.AddWithValue("toxicPercentage", product.ToxicPercentage);

            var result = await cmd.ExecuteScalarAsync();
            return result == null ? 0 : Convert.ToInt32(result);
        }

        public async Task<bool> Update(Product product)
        {
            const string sql = @"
                UPDATE product
                SET name = @name, 
                    description = @description, 
                    category_id = @categoryId, 
                    volume = @volume, 
                    weight = @weight, 
                    ingredients = @ingredients, 
                    unit_cost = @unitCost, 
                    sell_price = @sellPrice
                    /* , toxic_percentage = @toxicPercentage */
                WHERE product_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", product.ProductId);
            cmd.Parameters.AddWithValue("name", product.Name);
            cmd.Parameters.AddWithValue("description", product.Description);
            cmd.Parameters.AddWithValue("categoryId", product.CategoryId);
            cmd.Parameters.AddWithValue("volume", product.Volume);
            cmd.Parameters.AddWithValue("weight", product.Weight);
            cmd.Parameters.AddWithValue("ingredients", product.Ingredients);
            cmd.Parameters.AddWithValue("unitCost", product.UnitCost);
            cmd.Parameters.AddWithValue("sellPrice", product.SellPrice);
            // cmd.Parameters.AddWithValue("toxicPercentage", product.ToxicPercentage);

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }

        // public async Task<bool> UpdateToxicPercentage(int productId, float toxicPercentage)
        // {
        //     const string sql = @"
        //         UPDATE product
        //         SET toxic_percentage = @toxicPercentage
        //         WHERE product_id = @id;";

        //     await using var conn = new NpgsqlConnection(_connString);
        //     await conn.OpenAsync();

        //     await using var cmd = new NpgsqlCommand(sql, conn);
        //     cmd.Parameters.AddWithValue("id", productId);
        //     cmd.Parameters.AddWithValue("toxicPercentage", toxicPercentage);

        //     var affected = await cmd.ExecuteNonQueryAsync();
        //     return affected == 1;
        // }

        public async Task<bool> Delete(int productId)
        {
            const string sql = @"
                DELETE FROM product
                WHERE product_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", productId);

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }

        public async Task<bool> Exists(int productId)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM product
                WHERE product_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", productId);

            var result = await cmd.ExecuteScalarAsync();
            return result != null && Convert.ToInt32(result) > 0;
        }
    }
}

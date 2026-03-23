using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using Npgsql;
using System.Data;

namespace CleanBrilliant.Data.Gateways
{
    public class ProductGateway : IProductGateway
    {
        private static readonly TimeSpan OperationTimeout = TimeSpan.FromSeconds(8);

        private readonly NpgsqlDataSource _dataSource;

        public ProductGateway(NpgsqlDataSource dataSource)
        {
            _dataSource = dataSource;
        }

        public async Task<DataSet> GetAll()
        {
            const string sql = @"
                SELECT product_id, name, description, category_id, volume, weight, 
                       ingredients, unit_cost, sell_price /* , toxic_percentage */
                FROM product
                ORDER BY product_id;";

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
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

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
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

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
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

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            cmd.Parameters.AddWithValue("keyword", $"%{keyword}%");

            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }

        public async Task<int> Create(string name, string description, int categoryId, decimal volume, 
                                       int weight, string ingredients, decimal unitCost, decimal sellPrice)
        {
            const string sql = @"
                INSERT INTO product (name, description, category_id, volume, weight, 
                                   ingredients, unit_cost, sell_price /* , toxic_percentage */)
                VALUES (@name, @description, @categoryId, @volume, @weight, 
                        @ingredients, @unitCost, @sellPrice /* , @toxicPercentage */)
                RETURNING product_id;";

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            cmd.Parameters.AddWithValue("name", name);
            cmd.Parameters.AddWithValue("description", description);
            cmd.Parameters.AddWithValue("categoryId", categoryId);
            cmd.Parameters.AddWithValue("volume", volume);
            cmd.Parameters.AddWithValue("weight", weight);
            cmd.Parameters.AddWithValue("ingredients", ingredients);
            cmd.Parameters.AddWithValue("unitCost", unitCost);
            cmd.Parameters.AddWithValue("sellPrice", sellPrice);
            // cmd.Parameters.AddWithValue("toxicPercentage", toxicPercentage);

            var result = await cmd.ExecuteScalarAsync(cts.Token);
            return result == null ? 0 : Convert.ToInt32(result);
        }

        public async Task<bool> Update(int productId, string name, string description, int categoryId, 
                                        decimal volume, int weight, string ingredients, decimal unitCost, decimal sellPrice)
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

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            cmd.Parameters.AddWithValue("id", productId);
            cmd.Parameters.AddWithValue("name", name);
            cmd.Parameters.AddWithValue("description", description);
            cmd.Parameters.AddWithValue("categoryId", categoryId);
            cmd.Parameters.AddWithValue("volume", volume);
            cmd.Parameters.AddWithValue("weight", weight);
            cmd.Parameters.AddWithValue("ingredients", ingredients);
            cmd.Parameters.AddWithValue("unitCost", unitCost);
            cmd.Parameters.AddWithValue("sellPrice", sellPrice);
            // cmd.Parameters.AddWithValue("toxicPercentage", toxicPercentage);

            var affected = await cmd.ExecuteNonQueryAsync(cts.Token);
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

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            cmd.Parameters.AddWithValue("id", productId);

            var affected = await cmd.ExecuteNonQueryAsync(cts.Token);
            return affected == 1;
        }

        public async Task<bool> Exists(int productId)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM product
                WHERE product_id = @id;";

            using var cts = new CancellationTokenSource(OperationTimeout);
            await using var conn = await _dataSource.OpenConnectionAsync(cts.Token);

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.CommandTimeout = (int)OperationTimeout.TotalSeconds;
            cmd.Parameters.AddWithValue("id", productId);

            var result = await cmd.ExecuteScalarAsync(cts.Token);
            return result != null && Convert.ToInt32(result) > 0;
        }
    }
}

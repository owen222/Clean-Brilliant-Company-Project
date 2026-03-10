using CleanBrilliant.Domain.BoundaryInterface;
using Microsoft.Extensions.Configuration;
using Npgsql;
using System.Data;

namespace CleanBrilliant.Data.Gateways
{
    public class StockMapper : IStockMapper
    {
        private readonly string _connString;

        public StockMapper(IConfiguration config)
        {
            _connString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Missing ConnectionStrings:DefaultConnection in appsettings.json");
        }

        public async Task<DataSet> GetAll()
        {
            const string sql = @"
                SELECT product_id, low_stock_threshold
                FROM stock_threshold
                ORDER BY product_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }

        public async Task<DataSet> GetByProductId(int productId)
        {
            const string sql = @"
                SELECT product_id, low_stock_threshold
                FROM stock_threshold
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

        public async Task<bool> Insert(int productId, int lowStockThreshold)
        {
            const string sql = @"
                INSERT INTO stock_threshold (product_id, low_stock_threshold)
                VALUES (@id, @threshold);";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", productId);
            cmd.Parameters.AddWithValue("threshold", lowStockThreshold);

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }

        public async Task<bool> UpdateThreshold(int productId, int lowStockThreshold)
        {
            const string sql = @"
                UPDATE stock_threshold
                SET low_stock_threshold = @threshold
                WHERE product_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", productId);
            cmd.Parameters.AddWithValue("threshold", lowStockThreshold);

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }

        public async Task<bool> Delete(int productId)
        {
            const string sql = @"
                DELETE FROM stock_threshold
                WHERE product_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", productId);

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }






        public async Task<DataSet> GetBatchesByProductId(int productId)
        {
            const string sql = "SELECT * FROM product_batch WHERE product_id = @id ORDER BY received_date ASC;";
            return await FillDataSet(sql, ("id", productId));
        }

        public async Task<int> InsertBatch(int productId, DateTime manufacturingDate, DateTime expiryDate, DateTime receivedDate, int quantity)
        {
            const string sql = @"
                INSERT INTO product_batch (product_id, manufacturing_date, expiry_date, received_date, quantity)
                VALUES (@id, @mfg, @exp, @rec, @qty)
                RETURNING serial_batch_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", productId);
            cmd.Parameters.AddWithValue("mfg", manufacturingDate);
            cmd.Parameters.AddWithValue("exp", expiryDate);
            cmd.Parameters.AddWithValue("rec", receivedDate);
            cmd.Parameters.AddWithValue("qty", quantity);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<bool> UpdateBatch(int serialBatchId, int quantity)
        {
            const string sql = "UPDATE product_batch SET quantity = @qty WHERE serial_batch_id = @id;";
            return await ExecuteNonQuery(sql, ("id", serialBatchId), ("qty", quantity));
        }

        public async Task<bool> DeleteBatch(int serialBatchId)
        {
            const string sql = "DELETE FROM product_batch WHERE serial_batch_id = @id;";
            return await ExecuteNonQuery(sql, ("id", serialBatchId));
        }





        public async Task<DataSet> GetDefectsByProductId(int productId)
        {
            const string sql = "SELECT * FROM defect_item WHERE product_id = @id;";
            return await FillDataSet(sql, ("id", productId));
        }

        public async Task<bool> InsertDefect(int productId, int batchId, decimal repricing)
        {
            const string sql = @"
                INSERT INTO defect_item (product_id, product_batch_id, repricing)
                VALUES (@pid, @bid, @price);";
            
            return await ExecuteNonQuery(sql, ("pid", productId), ("bid", batchId), ("price", repricing));
        }





        private async Task<bool> ExecuteNonQuery(string sql, params (string name, object value)[] parameters)
        {
            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            
            foreach (var p in parameters) 
            {
                cmd.Parameters.AddWithValue(p.name, p.value ?? DBNull.Value);
            }

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }

        private async Task<DataSet> FillDataSet(string sql, params (string name, object value)[] parameters)
        {
            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            
            foreach (var p in parameters) 
            {
                cmd.Parameters.AddWithValue(p.name, p.value ?? DBNull.Value);
            }

            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }
    }
}
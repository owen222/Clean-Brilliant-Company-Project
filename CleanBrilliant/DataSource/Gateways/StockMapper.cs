using CleanBrilliant.Domain.BoundaryInterface;
using Npgsql;
using System.Data;

namespace CleanBrilliant.Data.Gateways
{
    public class StockMapper : IStockMapper
    {
        private readonly NpgsqlDataSource _dataSource;

        public StockMapper(NpgsqlDataSource dataSource)
        {
            _dataSource = dataSource;
        }

        public async Task<DataSet> GetAll()
        {
            const string sql = @"
                SELECT
                    s.product_id,
                    s.low_stock_threshold,
                    COALESCE(SUM(pb.quantity), 0) AS quantity,
                    COALESCE(d.defect_count, 0) AS defect_count
                FROM stock_threshold s
                LEFT JOIN product_batch pb
                    ON s.product_id = pb.product_id
                LEFT JOIN (
                    SELECT product_id, COUNT(*) AS defect_count
                    FROM defect_item
                    GROUP BY product_id
                ) d ON s.product_id = d.product_id
                GROUP BY s.product_id, s.low_stock_threshold, d.defect_count
                ORDER BY s.product_id;
            ";

            return await FillDataSet(sql);
        }

        public async Task<DataSet> GetByProductId(int productId)
        {
            const string sql = @"
                SELECT * FROM stock_threshold
                WHERE product_id = @id;";

            return await FillDataSet(sql, ("id", productId));
        }

        public async Task<bool> Insert(int productId, int lowStockThreshold)
        {
            const string sql = @"
                INSERT INTO stock_threshold (product_id, low_stock_threshold)
                VALUES (@id, @threshold);";

            return await ExecuteNonQuery(sql,
                ("id", productId),
                ("threshold", lowStockThreshold));
        }

        public async Task<bool> UpdateThreshold(int productId, int lowStockThreshold)
        {
            const string sql = @"
                UPDATE stock_threshold
                SET low_stock_threshold = @threshold
                WHERE product_id = @id;";

             return await ExecuteNonQuery(sql,
                ("id", productId),
                ("threshold", lowStockThreshold));
        }

        public async Task<bool> Delete(int productId)
        {
            const string sql = @"
                DELETE FROM stock_threshold
                WHERE product_id = @id;";

            return await ExecuteNonQuery(sql, ("id", productId));
        }




        public async Task<DataSet> GetAllBatches()
        {
            const string sql = @"
                SELECT * FROM product_batch
                ORDER BY product_id, received_date ASC, expiry_date ASC;";
            return await FillDataSet(sql);
        }

        public async Task<DataSet> GetBatchesByProductId(int productId)
        {
            const string sql = @"
                SELECT * FROM product_batch 
                WHERE product_id = @id ORDER BY received_date ASC;";
            return await FillDataSet(sql, ("id", productId));
        }

        public async Task<DataSet> GetBatchById(int serialBatchId)
        {
            const string sql = @"
                SELECT * FROM product_batch
                WHERE serial_batch_id = @id;";
            return await FillDataSet(sql, ("id", serialBatchId));
        }

        public async Task<int> InsertBatch(int productId, DateTime manufacturingDate, DateTime expiryDate, DateTime receivedDate, int quantity)
        {
            const string sql = @"
                INSERT INTO product_batch (product_id, manufacturing_date, expiry_date, received_date, quantity)
                VALUES (@id, @mfg, @exp, @rec, @qty)
                RETURNING serial_batch_id;";

            await using var conn = await _dataSource.OpenConnectionAsync();
            
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", productId);
            cmd.Parameters.AddWithValue("mfg", manufacturingDate);
            cmd.Parameters.AddWithValue("exp", expiryDate);
            cmd.Parameters.AddWithValue("rec", receivedDate);
            cmd.Parameters.AddWithValue("qty", quantity);

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

       public async Task<bool> UpdateBatch(int serialBatchId, DateTime manufacturingDate, DateTime expiryDate, DateTime receivedDate, int quantity)
        {
            const string sql = @"
                UPDATE product_batch
                SET manufacturing_date = @mfg,
                    expiry_date = @exp,
                    received_date = @rec,
                    quantity = @qty
                WHERE serial_batch_id = @id;";

            return await ExecuteNonQuery(sql,
                ("id", serialBatchId),
                ("mfg", manufacturingDate),
                ("exp", expiryDate),
                ("rec", receivedDate),
                ("qty", quantity));
        }

        public async Task<bool> DeleteBatch(int serialBatchId)
        {
            const string sql = @"
                DELETE FROM product_batch 
                WHERE serial_batch_id = @id;";

            return await ExecuteNonQuery(sql, ("id", serialBatchId));
        }




        public async Task<DataSet> GetAllDefects()
        {
            const string sql = @"
                SELECT * FROM defect_item
                ORDER BY product_id, product_batch_id;";

            return await FillDataSet(sql);
        }

        public async Task<DataSet> GetDefectsByProductId(int productId)
        {
            const string sql = @"
                SELECT * FROM defect_item 
                WHERE product_id = @id;";

            return await FillDataSet(sql, ("id", productId));
        }

        public async Task DeleteDefectsByBatchId(int serialBatchId)
        {
            const string sql = @"
                DELETE FROM defect_item
                WHERE product_batch_id = @id;";

            await ExecuteNonQuery(sql, ("id", serialBatchId));
        }

        public async Task DeleteDefectsByBatchIdWithLimit(int serialBatchId, int count)
        {
            const string sql = @"
                DELETE FROM defect_item
                WHERE serial_number_id IN (
                    SELECT serial_number_id FROM defect_item
                    WHERE product_batch_id = @id
                    LIMIT @count
                );";

            await using var conn = await _dataSource.OpenConnectionAsync();
            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", serialBatchId);
            cmd.Parameters.AddWithValue("count", count);
            await cmd.ExecuteNonQueryAsync();
        }

        public async Task<bool> InsertDefect(int productId, int batchId, decimal repricing)
        {
            const string sql = @"
                INSERT INTO defect_item (product_id, product_batch_id, repricing)
                VALUES (@pid, @bid, @price);";
            
            return await ExecuteNonQuery(sql,
                ("pid", productId),
                ("bid", batchId),
                ("price", repricing));
        }




        private async Task<bool> ExecuteNonQuery(string sql, params (string name, object value)[] parameters)
        {
            await using var conn = await _dataSource.OpenConnectionAsync();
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
            await using var conn = await _dataSource.OpenConnectionAsync();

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

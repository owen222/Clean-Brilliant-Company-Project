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

        public async Task<NpgsqlDataReader> GetAll()
        {
            const string sql = @"
                SELECT product_id, low_stock_threshold
                FROM stock_threshold
                ORDER BY product_id;";

            var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            var cmd = new NpgsqlCommand(sql, conn);
            return await cmd.ExecuteReaderAsync(CommandBehavior.CloseConnection);
        }

        public async Task<NpgsqlDataReader> GetByProductId(int productId)
        {
            const string sql = @"
                SELECT product_id, low_stock_threshold
                FROM stock_threshold
                WHERE product_id = @id;";

            var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", productId);

            return await cmd.ExecuteReaderAsync(CommandBehavior.CloseConnection);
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
    }
}
using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Infrastructure;
using Npgsql;
using System.Data;

namespace CleanBrilliant.Data.Gateways
{
    public class SupplierProductGateway : ISupplierProductGateway
    {
        private readonly string _connString;

        public SupplierProductGateway(IConfiguration config)
        {
            _connString = DbConnectionStringFactory.Create(config);
        }

        public async Task<DataSet> GetAll()
        {
            const string sql = @"
                SELECT supplier_product_id, supplier_id, product_id, lead_time_days, unit_cost
                FROM supplier_product
                ORDER BY supplier_product_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }

        public async Task<DataSet> GetBySupplier(int supplierID)
        {
            const string sql = @"
                SELECT supplier_product_id, supplier_id, product_id, lead_time_days, unit_cost
                FROM supplier_product
                WHERE supplier_id = @supplierID
                ORDER BY supplier_product_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("supplierID", supplierID);

            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }

        public async Task<DataSet> GetByProduct(int productID)
        {
            const string sql = @"
                SELECT supplier_product_id, supplier_id, product_id, lead_time_days, unit_cost
                FROM supplier_product
                WHERE product_id = @productID
                ORDER BY supplier_product_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("productID", productID);

            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }

        public async Task<DataSet> GetById(int supplierProductID)
        {
            const string sql = @"
                SELECT supplier_product_id, supplier_id, product_id, lead_time_days, unit_cost
                FROM supplier_product
                WHERE supplier_product_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", supplierProductID);

            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }

        public async Task<int> Create(int supplierID, int productID, int leadTimeDays, decimal unitCost)
        {
            const string sql = @"
                INSERT INTO supplier_product (supplier_id, product_id, lead_time_days, unit_cost)
                VALUES (@supplierID, @productID, @leadTimeDays, @unitCost)
                RETURNING supplier_product_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("supplierID", supplierID);
            cmd.Parameters.AddWithValue("productID", productID);
            cmd.Parameters.AddWithValue("leadTimeDays", leadTimeDays);
            cmd.Parameters.AddWithValue("unitCost", unitCost);

            var result = await cmd.ExecuteScalarAsync();
            return result == null ? 0 : Convert.ToInt32(result);
        }

        public async Task<bool> Update(int supplierProductID, int leadTimeDays, decimal unitCost)
        {
            const string sql = @"
                UPDATE supplier_product
                SET lead_time_days = @leadTimeDays,
                    unit_cost = @unitCost
                WHERE supplier_product_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", supplierProductID);
            cmd.Parameters.AddWithValue("leadTimeDays", leadTimeDays);
            cmd.Parameters.AddWithValue("unitCost", unitCost);

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }

        public async Task<bool> Delete(int supplierProductID)
        {
            const string sql = @"
                DELETE FROM supplier_product
                WHERE supplier_product_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", supplierProductID);

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }

        public async Task<bool> Exists(int supplierProductID)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM supplier_product
                WHERE supplier_product_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", supplierProductID);

            var result = await cmd.ExecuteScalarAsync();
            return result != null && Convert.ToInt32(result) > 0;
        }

        public async Task<bool> ExistsBySupplierAndProduct(int supplierID, int productID)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM supplier_product
                WHERE supplier_id = @supplierID AND product_id = @productID;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("supplierID", supplierID);
            cmd.Parameters.AddWithValue("productID", productID);

            var result = await cmd.ExecuteScalarAsync();
            return result != null && Convert.ToInt32(result) > 0;
        }
    }
}

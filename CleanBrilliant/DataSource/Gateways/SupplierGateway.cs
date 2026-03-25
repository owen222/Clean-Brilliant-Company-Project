using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Infrastructure;
using Npgsql;
using System.Data;

namespace CleanBrilliant.Data.Gateways
{
    public class SupplierGateway : ISupplierGateway
    {
        private readonly string _connString;

        public SupplierGateway(IConfiguration config)
        {
            _connString = DbConnectionStringFactory.Create(config);
        }

        public async Task<DataSet> GetAll()
        {
            const string sql = @"
                SELECT supplier_id, name, contact_info, country_code, postal_code, category::text AS category
                FROM supplier
                ORDER BY supplier_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }

        public async Task<DataSet> GetById(int supplierId)
        {
            const string sql = @"
                SELECT supplier_id, name, contact_info, country_code, postal_code, category::text AS category
                FROM supplier
                WHERE supplier_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", supplierId);

            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }

        public async Task<DataSet> Search(string keyword)
        {
            const string sql = @"
                SELECT supplier_id, name, contact_info, country_code, postal_code, category
                FROM supplier
                WHERE name ILIKE @keyword
                ORDER BY supplier_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("keyword", $"%{keyword}%");

            var adapter = new NpgsqlDataAdapter(cmd);
            var ds = new DataSet();
            adapter.Fill(ds);
            return ds;
        }

        public async Task<int> Create(string name, string contactInfo, string countryCode, string postalCode, string category)
        {
            const string sql = @"
                INSERT INTO supplier (name, contact_info, country_code, postal_code, category)
                VALUES (@name, @contactInfo, @countryCode, @postalCode, @category::supplier_category)
                RETURNING supplier_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("name", name);
            cmd.Parameters.AddWithValue("contactInfo", contactInfo);
            cmd.Parameters.AddWithValue("countryCode", countryCode);
            cmd.Parameters.AddWithValue("postalCode", postalCode);
            cmd.Parameters.AddWithValue("category", category);

            var result = await cmd.ExecuteScalarAsync();
            return result == null ? 0 : Convert.ToInt32(result);
        }

        public async Task<bool> Update(int supplierId, string name, string contactInfo, string countryCode, string postalCode, string category)
        {
            const string sql = @"
                UPDATE supplier
                SET name = @name,
                    contact_info = @contactInfo,
                    country_code = @countryCode,
                    postal_code = @postalCode,
                    category = @category::supplier_category
                WHERE supplier_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", supplierId);
            cmd.Parameters.AddWithValue("name", name);
            cmd.Parameters.AddWithValue("contactInfo", contactInfo);
            cmd.Parameters.AddWithValue("countryCode", countryCode);
            cmd.Parameters.AddWithValue("postalCode", postalCode);
            cmd.Parameters.AddWithValue("category", category);

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }

        public async Task<bool> Delete(int supplierId)
        {
            const string sql = @"
                DELETE FROM supplier
                WHERE supplier_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", supplierId);

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }

        public async Task<bool> Exists(int supplierId)
        {
            const string sql = @"
                SELECT COUNT(1)
                FROM supplier
                WHERE supplier_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", supplierId);

            var result = await cmd.ExecuteScalarAsync();
            return result != null && Convert.ToInt32(result) > 0;
        }

        public async Task<bool> ExistsByName(string name, int? excludeId = null)
        {
            var sql = @"
                SELECT COUNT(1)
                FROM supplier
                WHERE LOWER(name) = LOWER(@name)";
            if (excludeId.HasValue)
                sql += " AND supplier_id <> @excludeId";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("name", name);
            if (excludeId.HasValue)
                cmd.Parameters.AddWithValue("excludeId", excludeId.Value);

            var result = await cmd.ExecuteScalarAsync();
            return result != null && Convert.ToInt32(result) > 0;
        }

        public async Task<bool> ExistsByContactInfo(string contactInfo, int? excludeId = null)
        {
            var sql = @"
                SELECT COUNT(1)
                FROM supplier
                WHERE LOWER(contact_info) = LOWER(@contactInfo)";
            if (excludeId.HasValue)
                sql += " AND supplier_id <> @excludeId";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("contactInfo", contactInfo);
            if (excludeId.HasValue)
                cmd.Parameters.AddWithValue("excludeId", excludeId.Value);

            var result = await cmd.ExecuteScalarAsync();
            return result != null && Convert.ToInt32(result) > 0;
        }
    }
}

using CleanBrilliant.Domain.BoundaryInterface;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data;

namespace CleanBrilliant.Data.Gateways
{
    public class CategoryGateway : ICategoryGateway
    {
        private readonly string _connString;
        private readonly string _dsName = "category";

        public CategoryGateway(IConfiguration config)
        {
            _connString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Missing ConnectionStrings:DefaultConnection in appsettings.json");
        }


        public async Task<DataSet> GetAll()
        {
            const string sql = @"
                SELECT category_id, name, description, activity_status
                FROM category
                ORDER BY category_id;";
            
            var ds = new DataSet();

            var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            var cmd = new NpgsqlCommand(sql, conn);
            using var adapter = new NpgsqlDataAdapter(cmd);
            adapter.Fill(ds,_dsName);
            return ds;
        }

        public async Task<DataSet> GetById(int categoryId)
        {
            const string sql = @"
                SELECT category_id, name, description, activity_status
                FROM category
                WHERE category_id = @id;";

            var ds = new DataSet();

            var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", categoryId);

            using var adapter = new NpgsqlDataAdapter(cmd);
            adapter.Fill(ds, _dsName);
            return ds;
        }
        public async Task<int> Create(string name, string description, bool activityStatus)
        {
            const string sql = @"
                INSERT INTO category (name, description, activity_status)
                VALUES (@name, @description, @status)
                RETURNING category_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("name", name);
            cmd.Parameters.AddWithValue("description", description);
            cmd.Parameters.AddWithValue("status", activityStatus);

            var result = await cmd.ExecuteScalarAsync();
            return result == null ? -1 : Convert.ToInt32(result);
        }

        public async Task<bool> UpdateCategory(int categoryId, string? newName, string? newDescription)
        {
            if (newName == null && newDescription == null)
                return false; // nothing to update

            var setClauses = new List<string>();

            if (newName != null)
                setClauses.Add("name = @name");

            if (newDescription != null)
                setClauses.Add("description = @description");

            var sql = $@"
                UPDATE category
                SET {string.Join(", ", setClauses)}
                WHERE category_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", categoryId);

            if (newName != null)
                cmd.Parameters.AddWithValue("name", newName);

            if (newDescription != null)
                cmd.Parameters.AddWithValue("description", newDescription);

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }

        public async Task<bool> UpdateActivityStatus(int categoryId, bool status)
        {
            const string sql = @"
                UPDATE category
                SET activity_status = @status
                WHERE category_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", categoryId);
            cmd.Parameters.AddWithValue("status", status);

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }

        public async Task<bool> Delete(int categoryId)
        {
            const string sql = @"
                DELETE FROM category
                WHERE category_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", categoryId);

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }
    }
}

using System.Data;
using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Infrastructure;
using Npgsql;

namespace CleanBrilliant.Data.Gateways
{
    public sealed class RestockGateway : IRestockGateway
    {
        private readonly string _connString;

        public RestockGateway(IConfiguration config)
        {
            _connString = DbConnectionStringFactory.Create(config);
        }

        public async Task<DataSet> GetAllRestockOrders()
        {
            const string sql = @"
                SELECT restock_order_id,
                       product_id,
                       supplier_id,
                       quantity,
                       order_date,
                       expected_delivery_date,
                       status
                FROM restock_order
                ORDER BY order_date DESC;";

            return await FillDataSetAsync(sql, "RestockOrders");
        }

        public async Task<DataSet> GetRestockOrderById(int restockOrderId)
        {
            const string sql = @"
                SELECT restock_order_id,
                       product_id,
                       supplier_id,
                       quantity,
                       order_date,
                       expected_delivery_date,
                       status
                FROM restock_order
                WHERE restock_order_id = @id;";

            return await FillDataSetAsync(
                sql,
                "RestockOrders",
                new NpgsqlParameter("id", restockOrderId)
            );
        }

        public async Task<DataSet> GetRestockOrdersBySupplier(int supplierId)
        {
            const string sql = @"
                SELECT restock_order_id,
                       product_id,
                       supplier_id,
                       quantity,
                       order_date,
                       expected_delivery_date,
                       status
                FROM restock_order
                WHERE supplier_id = @supplierId
                ORDER BY order_date DESC;";

            return await FillDataSetAsync(
                sql,
                "RestockOrders",
                new NpgsqlParameter("supplierId", supplierId)
            );
        }

        public async Task<int> CreateRestockOrder(
            int productId,
            int supplierId,
            int quantity,
            DateTime orderDate,
            DateTime expectedDeliveryDate,
            RestockOrderStatus status)
        {
            const string sql = @"
                INSERT INTO restock_order
                (
                    product_id,
                    supplier_id,
                    quantity,
                    order_date,
                    expected_delivery_date,
                    status
                )
                VALUES
                (
                    @productId,
                    @supplierId,
                    @quantity,
                    @orderDate,
                    @expectedDeliveryDate,
                    @status
                )
                RETURNING restock_order_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("productId", productId);
            cmd.Parameters.AddWithValue("supplierId", supplierId);
            cmd.Parameters.AddWithValue("quantity", quantity);
            cmd.Parameters.AddWithValue("orderDate", orderDate);
            cmd.Parameters.AddWithValue("expectedDeliveryDate", expectedDeliveryDate);
            cmd.Parameters.AddWithValue("status", status.ToString());

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<bool> UpdateRestockOrder(int restockOrderId, int supplierId, int productId, int quantity, DateTime expectedDeliveryDate)
        {
            const string sql = @"
                UPDATE restock_order
                SET supplier_id            = @supplierId,
                    product_id             = @productId,
                    quantity               = @quantity,
                    expected_delivery_date = @expectedDeliveryDate
                WHERE restock_order_id = @id
                  AND status = 'DRAFT';";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("supplierId", supplierId);
            cmd.Parameters.AddWithValue("productId", productId);
            cmd.Parameters.AddWithValue("quantity", quantity);
            cmd.Parameters.AddWithValue("expectedDeliveryDate", expectedDeliveryDate);
            cmd.Parameters.AddWithValue("id", restockOrderId);

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }

        public async Task<bool> UpdateRestockOrderStatus(int restockOrderId, RestockOrderStatus status)
        {
            const string sql = @"
                UPDATE restock_order
                SET status = @status
                WHERE restock_order_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("status", status.ToString());
            cmd.Parameters.AddWithValue("id", restockOrderId);

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }

        public async Task<bool> DeleteRestockOrder(int restockOrderId)
        {
            const string sql = @"
                DELETE FROM restock_order
                WHERE restock_order_id = @id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("id", restockOrderId);

            var affected = await cmd.ExecuteNonQueryAsync();
            return affected == 1;
        }


        // Shared helper

        private async Task<DataSet> FillDataSetAsync(
            string sql,
            string tableName,
            params NpgsqlParameter[] parameters)
        {
            var dataSet = new DataSet();

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            using var cmd = new NpgsqlCommand(sql, conn);

            if (parameters != null && parameters.Length > 0)
            {
                cmd.Parameters.AddRange(parameters);
            }

            using var adapter = new NpgsqlDataAdapter(cmd);
            adapter.Fill(dataSet, tableName);

            return dataSet;
        }
    }
}

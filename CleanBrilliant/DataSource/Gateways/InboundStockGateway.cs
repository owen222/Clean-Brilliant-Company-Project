using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Infrastructure;
using Npgsql;
using System.Data;

namespace CleanBrilliant.DataSource.Gateways
{
    public sealed class InboundStockGateway : IInboundStockGateway
    {
        private readonly string _connString;

        public InboundStockGateway(IConfiguration config)
        {
            _connString = DbConnectionStringFactory.Create(config);
        }

        public async Task<int> CreateInboundStock(
            int restockOrderId,
            int productId,
            int supplierId,
            int quantity,
            string sourcePostalCode,
            DateOnly expiryDate,
            DateTime manufacturingDate,
            DateOnly arrivalDate)
        {
            const string sql = @"
                INSERT INTO inbound_stock
                (
                    restock_order_id,
                    product_id,
                    supplier_id,
                    quantity,
                    source_postal_code,
                    expiry_date,
                    manufacture_date,
                    arrival_date
                )
                VALUES
                (
                    @restockOrderId,
                    @productId,
                    @supplierId,
                    @quantity,
                    @sourcePostalCode,
                    @expiryDate,
                    @manufactureDate,
                    @arrivalDate
                )
                RETURNING inbound_stock_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("restockOrderId", restockOrderId);
            cmd.Parameters.AddWithValue("productId", productId);
            cmd.Parameters.AddWithValue("supplierId", supplierId);
            cmd.Parameters.AddWithValue("quantity", quantity);
            cmd.Parameters.AddWithValue("sourcePostalCode", sourcePostalCode);
            cmd.Parameters.AddWithValue("expiryDate", expiryDate.ToDateTime(TimeOnly.MinValue));
            cmd.Parameters.AddWithValue("manufactureDate", manufacturingDate.Date);
            cmd.Parameters.AddWithValue("arrivalDate", arrivalDate.ToDateTime(TimeOnly.MinValue));

            var result = await cmd.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }

        public async Task<DataSet> GetInboundStockBySupplier(int supplierId)
        {
            const string sql = @"
                SELECT inbound_stock_id,
                       restock_order_id,
                       product_id,
                       supplier_id,
                       quantity,
                       source_postal_code,
                       expiry_date,
                       manufacture_date,
                       arrival_date
                FROM inbound_stock
                WHERE supplier_id = @supplierId
                ORDER BY arrival_date DESC;";

            return await FillDataSetAsync(
                sql,
                "InboundStocks",
                new NpgsqlParameter("supplierId", supplierId)
            );
        }

        public async Task<DataSet> GetInboundStockByRestockOrderId(int restockOrderId)
        {
            const string sql = @"
                SELECT inbound_stock_id,
                       restock_order_id,
                       product_id,
                       supplier_id,
                       quantity,
                       source_postal_code,
                       expiry_date,
                       manufacture_date,
                       arrival_date
                FROM inbound_stock
                WHERE restock_order_id = @restockOrderId
                ORDER BY arrival_date DESC;";

            return await FillDataSetAsync(
                sql,
                "InboundStocks",
                new NpgsqlParameter("restockOrderId", restockOrderId)
            );
        }

        public async Task<DataSet> GetInboundStockBySupplierAndProduct(int supplierId, int productId)
        {
            const string sql = @"
                SELECT inbound_stock_id,
                       restock_order_id,
                       product_id,
                       supplier_id,
                       quantity,
                       source_postal_code,
                       expiry_date,
                       manufacture_date,
                       arrival_date
                FROM inbound_stock
                WHERE supplier_id = @supplierId
                  AND product_id = @productId
                ORDER BY arrival_date DESC;";

            return await FillDataSetAsync(
                sql,
                "InboundStocks",
                new NpgsqlParameter("supplierId", supplierId),
                new NpgsqlParameter("productId", productId)
            );
        }

        public async Task<DataSet> GetInboundStock()
        {
            const string sql = @"
                SELECT inbound_stock_id,
                       restock_order_id,
                       product_id,
                       supplier_id,
                       quantity,
                       source_postal_code,
                       expiry_date,
                       manufacture_date,
                       arrival_date
                FROM inbound_stock
                ORDER BY restock_order_id ASC;";

            return await FillDataSetAsync(sql, "InboundStocks");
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

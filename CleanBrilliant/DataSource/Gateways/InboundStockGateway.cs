using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using Npgsql;
using System.Data;

namespace CleanBrilliant.DataSource.Gateways
{
    public sealed class InboundStockGateway : IInboundStockGateway
    {
        private readonly string _connString;

        public InboundStockGateway(IConfiguration config)
        {
            _connString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Missing ConnectionStrings:DefaultConnection in appsettings.json");
        }


        public async Task<int> CreateInboundStock(InboundStock inbound)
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
                    @arrivalDate
                )
                RETURNING inbound_stock_id;";

            await using var conn = new NpgsqlConnection(_connString);
            await conn.OpenAsync();

            await using var cmd = new NpgsqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("restockOrderId", inbound.Get_RestockOrderId());
            cmd.Parameters.AddWithValue("productId", inbound.Get_ProductId());
            cmd.Parameters.AddWithValue("supplierId", inbound.Get_SupplierId());
            cmd.Parameters.AddWithValue("quantity", inbound.Get_Quantity());
            cmd.Parameters.AddWithValue("sourcePostalCode", inbound.Get_SourcePostalCode());
            cmd.Parameters.AddWithValue("expiryDate", inbound.Get_ExpiryDate().ToDateTime(TimeOnly.MinValue));
            cmd.Parameters.AddWithValue("arrivalDate", inbound.Get_ArrivalDate().ToDateTime(TimeOnly.MinValue));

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
                       arrival_date
                FROM inbound_stock
                ORDER BY restock_order_id ASC;";
            return await FillDataSetAsync(
                sql,
                "InboundStocks"
            );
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

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Stub;

namespace CleanBrilliant.Domain.Control
{
    public sealed class RestockManager : RestockSubject
    {
        private readonly IRestockGateway _restock_gateway;
        private readonly IInboundStockGateway _inbound_stock_gateway;
        private readonly IStockCommand _stock_command;
        private readonly ISupplierProductQuery _supplier_product_query;
        private readonly ISupplierAPIClient _supplier_api_client;
        private readonly ITotalCarbonService _carbon_service;

        public RestockManager(
            IRestockGateway restock_gateway,
            IInboundStockGateway inbound_stock_gateway,
            IStockCommand stock_command,
            ISupplierProductQuery supplier_product_query,
            ISupplierAPIClient supplier_api_client,
            ITotalCarbonService carbon_service,
            IEnumerable<IRestockObserver> observers)
        {
            _restock_gateway = restock_gateway;
            _inbound_stock_gateway = inbound_stock_gateway;
            _stock_command = stock_command;
            _supplier_product_query = supplier_product_query;
            _supplier_api_client = supplier_api_client;
            _carbon_service = carbon_service;

            foreach (var observer in observers)
            {
                RegisterObserver(observer);
            }
        }


        public async Task<IReadOnlyList<RestockOrder>> ViewRestockOrders()
        {
            var dataSet = await _restock_gateway.GetAllRestockOrders();
            return MapRestockOrders(dataSet);
        }

        public async Task CreateRestockOrder(int supplierID, int productID, int qty, DateTime expectedDelivery)
        {
            var today = DateTime.UtcNow;


            if (expectedDelivery <= today)
                throw new ArgumentException("Expected delivery date must be after today.");
            if (qty <= 0)
                throw new ArgumentException("Quantity must be greater than zero.");
            if (!await _supplier_product_query.DoesSupplierProductMappingExist(supplierID, productID))
                throw new ArgumentException($"Supplier {supplierID} does not supply product {productID}.");

            await _restock_gateway.CreateRestockOrder(
                productId:            productID,
                supplierId:           supplierID,
                quantity:             qty,
                orderDate:            today,
                expectedDeliveryDate: expectedDelivery,
                status:               RestockOrderStatus.DRAFT
            );
        }

        public async Task UpdateRestockOrder(int restockOrderID, int supplierID, int productID, int qty, DateTime expectedDelivery)
        {
            if (expectedDelivery <= DateTime.UtcNow)
                throw new ArgumentException("Expected delivery date must be after today.");
            if (qty <= 0)
                throw new ArgumentException("Quantity must be greater than zero.");
            if (!await _supplier_product_query.DoesSupplierProductMappingExist(supplierID, productID))
                throw new ArgumentException($"Supplier {supplierID} does not supply product {productID}.");

            var dataSet = await _restock_gateway.GetRestockOrderById(restockOrderID);
            var orders = MapRestockOrders(dataSet);
            var order = orders.FirstOrDefault();
            if (order == null)
                throw new InvalidOperationException($"Restock order {restockOrderID} not found.");

            if (order.GetStatus() != RestockOrderStatus.DRAFT)
                throw new InvalidOperationException($"Restock order {restockOrderID} is not a DRAFT and cannot be updated.");

            order.UpdateDetails(supplierID, productID, qty, expectedDelivery);

            var updated = await _restock_gateway.UpdateRestockOrder(restockOrderID, order.GetSupplierId(), order.GetProductId(), order.GetQuantity(), order.GetExpectedDeliveryDate());
            if (!updated)
                throw new InvalidOperationException($"Failed to persist update for restock order {restockOrderID}.");
        }

        public async Task DeleteRestockOrder(int restockOrderID)
        {
            await _restock_gateway.DeleteRestockOrder(restockOrderID);
        }

        public async Task SubmitRestockOrder(int restockOrderID)
        {
            await _restock_gateway.UpdateRestockOrderStatus(restockOrderID, RestockOrderStatus.SUBMITTED);
            _supplier_api_client.SendRestockOrderToSupplier(restockOrderID);
        }



        // Inbound Stock Management

        public async Task<IReadOnlyList<InboundStock>> ViewinboundReceipts()
        {
            var dataSet = await _inbound_stock_gateway.GetInboundStock();
            return MapInboundStocks(dataSet);
        }

        public async Task RecordInboundReceipt(
            int restockOrderID,
            string source,
            int quantity,
            DateTime expiry,
            DateTime manufacturingDate
        )
        {
            var arrival = DateTime.UtcNow;

            if (manufacturingDate > arrival)
                throw new ArgumentException("Manufacturing date cannot be after the received date.");

            if (expiry < arrival)
                throw new ArgumentException("Expiry date cannot be before the received date.");

            var restockOrderDataSet = await _restock_gateway.GetRestockOrderById(restockOrderID);
            var restockOrders = MapRestockOrders(restockOrderDataSet);

            var restockOrder = restockOrders.FirstOrDefault();
            if (restockOrder == null)
            {
                throw new InvalidOperationException($"Restock order {restockOrderID} not found.");
            }

            var newInboundStockId = await _inbound_stock_gateway.CreateInboundStock(
                restockOrderId:   restockOrderID,
                productId:        restockOrder.GetProductId(),
                supplierId:       restockOrder.GetSupplierId(),
                quantity:         quantity,
                sourcePostalCode: source,
                expiryDate:       expiry,
                manufacturingDate: manufacturingDate,
                arrivalDate:      arrival
            );

            if (newInboundStockId <= 0)
            {
                throw new InvalidOperationException("Inbound stock insert failed.");
            }
            //Inform of new stock
            await _stock_command.RecordInboundRestock(
                productId:         restockOrder.GetProductId(),
                manufacturingDate: manufacturingDate,
                expiryDate:        expiry,
                quantity:          quantity
            );


            //Check and update restock order status
            var inboundDataSet = await _inbound_stock_gateway.GetInboundStockByRestockOrderId(restockOrderID);
            var inboundStocks = MapInboundStocks(inboundDataSet);

            var totalReceived = inboundStocks.Sum(x => x.GetQuantity());

            if (totalReceived >= restockOrder.GetQuantity())
            {
                await _restock_gateway.UpdateRestockOrderStatus(
                    restockOrderID,
                    RestockOrderStatus.FULFILLED
                );
            }

            _ = NotifyObserversAsync(
                restockOrder.GetSupplierId(),
                restockOrder.GetProductId(),
                restockOrderID,
                restockOrder.GetQuantity(),
                totalReceived,
                restockOrder.GetExpectedDeliveryDate(),
                arrival
            );

            _carbon_service.GetSupplierOrderCarbon(restockOrderID, source, string.Empty);
        }

        public async Task<List<Dictionary<string, int>>> GetInBoundInformation(int supplierID)
        {
            var dataSet = await _inbound_stock_gateway.GetInboundStockBySupplier(supplierID);
            var inboundList = MapInboundStocks(dataSet);

            var result = inboundList
                .GroupBy(x => x.GetProductId())
                .Select(g => new Dictionary<string, int>
                {
                    { "ProductID", g.Key },
                    { "Quantity", g.Sum(x => x.GetQuantity()) }
                })
                .ToList();

            return result;
        }



        //Mapping functions to convert DataSet to domain entities
        private List<RestockOrder> MapRestockOrders(DataSet dataSet)
        {
            var orders = new List<RestockOrder>();

            if (dataSet == null || dataSet.Tables.Count == 0 || dataSet.Tables[0] == null)
                return orders;

            foreach (DataRow row in dataSet.Tables[0].Rows)
            {
                var statusText = row["status"]?.ToString() ?? RestockOrderStatus.DRAFT.ToString();

                if (!System.Enum.TryParse(statusText, true, out RestockOrderStatus status))
                {
                    status = RestockOrderStatus.DRAFT;
                }

                var order = new RestockOrder(
                    restockOrderId: Convert.ToInt32(row["restock_order_id"]),
                    orderDate: ToDateTime(row["order_date"]),
                    expectedDeliveryDate: ToDateTime(row["expected_delivery_date"]),
                    productId: Convert.ToInt32(row["product_id"]),
                    supplierId: Convert.ToInt32(row["supplier_id"]),
                    quantity: Convert.ToInt32(row["quantity"]),
                    status: status
                );

                orders.Add(order);
            }

            return orders;
        }

        private List<InboundStock> MapInboundStocks(DataSet dataSet)
        {
            var inboundStocks = new List<InboundStock>();

            if (dataSet == null || dataSet.Tables.Count == 0 || dataSet.Tables[0] == null)
                return inboundStocks;

            foreach (DataRow row in dataSet.Tables[0].Rows)
            {
                var inbound = new InboundStock(
                    restockOrderId: Convert.ToInt32(row["restock_order_id"]),
                    productId: Convert.ToInt32(row["product_id"]),
                    supplierId: Convert.ToInt32(row["supplier_id"]),
                    quantity: Convert.ToInt32(row["quantity"]),
                    sourcePostalCode: row["source_postal_code"]?.ToString() ?? string.Empty,
                    expiryDate: ToDateTime(row["expiry_date"]),
                    manufacturingDate: ToDateTime(row["manufacture_date"]),
                    arrivalDate: ToDateTime(row["arrival_date"])
                );

                inboundStocks.Add(inbound);
            }

            return inboundStocks;
        }

        private static DateTime ToDateTime(object value)
        {
            if (value == null || value == DBNull.Value)
                throw new InvalidOperationException("Date value is null.");

            return value switch
            {
                DateTime dt => dt,
                DateOnly d => d.ToDateTime(TimeOnly.MinValue),
                string s when DateTime.TryParse(s, out var dt) => dt,
                _ => throw new InvalidCastException(
                    $"Cannot convert value of type '{value.GetType()}' to DateTime."
                )
            };
        }
    }
}

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.Control
{
    public sealed class RestockManager : IRestockSubject
    {
        private readonly IRestockGateway _restock_gateway;
        private readonly IInboundStockGateway _inbound_stock_gateway;
        private readonly IStockCommand _stock_command;
        private readonly List<IRestockObserver> observers = new();
        private readonly ISupplierScoring _supplierScoringManager;
        private readonly ILeadTimeAnalyticsObserver _leadTimeAnalyticsObserver;

        public RestockManager(
            IRestockGateway restock_gateway,
            IInboundStockGateway inbound_stock_gateway,
            IStockCommand stock_command,
            ISupplierScoring scoring,
            ILeadTimeAnalyticsObserver leadTimeAnalyticsObserver)
        {
            _restock_gateway = restock_gateway;
            _inbound_stock_gateway = inbound_stock_gateway;
            _stock_command = stock_command;
            _supplierScoringManager = scoring;
            _leadTimeAnalyticsObserver = leadTimeAnalyticsObserver;
            // Register SupplierScoringManager as an observer if possible
            if (_supplierScoringManager is IRestockObserver observer)
                RegisterObserver(observer);

            if (_leadTimeAnalyticsObserver is IRestockObserver leadTimeObserver)
                RegisterObserver(leadTimeObserver);
        }

        // Observer pattern — IRestockSubject implementation
        public void RegisterObserver(IRestockObserver o)
        {
            if (!observers.Contains(o))
                observers.Add(o);
        }

        public void UnregisterObserver(IRestockObserver o)
        {
            observers.Remove(o);
        }

        public void NotifyObservers(int supplierId, int productId, string sourcePostal, int qty, DateOnly expectedDate, DateOnly actualDate)
        {
            foreach (var observer in observers)
                observer.Update(supplierId, productId, sourcePostal, qty, expectedDate, actualDate);
        }

        public async Task<IReadOnlyList<RestockOrder>> ViewRestockOrders()
        {
            var dataSet = await _restock_gateway.GetAllRestockOrders();
            return MapRestockOrders(dataSet);
        }

        public async Task CreateRestockOrder(int supplierID, int productID, int qty, DateOnly expectedDelivery)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            if (expectedDelivery <= today)
                throw new ArgumentException("Expected delivery date must be after today.");

            await _restock_gateway.CreateRestockOrder(
                productId:            productID,
                supplierId:           supplierID,
                quantity:             qty,
                orderDate:            today,
                expectedDeliveryDate: expectedDelivery,
                status:               RestockOrderStatus.DRAFT
            );
        }

        public async Task DeleteRestockOrder(int restockOrderID)
        {
            await _restock_gateway.DeleteRestockOrder(restockOrderID);
        }

        public async Task SubmitRestockOrder(int restockOrderID)
        {
            await _restock_gateway.UpdateRestockOrderStatus(restockOrderID, RestockOrderStatus.SUBMITTED);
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
            DateOnly expiry,
            DateTime manufacturingDate
        )
        {
            var arrival = DateOnly.FromDateTime(DateTime.UtcNow);

            var manufacturingDateOnly = DateOnly.FromDateTime(manufacturingDate);
            if (manufacturingDateOnly > arrival)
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

            var receiptInfo = restockOrder.GetOrderReceiptInfo();
            var timelineInfo = restockOrder.GetDeliveryTimelineInfo();

            var newInboundStockId = await _inbound_stock_gateway.CreateInboundStock(
                restockOrderId:   restockOrderID,
                productId:        receiptInfo.ProductId,
                supplierId:       receiptInfo.SupplierId,
                quantity:         quantity,
                sourcePostalCode: source,
                expiryDate:       expiry,
                manufacturingDate: manufacturingDate,
                arrivalDate:      arrival
            );

            if (newInboundStockId <=0)
            {
                throw new InvalidOperationException("Inbound stock insert failed.");
            }
            //Inform of new stock
            await _stock_command.RecordInboundRestock(
                productId:         receiptInfo.ProductId,
                manufacturingDate: manufacturingDate,
                expiryDate:        expiry.ToDateTime(TimeOnly.MinValue),
                quantity:          quantity
            );


            //Check and update restock order status
            var inboundDataSet = await _inbound_stock_gateway.GetInboundStockByRestockOrderId(restockOrderID);
            var inboundStocks = MapInboundStocks(inboundDataSet);

            var totalReceived = inboundStocks.Sum(x => x.GetQuantity());

            if (totalReceived >= receiptInfo.OrderedQuantity)
            {
                await _restock_gateway.UpdateRestockOrderStatus(
                    restockOrderID,
                    RestockOrderStatus.FULFILLED
                );

                NotifyObservers(receiptInfo.SupplierId, receiptInfo.ProductId, source, totalReceived, timelineInfo.ExpectedDeliveryDate, arrival);
            }

            // Supplier scoring update is now triggered by observer, not directly
        }

        public async Task<List<Dictionary<string, int>>> GetInBoundInformation(int supplierID)
        {
            var dataSet = await _inbound_stock_gateway.GetInboundStockBySupplier(supplierID);
            var inboundList = MapInboundStocks(dataSet);

            var result = inboundList
                .Select(x => x.GetProductStockEntry())
                .GroupBy(entry => entry.ProductId)
                .Select(g => new Dictionary<string, int>
                {
                    { "ProductID", g.Key },
                    { "Quantity", g.Sum(entry => entry.Quantity) }
                })
                .ToList();

            return result;
        }

        public async Task<List<Tuple<int, DateOnly, DateOnly>>> ListSupplierDeliveryTimeline(int supplierID)
        {
            var orderDataSet = await _restock_gateway.GetRestockOrdersBySupplier(supplierID);
            var orders = MapRestockOrders(orderDataSet);

            var list = new List<Tuple<int, DateOnly, DateOnly>>();

            foreach (var order in orders)
            {
                var timelineInfo = order.GetDeliveryTimelineInfo();

                var inboundDataSet =
                    await _inbound_stock_gateway.GetInboundStockByRestockOrderId(order.GetRestockOrderId());

                var inboundForOrder = MapInboundStocks(inboundDataSet);

                var actualArrivalDate = inboundForOrder.Count == 0
                    ? DateOnly.MinValue
                    : inboundForOrder.Min(x => x.GetArrivalDate());

                list.Add(Tuple.Create(
                    timelineInfo.ProductId,
                    timelineInfo.ExpectedDeliveryDate,
                    actualArrivalDate
                ));
            }

            return list;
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
                    orderDate: ToDateOnly(row["order_date"]),
                    expectedDeliveryDate: ToDateOnly(row["expected_delivery_date"]),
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
                    expiryDate: ToDateOnly(row["expiry_date"]),
                    manufacturingDate: ToDateTimeSafe(row["manufacture_date"]),
                    arrivalDate: ToDateOnly(row["arrival_date"])
                );

                inboundStocks.Add(inbound);
            }

            return inboundStocks;
        }

        private static DateOnly ToDateOnly(object value)
        {
            if (value == null || value == DBNull.Value)
                throw new InvalidOperationException("Date value is null.");

            return value switch
            {
                DateOnly d => d,
                DateTime dt => DateOnly.FromDateTime(dt),
                string s when DateOnly.TryParse(s, out var d) => d,
                string s when DateTime.TryParse(s, out var dt) => DateOnly.FromDateTime(dt),
                _ => throw new InvalidCastException(
                    $"Cannot convert value of type '{value.GetType()}' to DateOnly."
                )
            };
        }

        private static DateTime ToDateTimeSafe(object value)
        {
            if (value == DBNull.Value || value == null)
                return new DateTime(2026, 2, 1);

            if (value is DateTime dt)
                return dt;

            if (value is DateOnly d)
                return d.ToDateTime(TimeOnly.MinValue);

            return DateTime.Parse(value.ToString()!);
        }
    }
}

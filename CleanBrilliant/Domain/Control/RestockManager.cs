using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;

namespace CleanBrilliant.Domain.Control
{
    public sealed class RestockManager
    {
        private readonly IRestockGateway _gateway;

        public RestockManager(IRestockGateway gateway)
        {
            _gateway = gateway;
        }

        // + viewRestockOrders(): List<RestockOrder>
        public async Task<IReadOnlyList<RestockOrder>> ViewRestockOrders()
        {
            return await _gateway.GetAllRestockOrdersAsync();
        }

        // + createRestockOrder(supplierID: Int, productID: Int, qty: Int, DateOnly expectedDelivery): void
        public async Task CreateRestockOrder(int supplierID, int productID, int qty, DateOnly expectedDelivery)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var order = new RestockOrder(
                restockOrderId: 0,
                orderDate: today,
                expectedDeliveryDate: expectedDelivery,
                productId: productID,
                supplierId: supplierID,
                quantity: qty,
                status: RestockOrderStatus.DRAFT
            );

            await _gateway.CreateRestockOrderAsync(order);
        }

        // deleteRestockOrder(restockOrderID: Int): void
        public async Task DeleteRestockOrder(int restockOrderID)
        {
            await _gateway.DeleteRestockOrderAsync(restockOrderID);
        }

        // submitRestockOrder(restockOrderID: Int): void
        public async Task SubmitRestockOrder(int restockOrderID)
        {
            await _gateway.UpdateRestockOrderStatusAsync(restockOrderID, RestockOrderStatus.SUBMITTED);
        }

        // recordInboundRecieipt(supplierID: Int, restockOrderID: Int, productID: Int, source: String, quantity: Int, expiry: Date)
        public async Task RecordInboundReceipt(
            int supplierID,
            int restockOrderID,
            int productID,
            string source,
            int quantity,
            DateOnly expiry
        )
        {
            var arrival = DateOnly.FromDateTime(DateTime.UtcNow);

            var inbound = new InboundStock(
                supplierId: supplierID,
                restockOrderId: restockOrderID,
                productId: productID,
                sourcePostalCode: source,
                quantity: quantity,
                arrivalDate: arrival,
                expiryDate: expiry
            );

            await _gateway.CreateInboundStockAsync(inbound);

            // Mark the order as delivered once inbound is recorded
            await _gateway.UpdateRestockOrderStatusAsync(restockOrderID, RestockOrderStatus.FULFILLED);
        }

        // getInBoundInformation(supplierID:int): List<Map<String, Int,Int>>
        public async Task<List<Dictionary<string, int>>> GetInBoundInformation(int supplierID)
        {
            var inboundList = await _gateway.GetInboundStockBySupplierAsync(supplierID);

            var result = inboundList
                .GroupBy(x => x.ProductId)
                .Select(g => new Dictionary<string, int>
                {
                    { "ProductID", g.Key },
                    { "Quantity", g.Sum(x => x.Quantity) }
                })
                .ToList();

            return result;
        }

        // +listSupplierDeliveryTimeline(supplierID: Int):List<Tuple<Int, DateOnly, DateOnly>>
        // productId, expectedTime, actualTime
        public async Task<List<Tuple<int, DateOnly, DateOnly>>> ListSupplierDeliveryTimeline(int supplierID)
        {
            var orders = await _gateway.GetRestockOrdersBySupplierAsync(supplierID);

            var list = new List<Tuple<int, DateOnly, DateOnly>>();

            foreach (var order in orders)
            {
                // expectedTime directly from entity (already DateOnly)
                var expectedTime = order.ExpectedDeliveryDate;

                // Get inbound for this restock order
                var inboundForOrder =
                    await _gateway.GetInboundStockByRestockOrderIdAsync(order.RestockOrderId);

                // Earliest arrival date (if exists)
                var actualArrivalDate = inboundForOrder.Count == 0
                    ? DateOnly.MinValue
                    : inboundForOrder.Min(x => x.ArrivalDate);

                list.Add(Tuple.Create(
                    order.ProductId,
                    expectedTime,
                    actualArrivalDate
                ));
            }

            return list;
        }
    }
}
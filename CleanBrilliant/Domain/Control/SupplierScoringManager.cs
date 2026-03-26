using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Enum;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CleanBrilliant.Domain.Control
{
    public class SupplierScoringManager : ISupplierScoreSubject, ISupplierScoring, IRestockObserver
    {
        private readonly IPerformanceRecordMapper _recordMapper;
        private readonly IRestockGateway _restockGateway;
        private readonly IInboundStockGateway _inboundStockGateway;
        private readonly List<ISupplierScoreObserver> observers = new();
        private PerformanceRecord? _lastUpdatedRecord;

        public SupplierScoringManager(IPerformanceRecordMapper recordMapper, IRestockGateway restockGateway, IInboundStockGateway inboundStockGateway)
        {
            _recordMapper = recordMapper;
            _restockGateway = restockGateway;
            _inboundStockGateway = inboundStockGateway;
        }

        public Task UpdateAsync(int supplierId, int productId, string sourcePostal, int qty, DateOnly expectedDate, DateOnly actualDate)
        {
            GenerateScore(supplierId);
            return Task.CompletedTask;
        }

        public float CalculateTimeliness(DateTime expectedDate, DateTime receivedDate)
        {
            if (receivedDate <= expectedDate) return 1.0f;
            var daysLate = (receivedDate - expectedDate).Days;
            return Math.Max(0f, 1.0f - daysLate * 0.05f);
        }

        public float CalculateAccuracy(int quantityOrdered, int quantityReceived)
        {
            if (quantityOrdered <= 0) return 0f;
            var ratio = (float)quantityReceived / quantityOrdered;
            return Math.Clamp(ratio, 0f, 1f);
        }

        public void GenerateScore(int supplierId)
        {
            // Fetch all restock orders for this supplier
            var restockOrdersDataSet = _restockGateway.GetRestockOrdersBySupplier(supplierId).GetAwaiter().GetResult();
            var restockOrders = MapRestockOrders(restockOrdersDataSet);

            float totalAccuracy = 0f;
            float totalOnTime = 0f;
            int accuracyOrderCount = 0;
            int orderCount = 0;

            foreach (var order in restockOrders)
            {
                var orderedQty = order.GetOrderReceiptInfo().OrderedQuantity;
                // Get all inbound stock for this restock order
                var inboundDataSet = _inboundStockGateway.GetInboundStockByRestockOrderId(order.GetRestockOrderId()).GetAwaiter().GetResult();
                var inboundStocks = MapInboundStocks(inboundDataSet);
                var receivedQty = inboundStocks.Sum(x => x.GetQuantity());

                totalAccuracy += CalculateAccuracy(orderedQty, receivedQty);
                accuracyOrderCount++;

                // Timeliness: compare earliest arrival to expected delivery
                if (inboundStocks.Count > 0)
                {
                    var earliestArrival = inboundStocks.Min(x => x.GetArrivalDate());
                    var expected = order.GetDeliveryTimelineInfo().ExpectedDeliveryDate;
                    // Convert DateOnly to DateTime for calculation
                    var expectedDate = new DateTime(expected.Year, expected.Month, expected.Day);
                    var arrivalDate = new DateTime(earliestArrival.Year, earliestArrival.Month, earliestArrival.Day);
                    totalOnTime += CalculateTimeliness(expectedDate, arrivalDate);
                    orderCount++;
                }
            }


            float accuracy = accuracyOrderCount > 0 ? totalAccuracy / accuracyOrderCount : 1.0f;
            accuracy = Math.Clamp(accuracy, 0f, 1f);
            float onTime = orderCount > 0 ? totalOnTime / orderCount : 1.0f;
            onTime = Math.Clamp(onTime, 0f, 1f);

            // Scale to 50 points each
            float accuracyScore = accuracy * 50f;
            float onTimeScore = onTime * 50f;
            float finalScore = accuracyScore + onTimeScore;
            if (finalScore > 100f) finalScore = 100f;

            var records = _recordMapper.FindBySupplier(supplierId);
            PerformanceRecord record;
            if (!records.Any())
            {
                record = new PerformanceRecord
                {
                    SupplierId = supplierId,
                    TransactionDate = DateTime.UtcNow,
                    OnTimeScore = onTimeScore,
                    AccuracyScore = accuracyScore,
                    FinalScore = finalScore
                };
                // RiskLevel: >90 = LOW, 70-90 = MEDIUM, <70 = HIGH
                record.RiskLevel = finalScore > 90f ? CleanBrilliant.Domain.Enum.RiskLevel.LOW
                                    : finalScore >= 70f ? CleanBrilliant.Domain.Enum.RiskLevel.MEDIUM
                                    : CleanBrilliant.Domain.Enum.RiskLevel.HIGH;
                _recordMapper.Insert(record);
            }
            else
            {
                record = records.OrderByDescending(r => r.TransactionDate).First();
                record.OnTimeScore = onTimeScore;
                record.AccuracyScore = accuracyScore;
                record.FinalScore = finalScore;
                record.RiskLevel = finalScore > 90f ? CleanBrilliant.Domain.Enum.RiskLevel.LOW
                                    : finalScore >= 70f ? CleanBrilliant.Domain.Enum.RiskLevel.MEDIUM
                                    : CleanBrilliant.Domain.Enum.RiskLevel.HIGH;
                _recordMapper.Update(record);
            }

            _lastUpdatedRecord = record;
            NotifyObservers();
        }

        // Helper methods to map DataSet to domain objects (copied from RestockManager for reuse)
        private List<RestockOrder> MapRestockOrders(System.Data.DataSet dataSet)
        {
            var list = new List<RestockOrder>();
            if (dataSet == null || dataSet.Tables.Count == 0) return list;
            foreach (System.Data.DataRow row in dataSet.Tables[0].Rows)
            {
                DateOnly expectedDeliveryDate;
                var expectedObj = row["expected_delivery_date"];
                if (expectedObj is DateOnly d1)
                    expectedDeliveryDate = d1;
                else
                    expectedDeliveryDate = DateOnly.FromDateTime(Convert.ToDateTime(expectedObj));

                DateOnly orderDate;
                var orderObj = row["order_date"];
                if (orderObj is DateOnly d2)
                    orderDate = d2;
                else
                    orderDate = DateOnly.FromDateTime(Convert.ToDateTime(orderObj));

                list.Add(new RestockOrder(
                    productId: Convert.ToInt32(row["product_id"]),
                    supplierId: Convert.ToInt32(row["supplier_id"]),
                    quantity: Convert.ToInt32(row["quantity"]),
                    expectedDeliveryDate: expectedDeliveryDate,
                    status: System.Enum.TryParse<RestockOrderStatus>(row["status"].ToString(), out var s) ? s : RestockOrderStatus.DRAFT,
                    orderDate: orderDate,
                    restockOrderId: Convert.ToInt32(row["restock_order_id"])
                ));
            }
            return list;
        }

        private List<InboundStock> MapInboundStocks(System.Data.DataSet dataSet)
        {
            var list = new List<InboundStock>();
            if (dataSet == null || dataSet.Tables.Count == 0) return list;
            foreach (System.Data.DataRow row in dataSet.Tables[0].Rows)
            {
                DateOnly expiryDate;
                var expiryObj = row["expiry_date"];
                if (expiryObj is DateOnly ed)
                    expiryDate = ed;
                else
                    expiryDate = DateOnly.FromDateTime(Convert.ToDateTime(expiryObj));

                DateOnly arrivalDate;
                var arrivalObj = row["arrival_date"];
                if (arrivalObj is DateOnly ad)
                    arrivalDate = ad;
                else
                    arrivalDate = DateOnly.FromDateTime(Convert.ToDateTime(arrivalObj));

                list.Add(new InboundStock(
                    restockOrderId: Convert.ToInt32(row["restock_order_id"]),
                    productId: Convert.ToInt32(row["product_id"]),
                    supplierId: Convert.ToInt32(row["supplier_id"]),
                    quantity: Convert.ToInt32(row["quantity"]),
                    sourcePostalCode: Convert.ToString(row["source_postal_code"]) ?? string.Empty,
                    expiryDate: expiryDate,
                    manufacturingDate: row["manufacture_date"] is DateOnly d
    ? d.ToDateTime(TimeOnly.MinValue)
    : row["manufacture_date"] == DBNull.Value || row["manufacture_date"] == null
        ? new DateTime(DateTime.Now.Year, 2, 1)
        : Convert.ToDateTime(row["manufacture_date"]),
                    arrivalDate: arrivalDate
                ));
            }
            return list;
        }

        public void UpdateSupplierCategory(int supplierId)
        {
            var average = _recordMapper.CalculateAverageScore(supplierId, DateTime.UtcNow.AddMonths(-3));
            // placeholder for supplier category update logic
        }

        public List<PerformanceRecord> GetHighRiskSuppliers()
        {
            return _recordMapper.FindByRiskLevel(CleanBrilliant.Domain.Enum.RiskLevel.HIGH);
        }

        public void Attach(ISupplierScoreObserver observer)
        {
            if (!observers.Contains(observer)) observers.Add(observer);
        }

        public void Detach(ISupplierScoreObserver observer)
        {
            if (observers.Contains(observer)) observers.Remove(observer);
        }

        public void NotifyObservers()
        {
            if (_lastUpdatedRecord == null)
            {
                return;
            }

            foreach (var observer in observers)
            {
                observer.Update(_lastUpdatedRecord.SupplierId, _lastUpdatedRecord.FinalScore, _lastUpdatedRecord.RiskLevel);
            }
        }
    }
}

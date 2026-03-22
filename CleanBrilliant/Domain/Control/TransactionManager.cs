using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Strategy;
using CleanBrilliant.DTO;

namespace CleanBrilliant.Domain.Control
{
    public sealed class TransactionManager : ITransaction
    {
        private static readonly DateTime BroadStartDate = new(2000, 1, 1, 0, 0, 0);
        private static readonly DateTime BroadEndDate = new(2100, 1, 1, 0, 0, 0);

        private readonly ITransactionDataGateway _gateway;

        public TransactionManager(ITransactionDataGateway gateway)
        {
            _gateway = gateway;
        }

        public async Task<int> CreateTransactionRequest(int requestedBy, string type, Dictionary<string, string> parameters)
        {
            if (parameters is null)
                throw new ArgumentNullException(nameof(parameters));

            if (!parameters.TryGetValue("productId", out var productIdText) ||
                !int.TryParse(productIdText, out var productId) ||
                productId <= 0)
            {
                throw new ArgumentException("productId is required and must be a positive integer.");
            }

            if (!parameters.TryGetValue("quantityChange", out var qtyText) ||
                !int.TryParse(qtyText, out var quantityChange))
            {
                throw new ArgumentException("quantityChange is required and must be an integer.");
            }

            if (!parameters.TryGetValue("totalQuantityAfterChange", out var totalText) ||
                !int.TryParse(totalText, out var totalQuantityAfterChange) ||
                totalQuantityAfterChange < 0)
            {
                throw new ArgumentException("totalQuantityAfterChange is required and must be zero or greater.");
            }

            int? productBatchId = null;
            if (parameters.TryGetValue("productBatchId", out var batchText) &&
                !string.IsNullOrWhiteSpace(batchText))
            {
                if (!int.TryParse(batchText, out var batchId))
                    throw new ArgumentException("productBatchId must be an integer.");

                productBatchId = batchId;
            }

            var transaction = new Transaction(
                transactionID: 0,
                timeStamp: DateTime.UtcNow,
                productID: productId,
                productItemID: productBatchId,
                quantityChange: quantityChange,
                totalQuantityAfterChange: totalQuantityAfterChange,
                transactionType: TransactionTypeExtensions.ParseTransactionType(type)
            );

            return await _gateway.Insert(transaction);
        }

        public async Task CreateTransaction(int productId, int qtyChange, int totalQtyAfterChange, string type, int? productBatchId = null)
        {
            var transaction = new Transaction(
                transactionID: 0,
                timeStamp: DateTime.UtcNow,
                productID: productId,
                productItemID: productBatchId,
                quantityChange: qtyChange,
                totalQuantityAfterChange: totalQtyAfterChange,
                transactionType: TransactionTypeExtensions.ParseTransactionType(type)
            );

            await _gateway.Insert(transaction);
        }

        public Task<List<Transaction>> ListAllTransactions()
        {
            return _gateway.FindByDateRange(BroadStartDate, BroadEndDate);
        }

        public Task<List<Transaction>> ListTransactionsByProduct(int productId)
        {
            return _gateway.FindByProductAndDate(productId, BroadStartDate, BroadEndDate);
        }

        public async Task<List<ReportResult>> ListReports(string filterType)
        {
            var reportDate = ParseFilterAsDate(filterType);
            var (start, end) = GetDayRange(reportDate);

            var rows = await _gateway.FindByDateRange(start, end);
            return rows.Select(MapToReportResult).ToList();
        }

        public async Task<ReportResult?> ReadReport(int transactionId)
        {
            var transaction = await _gateway.FindById(transactionId);
            return transaction is null ? null : MapToReportResult(transaction);
        }

        public async Task<string> ExportReport(int transactionId, string format)
        {
            var report = await ReadReport(transactionId);
            if (report is null)
                throw new InvalidOperationException("Transaction report not found.");

            var exporter = ResolveExporter(format);
            return exporter.Export(new List<ReportResult> { report }, DateOnly.FromDateTime(report.Timestamp));
        }

        public async Task<string> ExportDailyReport(string filterType, string format)
        {
            var reportDate = ParseFilterAsDate(filterType);
            var rows = await ListReports(filterType);
            var exporter = ResolveExporter(format);

            return exporter.Export(rows, reportDate);
        }

        private static DateOnly ParseFilterAsDate(string filterType)
        {
            if (!DateOnly.TryParse(filterType, out var reportDate))
                throw new ArgumentException("filterType must be a valid date in yyyy-MM-dd format.");

            return reportDate;
        }

        private static (DateTime start, DateTime end) GetDayRange(DateOnly reportDate)
        {
            var start = reportDate.ToDateTime(TimeOnly.MinValue);
            var end = start.AddDays(1);
            return (start, end);
        }

        private static IReportExporter ResolveExporter(string format)
        {
            return format.Trim().ToLowerInvariant() switch
            {
                "csv" => new CsvExporter(),
                "json" => new JsonExporter(),
                "pdf" => new PdfExporter(),
                _ => throw new ArgumentException("Unsupported format. Use pdf, csv, or json.")
            };
        }

        private static ReportResult MapToReportResult(Transaction transaction)
        {
            return new ReportResult
            {
                TransactionId = transaction.GetTransactionID(),
                Timestamp = transaction.GetTimeStamp(),
                ProductId = transaction.GetProductID(),
                ProductName = transaction.GetProductName(),
                QuantityChange = transaction.GetQuantityChange(),
                TotalQuantityAfterChange = transaction.GetTotalQuantityAfterChange(),
                Type = transaction.GetTransactionType().ToDisplayString()
            };
        }
    }
}
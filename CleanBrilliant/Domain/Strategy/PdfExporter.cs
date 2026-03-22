using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.DTO;
using System.Text;

namespace CleanBrilliant.Domain.Strategy
{
    public sealed class PdfExporter : IReportExporter
    {
        public string Export(IReadOnlyList<ReportResult> reportRows, DateOnly reportDate)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Daily Transaction Report - {reportDate:yyyy-MM-dd}");
            sb.AppendLine(new string('=', 120));
            sb.AppendLine("Time                 TXN_ID  Product ID  Product Name                  Qty Change  Total After  Type");
            sb.AppendLine(new string('-', 120));

            foreach (var row in reportRows.OrderBy(r => r.Timestamp))
            {
                var time = row.Timestamp.ToString("yyyy-MM-dd HH:mm:ss").PadRight(20);
                var txnId = row.TransactionId.ToString().PadLeft(6);
                var productId = row.ProductId.ToString().PadLeft(10);
                var productName = TrimToWidth(row.ProductName, 28).PadRight(28);
                var qtyChange = row.QuantityChange.ToString().PadLeft(10);
                var totalAfter = row.TotalQuantityAfterChange.ToString().PadLeft(11);

                sb.AppendLine($"{time}  {txnId}  {productId}  {productName}  {qtyChange}  {totalAfter}  {row.Type}");
            }

            return sb.ToString();
        }

        private static string TrimToWidth(string value, int maxWidth)
        {
            value ??= string.Empty;

            if (value.Length <= maxWidth)
                return value;

            return value.Substring(0, maxWidth - 3) + "...";
        }
    }
}
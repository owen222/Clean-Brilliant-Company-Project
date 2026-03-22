using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.DTO;
using System.Text;

namespace CleanBrilliant.Domain.Strategy
{
    public sealed class CsvExporter : IReportExporter
    {
        public string Export(IReadOnlyList<ReportResult> reportRows, DateOnly reportDate)
        {
            var sb = new StringBuilder();

            sb.AppendLine($"Daily Transaction Report,{reportDate:yyyy-MM-dd}");
            sb.AppendLine("Time,TXN_ID,Product ID,Product Name,Quantity Change,Total Quantity After Change,Type");

            foreach (var row in reportRows.OrderBy(r => r.Timestamp))
            {
                sb.AppendLine(string.Join(",",
                    Escape(row.Timestamp.ToString("yyyy-MM-dd HH:mm:ss")),
                    Escape(row.TransactionId.ToString()),
                    Escape(row.ProductId.ToString()),
                    Escape(row.ProductName),
                    Escape(row.QuantityChange.ToString()),
                    Escape(row.TotalQuantityAfterChange.ToString()),
                    Escape(row.Type)
                ));
            }

            return sb.ToString();
        }

        private static string Escape(string value)
        {
            value ??= string.Empty;

            if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
                return $"\"{value.Replace("\"", "\"\"")}\"";

            return value;
        }
    }
}
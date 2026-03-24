using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.DTO;
using System.Text.Json;

namespace CleanBrilliant.Domain.Strategy
{
    public sealed class JsonExporter : IReportExporter
    {
        public string Export(IReadOnlyList<ReportResult> reportRows, DateOnly reportDate)
        {
            var payload = new
            {
                reportDate = reportDate.ToString("yyyy-MM-dd"),
                count = reportRows.Count,
                data = reportRows
            };

            return JsonSerializer.Serialize(payload, new JsonSerializerOptions
            {
                WriteIndented = true
            });
        }
    }
}
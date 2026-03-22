using CleanBrilliant.DTO;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IReportExporter
    {
        string Export(IReadOnlyList<ReportResult> reportRows, DateOnly reportDate);
    }
}
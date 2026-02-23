using CleanBrilliant.DTO;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IRestockQuery
    {
        Task<List<Tuple<String, int, DateTime, DateTime>>> ListSupplierDeliveryTimeline(int supplierID);
    }
}

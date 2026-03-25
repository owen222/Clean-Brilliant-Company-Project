using CleanBrilliant.DTO;

namespace CleanBrilliant.Domain.DomainInterface
{
    public interface IStockQuery
{
    Task<Dictionary<int, int>> GetAllCurrentStockLevel();

    Task<int> GetProductCurrentStockLevel(int productId);

    Task<Dictionary<int, int>> GetAllStockLevelThreshold();

    Task<Dictionary<int, int>> GetAllLowStockLevel();

    Task<List<DefectItemDTO>> GetDefectItems();

    Task<List<ProductBatchDTO>> GetBatches(int productId);
}
}
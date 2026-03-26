using CleanBrilliant.Domain.Enum;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface ISupplierScoreObserver
    {
        void Update(int supplierId, float newScore, RiskLevel riskLevel);
    }
}

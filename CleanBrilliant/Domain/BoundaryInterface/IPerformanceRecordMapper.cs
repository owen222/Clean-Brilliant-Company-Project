using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Enum;
using System;
using System.Collections.Generic;

namespace CleanBrilliant.Domain.BoundaryInterface
{
    public interface IPerformanceRecordMapper
    {
        List<PerformanceRecord> FindBySupplier(int supplierId);
        List<PerformanceRecord> FindByRiskLevel(RiskLevel riskLevel);
        int Insert(PerformanceRecord record);
        void Update(PerformanceRecord record);
        float CalculateAverageScore(int supplierId, DateTime startDate);
    }
}

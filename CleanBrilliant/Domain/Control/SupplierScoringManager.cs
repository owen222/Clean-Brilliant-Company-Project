using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CleanBrilliant.Domain.Control
{
    public class SupplierScoringManager : ISupplierScoreSubject
    {
        private readonly IPerformanceRecordMapper _recordMapper;
        private readonly List<ISupplierScoreObserver> observers = new();

        public SupplierScoringManager(IPerformanceRecordMapper recordMapper)
        {
            _recordMapper = recordMapper;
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
            var records = _recordMapper.FindBySupplier(supplierId);
            if (!records.Any()) return;

            var latest = records.OrderByDescending(r => r.TransactionDate).First();
            latest.FinalScore = (latest.OnTimeScore + latest.AccuracyScore) / 2f;
            latest.RiskLevel = latest.FinalScore >= 0.8f ? RiskLevel.LOW
                              : latest.FinalScore >= 0.5f ? RiskLevel.MEDIUM
                              : RiskLevel.HIGH;
            _recordMapper.Update(latest);

            NotifyObservers();
        }

        public void UpdateSupplierCategory(int supplierId)
        {
            var average = _recordMapper.CalculateAverageScore(supplierId, DateTime.UtcNow.AddMonths(-3));
            // placeholder for supplier category update logic
        }

        public List<PerformanceRecord> GetHighRiskSuppliers()
        {
            return _recordMapper.FindByRiskLevel(RiskLevel.HIGH);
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
            var highRisk = GetHighRiskSuppliers();
            foreach (var observer in observers)
            {
                foreach (var record in highRisk)
                {
                    observer.Update(record.SupplierId, record.FinalScore, record.RiskLevel);
                }
            }
        }
    }
}

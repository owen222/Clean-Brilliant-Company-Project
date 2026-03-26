using CleanBrilliant.Data.Gateways;
using CleanBrilliant.DataSource.Gateways;
using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Enum;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CleanBrilliant.Domain.Control
{
    public class SupplierScoringManager : ISupplierScoreSubject, IRestockObserver
    {
        private readonly IPerformanceRecordMapper _recordMapper;
        private readonly List<ISupplierScoreObserver> observers = new();
        private PerformanceRecord? _lastUpdatedRecord;

        public SupplierScoringManager(IPerformanceRecordMapper recordMapper) { 
            _recordMapper = recordMapper;
        }

        public Task UpdateAsync(int supplierId, int productId, int restockOrderId, int expectedQuantity, int receivedQuantity, DateTime expectedDate, DateTime actualDate)
        {
            GenerateScore(supplierId, productId, restockOrderId, expectedQuantity, receivedQuantity, expectedDate, actualDate);
            return Task.CompletedTask;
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

        public void GenerateScore(int supplierId, int productId, int restockOrderId, int expectedQuantity, int receivedQuantity, DateTime expectedDate, DateTime actualDate)
        {
            float newAccuracy = CalculateAccuracy(expectedQuantity, receivedQuantity);
            float newOnTime = CalculateTimeliness(expectedDate, actualDate);

            newAccuracy = Math.Clamp(newAccuracy, 0f, 1f);
            newOnTime = Math.Clamp(newOnTime, 0f, 1f);

            var records = _recordMapper.FindBySupplier(supplierId);
            PerformanceRecord record;

            if (!records.Any())
            {
                float accuracyScore = newAccuracy * 50f;
                float onTimeScore = newOnTime * 50f;
                float finalScore = accuracyScore + onTimeScore;
                if (finalScore > 100f) finalScore = 100f;

                record = new PerformanceRecord
                {
                    SupplierId = supplierId,
                    TransactionDate = DateTime.UtcNow,
                    AccuracyScore = accuracyScore,
                    OnTimeScore = onTimeScore,
                    FinalScore = finalScore
                    //To add count
                };

                record.RiskLevel = finalScore > 90f
                    ? CleanBrilliant.Domain.Enum.RiskLevel.LOW
                    : finalScore >= 70f
                        ? CleanBrilliant.Domain.Enum.RiskLevel.MEDIUM
                        : CleanBrilliant.Domain.Enum.RiskLevel.HIGH;

                _recordMapper.Insert(record);
            }
            else
            {
                record = records.OrderByDescending(r => r.TransactionDate).First();

                int oldCount = 1; // Stub to update with actual count from record when count is added to PerformanceRecord

                float oldAccuracy = record.AccuracyScore / 50f;
                float oldOnTime = record.OnTimeScore / 50f;

                float updatedAccuracy = ((oldAccuracy * oldCount) + newAccuracy) / (oldCount + 1);
                float updatedOnTime = ((oldOnTime * oldCount) + newOnTime) / (oldCount + 1);

                updatedAccuracy = Math.Clamp(updatedAccuracy, 0f, 1f);
                updatedOnTime = Math.Clamp(updatedOnTime, 0f, 1f);

                float accuracyScore = updatedAccuracy * 50f;
                float onTimeScore = updatedOnTime * 50f;
                float finalScore = accuracyScore + onTimeScore;
                if (finalScore > 100f) finalScore = 100f;

                record.TransactionDate = DateTime.UtcNow;
                record.AccuracyScore = accuracyScore;
                record.OnTimeScore = onTimeScore;
                record.FinalScore = finalScore;
                //record.ScoreCount = oldCount + 1;

                record.RiskLevel = finalScore > 90f
                    ? CleanBrilliant.Domain.Enum.RiskLevel.LOW
                    : finalScore >= 70f
                        ? CleanBrilliant.Domain.Enum.RiskLevel.MEDIUM
                        : CleanBrilliant.Domain.Enum.RiskLevel.HIGH;

                _recordMapper.Update(record);
            }

            _lastUpdatedRecord = record;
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
            if (_lastUpdatedRecord == null)
            {
                return;
            }

            foreach (var observer in observers)
            {
                observer.Update(_lastUpdatedRecord.SupplierId, _lastUpdatedRecord.FinalScore, _lastUpdatedRecord.RiskLevel);
            }
        }
    }
}

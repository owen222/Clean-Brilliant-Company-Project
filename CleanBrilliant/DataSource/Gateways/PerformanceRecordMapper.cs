using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliantProject.Data.Ef;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;

namespace CleanBrilliant.DataSource.Gateways
{
    public class PerformanceRecordMapper : IPerformanceRecordMapper
    {
        private readonly AppDbContext _dbContext;
        private readonly Dictionary<int, PerformanceRecord> _identityMap = new();

        public PerformanceRecordMapper(AppDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public List<PerformanceRecord> FindBySupplier(int supplierId)
        {
            var records = _dbContext.Set<PerformanceRecord>()
                .Where(r => r.SupplierId == supplierId)
                .OrderByDescending(r => r.TransactionDate)
                .ToList();
            foreach (var r in records)
            {
                _identityMap[r.PerformanceRecordId] = r;
            }
            return records;
        }

        public List<PerformanceRecord> FindByRiskLevel(RiskLevel riskLevel)
        {
            var riskLevelStr = riskLevel.ToString().ToUpper();
            // Inline the value as a single-quoted string and cast to risk_level. This is safe because riskLevel is an enum.
            var sql = $"SELECT * FROM supplier_scoring WHERE risk_level = '{riskLevelStr}'::risk_level";
            return _dbContext.PerformanceRecords
                .FromSqlRaw(sql)
                .OrderByDescending(r => r.TransactionDate)
                .ToList();
        }

        public int Insert(PerformanceRecord record)
        {
            _dbContext.Set<PerformanceRecord>().Add(record);
            _dbContext.SaveChanges();
            _identityMap[record.PerformanceRecordId] = record;
            return record.PerformanceRecordId;
        }

        public void Update(PerformanceRecord record)
        {
            if (_identityMap.ContainsKey(record.PerformanceRecordId))
            {
                _identityMap[record.PerformanceRecordId] = record;
            }
            _dbContext.Set<PerformanceRecord>().Update(record);
            _dbContext.SaveChanges();
        }

        public float CalculateAverageScore(int supplierId, DateTime startDate)
        {

            var scores = _dbContext.PerformanceRecords
                .Where(r => r.SupplierId == supplierId && r.TransactionDate >= startDate)
                .Select(r => r.FinalScore)
                .ToList();

            if (!scores.Any()) return 0f;
            return scores.Average();
        }
    }
}

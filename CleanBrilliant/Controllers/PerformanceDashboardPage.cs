using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.Entity;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;

namespace CleanBrilliant.Controllers
{
    public class PerformanceDashboardPage : Controller, ISupplierScoreObserver
    {
        private readonly IPerformanceRecordMapper _recordMapper;
        public List<PerformanceRecord> Records { get; private set; } = new();

        public PerformanceDashboardPage(IPerformanceRecordMapper recordMapper)
        {
            _recordMapper = recordMapper;
        }

        [HttpGet("/performance-dashboard")]
        public IActionResult Index()
        {
            Records = _recordMapper.FindByRiskLevel(RiskLevel.LOW)
                .Concat(_recordMapper.FindByRiskLevel(RiskLevel.MEDIUM))
                .Concat(_recordMapper.FindByRiskLevel(RiskLevel.HIGH))
                .OrderByDescending(r => r.FinalScore)
                .ToList();

            return View(Records);
        }

        public void DisplaySupplierRatings()
        {
            Records = _recordMapper.FindByRiskLevel(RiskLevel.LOW)
                .Concat(_recordMapper.FindByRiskLevel(RiskLevel.MEDIUM))
                .Concat(_recordMapper.FindByRiskLevel(RiskLevel.HIGH))
                .OrderByDescending(r => r.FinalScore)
                .ToList();
        }

        public void FilterByRiskLevel(RiskLevel riskLevel)
        {
            Records = _recordMapper.FindByRiskLevel(riskLevel)
                .OrderByDescending(r => r.FinalScore)
                .ToList();
        }

        public void Update(int supplierId, float newScore, RiskLevel riskLevel)
        {
            FilterByRiskLevel(riskLevel);
        }
    }
}

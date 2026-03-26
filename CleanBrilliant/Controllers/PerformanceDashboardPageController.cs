using CleanBrilliantProject.Data.Ef;

using CleanBrilliant.Domain.Control;
using CleanBrilliant.Domain.BoundaryInterface;
using CleanBrilliant.Domain.DomainInterface;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.Enum;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;
using System.Linq;

namespace CleanBrilliant.Controllers
{
    public class PerformanceDashboardPageController : Controller, ISupplierScoreObserver
    {
        private readonly IPerformanceRecordMapper _recordMapper;
        public List<PerformanceRecord> Records { get; private set; } = new();

        public PerformanceDashboardPageController(IPerformanceRecordMapper recordMapper)
        {
            _recordMapper = recordMapper;
        }

        [HttpGet("/test-observer")]
        public IActionResult TestObserver(
            [FromServices] SupplierScoringManager scoringManager,
            [FromServices] AppDbContext dbContext)
        {
            // Attach this dashboard as an observer
            scoringManager.Attach(this);


            // Get all supplier IDs from the suppliers table
            var supplierIds = dbContext.Set<Supplier>().Select(s => s.SupplierID).ToList();

            // Trigger a score update for every supplier
            foreach (var supplierId in supplierIds)
            {
                scoringManager.GenerateScore(supplierId);
            }

            // Optionally detach to avoid duplicate notifications in future
            scoringManager.Detach(this);

            return Content($"Observer test triggered for {supplierIds.Count} suppliers. Check your terminal for the observer log.");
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
            Console.WriteLine($"Observer triggered: Supplier {supplierId}, New Score: {newScore}, Risk Level: {riskLevel}");
            FilterByRiskLevel(riskLevel);
        }
    }
}

using Microsoft.AspNetCore.Mvc;
using CleanBrilliant.Domain.Entity;
using CleanBrilliant.Domain.BoundaryInterface;
using System.Threading.Tasks;
using System;

namespace CleanBrilliant.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class KpiConfigurationController : ControllerBase
    {
        private readonly IKpiConfigurationMapper _kpiConfigurationMapper;

        // Constructor: Dependency Injection for the KpiConfiguration Mapper service
        public KpiConfigurationController(IKpiConfigurationMapper kpiConfigurationMapper)
        {
            _kpiConfigurationMapper = kpiConfigurationMapper;
        }

        // GET: api/KpiConfiguration/test-connection
        [HttpGet("test-connection")]
        public async Task<IActionResult> TestConnection()
        {
            try
            {
                var kpiCount = await _kpiConfigurationMapper.CountAsync();  // Count the KPIs in the database
                return Ok(new
                {
                    success = true,
                    message = "Database connection successful",
                    kpiTableExists = true,
                    totalKpis = kpiCount,
                    timestamp = DateTime.UtcNow
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Database connection failed",
                    error = ex.Message
                });
            }
        }

        // POST: api/KpiConfiguration/create
        [HttpPost("create")]
        public async Task<IActionResult> Create([FromBody] KpiConfiguration kpi)
        {
            if (kpi == null)
                return BadRequest(new { success = false, message = "Missing KPI data." });

            try
            {
                var kpiId = await _kpiConfigurationMapper.InsertAsync(kpi);  // Insert new KPI into the database
                return Ok(new
                {
                    success = true,
                    message = "KPI created successfully",
                    kpiId
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Failed to create KPI",
                    error = ex.Message
                });
            }
        }

        // GET: api/KpiConfiguration
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var kpis = await _kpiConfigurationMapper.FindAllAsync();  // Fetch all KPIs
                return Ok(new
                {
                    success = true,
                    count = kpis.Count,
                    data = kpis
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Failed to retrieve KPIs",
                    error = ex.Message
                });
            }
        }

        // GET: api/KpiConfiguration/{id}
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            try
            {
                var kpi = await _kpiConfigurationMapper.FindByIdAsync(id);  // Fetch KPI by ID
                if (kpi == null)
                    return NotFound(new { success = false, message = "KPI not found" });

                return Ok(new
                {
                    success = true,
                    data = kpi
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Failed to retrieve KPI",
                    error = ex.Message
                });
            }
        }

        // DELETE: api/KpiConfiguration/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var result = await _kpiConfigurationMapper.DeleteAsync(id);  // Delete KPI by ID
                if (result == 0)
                    return NotFound(new { success = false, message = "KPI not found" });

                return Ok(new
                {
                    success = true,
                    message = "KPI deleted successfully"
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = "Failed to delete KPI",
                    error = ex.Message
                });
            }
        }
    }
}
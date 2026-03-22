using CleanBrilliant.Domain.Control;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace CleanBrilliant.Controllers
{
    [ApiController]
    [Route("api/transactions")]
    public sealed class TransactionController : ControllerBase
    {
        private readonly TransactionManager _control;

        public TransactionController(TransactionManager control)
        {
            _control = control;
        }

        [HttpGet("report")]
        public async Task<IActionResult> GetDailyReport([FromQuery] string date)
        {
            if (!DateOnly.TryParse(date, out var reportDate))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid date. Use yyyy-MM-dd."
                });
            }

            var rows = await _control.ListReports(reportDate.ToString("yyyy-MM-dd"));

            return Ok(new
            {
                success = true,
                reportDate = reportDate.ToString("yyyy-MM-dd"),
                count = rows.Count,
                data = rows
            });
        }

        [HttpGet("report/{transactionId:int}")]
        public async Task<IActionResult> PreviewReport([FromRoute] int transactionId)
        {
            if (transactionId <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid transactionId."
                });
            }

            var report = await _control.ReadReport(transactionId);
            if (report is null)
            {
                return NotFound(new
                {
                    success = false,
                    message = "Transaction not found."
                });
            }

            return Ok(new
            {
                success = true,
                data = report
            });
        }

        [HttpGet("report/export")]
        public async Task<IActionResult> DownloadReport([FromQuery] string date, [FromQuery] string format = "csv")
        {
            if (!DateOnly.TryParse(date, out var reportDate))
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Invalid date. Use yyyy-MM-dd."
                });
            }

            try
            {
                var safeFormat = format.Trim().ToLowerInvariant();
                var content = await _control.ExportDailyReport(reportDate.ToString("yyyy-MM-dd"), safeFormat);
                var fileName = $"daily-transaction-report-{reportDate:yyyy-MM-dd}.{safeFormat}";

                return safeFormat switch
                {
                    "csv" => File(Encoding.UTF8.GetBytes(content), "text/csv", fileName),
                    "json" => File(Encoding.UTF8.GetBytes(content), "application/json", fileName),
                    "pdf" => File(BuildSimplePdf(content), "application/pdf", fileName),
                    _ => BadRequest(new
                    {
                        success = false,
                        message = "Unsupported format. Use pdf, csv, or json."
                    })
                };
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        private static byte[] BuildSimplePdf(string text)
        {
            text ??= string.Empty;

            var sanitizedLines = text.Replace("\r", string.Empty)
                .Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => EscapePdfText(line.Length > 110 ? line[..110] : line))
                .ToList();

            var contentBuilder = new StringBuilder();
            contentBuilder.AppendLine("BT");
            contentBuilder.AppendLine("/F1 9 Tf");
            contentBuilder.AppendLine("50 780 Td");

            for (var i = 0; i < sanitizedLines.Count; i++)
            {
                if (i > 0)
                    contentBuilder.AppendLine("0 -12 Td");

                contentBuilder.AppendLine($"({sanitizedLines[i]}) Tj");
            }

            contentBuilder.AppendLine("ET");
            var stream = contentBuilder.ToString();

            var objects = new List<string>
            {
                "1 0 obj << /Type /Catalog /Pages 2 0 R >> endobj",
                "2 0 obj << /Type /Pages /Kids [3 0 R] /Count 1 >> endobj",
                "3 0 obj << /Type /Page /Parent 2 0 R /MediaBox [0 0 612 792] /Resources << /Font << /F1 4 0 R >> >> /Contents 5 0 R >> endobj",
                "4 0 obj << /Type /Font /Subtype /Type1 /BaseFont /Courier >> endobj",
                $"5 0 obj << /Length {Encoding.ASCII.GetByteCount(stream)} >> stream\n{stream}\nendstream endobj"
            };

            var sb = new StringBuilder();
            sb.Append("%PDF-1.4\n");

            var offsets = new List<int> { 0 };
            foreach (var obj in objects)
            {
                offsets.Add(Encoding.ASCII.GetByteCount(sb.ToString()));
                sb.Append(obj);
                sb.Append('\n');
            }

            var xrefOffset = Encoding.ASCII.GetByteCount(sb.ToString());
            sb.AppendLine("xref");
            sb.AppendLine($"0 {objects.Count + 1}");
            sb.AppendLine("0000000000 65535 f ");

            for (var i = 1; i < offsets.Count; i++)
                sb.AppendLine($"{offsets[i]:D10} 00000 n ");

            sb.AppendLine("trailer");
            sb.AppendLine($"<< /Size {objects.Count + 1} /Root 1 0 R >>");
            sb.AppendLine("startxref");
            sb.AppendLine(xrefOffset.ToString());
            sb.Append("%%EOF");

            return Encoding.ASCII.GetBytes(sb.ToString());
        }

        private static string EscapePdfText(string input)
        {
            return input
                .Replace("\\", "\\\\")
                .Replace("(", "\\(")
                .Replace(")", "\\)");
        }
    }
}
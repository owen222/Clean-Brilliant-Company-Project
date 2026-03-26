using CleanBrilliant.Domain.Control;
using CleanBrilliant.DTO;
using Microsoft.AspNetCore.Mvc;

namespace CleanBrilliant.Controllers
{
    [ApiController]
    [Route("api/today-transactions")]
    public sealed class TodayTransactionsController : ControllerBase
    {
        private readonly TodayTransactionManager _control;

        public TodayTransactionsController(TodayTransactionManager control)
        {
            _control = control;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            try
            {
                var transactions = await _control.ListTodayTransactions();

                var data = transactions.Select(t => new
                {
                    transactionId = t.TransactionId,
                    timeStamp = t.Timestamp,
                    productId = t.ProductId,
                    productBatchId = t.ProductItemId,
                    productName = t.ProductName,
                    quantityChange = t.QuantityChange,
                    totalQuantityAfterChange = t.TotalQtyAfterChange,
                    transactionType = t.TransactionType.ToString().ToUpperInvariant()
                }).ToList();

                return Ok(new
                {
                    success = true,
                    count = data.Count,
                    data
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Failed to retrieve today's transactions. {ex.Message}"
                });
            }
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById([FromRoute] int id)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Transaction ID must be greater than 0."
                });
            }

            try
            {
                var t = await _control.GetTodayTransaction(id);

                return Ok(new
                {
                    success = true,
                    data = new
                    {
                        transactionId = t.TransactionId,
                        timeStamp = t.Timestamp,
                        productId = t.ProductId,
                        productBatchId = t.ProductItemId,
                        productName = t.ProductName,
                        quantityChange = t.QuantityChange,
                        totalQuantityAfterChange = t.TotalQtyAfterChange,
                        transactionType = t.TransactionType.ToString().ToUpperInvariant()
                    }
                });
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new
                {
                    success = false,
                    message = $"Today's transaction with ID {id} was not found."
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Failed to retrieve the transaction. {ex.Message}"
                });
            }
        }

        [HttpPost]
        public async Task<IActionResult> Create([FromBody] TodayTransactionDTO dto)
        {
            if (dto is null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Request body is required."
                });
            }

            try
            {
                var newId = await _control.CreateTransaction(dto);

                return Ok(new
                {
                    success = true,
                    transactionId = newId,
                    message = "Transaction created successfully."
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Failed to create transaction. {ex.Message}"
                });
            }
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update([FromRoute] int id, [FromBody] TodayTransactionDTO dto)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Transaction ID must be greater than 0."
                });
            }

            if (dto is null)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Request body is required."
                });
            }

            try
            {
                await _control.UpdateTransaction(id, dto);

                return Ok(new
                {
                    success = true,
                    message = $"Transaction {id} updated successfully."
                });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (InvalidOperationException ex)
            {
                return NotFound(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Failed to update transaction. {ex.Message}"
                });
            }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete([FromRoute] int id)
        {
            if (id <= 0)
            {
                return BadRequest(new
                {
                    success = false,
                    message = "Transaction ID must be greater than 0."
                });
            }

            try
            {
                await _control.DeleteTransaction(id);

                return Ok(new
                {
                    success = true,
                    message = $"Transaction {id} deleted successfully."
                });
            }
            catch (InvalidOperationException ex)
            {
                return NotFound(new
                {
                    success = false,
                    message = ex.Message
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    success = false,
                    message = $"Failed to delete transaction. {ex.Message}"
                });
            }
        }
    }
}
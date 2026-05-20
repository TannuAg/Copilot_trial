using Microsoft.AspNetCore.Mvc;
using FinCore.Services.Models;
using FinCore.Services.Services;

namespace FinCore.API.Controllers
{
    // API controller for handling bank transfer operations.
    [ApiController]
    [Route("api/transfer")]
    public class TransferController : ControllerBase
    {
        private readonly TransferService _transferService;

        public TransferController(TransferService transferService)
        {
            _transferService = transferService ?? throw new ArgumentNullException(nameof(transferService));
        }

        // Processes a fund transfer between accounts and returns the transaction details.
        [HttpPost("transfer-funds")]
        public async Task<IActionResult> TransferFunds([FromBody] TransferRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new
                {
                    success = false,
                    errors = ModelState.Values.SelectMany(v => v.Errors.Select(e => e.ErrorMessage))
                });
            }

            var result = await _transferService.ProcessTransferAsync(request);

            if (!result.Success)
            {
                return BadRequest(new
                {
                    success = false,
                    errors = result.Errors
                });
            }

            return Ok(new
            {
                success = true,
                transactionId = result.TransactionId,
                isFraudDetected = result.IsFraudDetected,
                message = result.IsFraudDetected 
                    ? "Transfer processed successfully but flagged for fraud review."
                    : "Transfer completed successfully."
            });
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace FinCore.Services.Models
{
    // Result DTO that indicates transfer success, errors, and transaction details.
    public class TransferResult
    {
        public bool Success { get; set; }
        public IReadOnlyList<string> Errors { get; set; } = Array.Empty<string>();
        public int? TransactionId { get; set; }
        public bool IsFraudDetected { get; set; }

        // Creates a failed transfer result with the provided error messages.
        public static TransferResult Failure(IEnumerable<string> errors)
        {
            return new TransferResult
            {
                Success = false,
                Errors = errors.ToList().AsReadOnly()
            };
        }

        // Creates a successful transfer result with transaction ID and fraud flag.
        public static TransferResult SuccessResult(int transactionId, bool isFraudDetected)
        {
            return new TransferResult
            {
                Success = true,
                TransactionId = transactionId,
                IsFraudDetected = isFraudDetected,
                Errors = Array.Empty<string>()
            };
        }
    }
}

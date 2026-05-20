using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Threading.Tasks;
using FinCore.Services.Data;
using FinCore.Services.Models;
using Microsoft.EntityFrameworkCore;

namespace FinCore.Services.Services
{
    // Service responsible for processing account transfers and fraud checks.
    public class TransferService
    {
        private readonly BankingContext _context;

        public TransferService(BankingContext context)
        {
            _context = context;
        }

        // Executes a transfer request asynchronously and returns the transfer result.
        public async Task<TransferResult> ProcessTransferAsync(TransferRequest request)
        {
            var errors = new List<string>();

            if (request == null)
            {
                return TransferResult.Failure(new[] { "Transfer request is required." });
            }

            var validationResults = new List<ValidationResult>();
            var validationContext = new ValidationContext(request);
            if (!Validator.TryValidateObject(request, validationContext, validationResults, validateAllProperties: true))
            {
                errors.AddRange(validationResults.Select(r => r.ErrorMessage ?? "Invalid transfer request."));
                return TransferResult.Failure(errors);
            }

            if (request.Amount <= 0)
            {
                errors.Add("Transfer amount must be greater than 0.");
            }

            if (string.IsNullOrWhiteSpace(request.ToAccountNumber))
            {
                errors.Add("Destination account number is required.");
            }

            if (errors.Any())
            {
                return TransferResult.Failure(errors);
            }

            try
            {
                var fromAccount = await _context.Accounts
                    .SingleOrDefaultAsync(a => a.AccountId == request.FromAccountId)
                    .ConfigureAwait(false);

                if (fromAccount == null)
                {
                    return TransferResult.Failure(new[] { "Source account does not exist." });
                }

                var toAccount = await _context.Accounts
                    .SingleOrDefaultAsync(a => a.AccountNumber == request.ToAccountNumber)
                    .ConfigureAwait(false);

                if (toAccount == null)
                {
                    return TransferResult.Failure(new[] { "Destination account does not exist." });
                }

                if (fromAccount.Balance < request.Amount)
                {
                    return TransferResult.Failure(new[] { "Insufficient funds for this transfer." });
                }

                var since = DateTime.UtcNow.AddHours(-24);
                // ===== SCENARIO 2: EF CORE OPTIMIZATION =====
                // PROBLEM: Initial Copilot suggestion loads all transactions, then counts
                // SOLUTION: Filter at database level FIRST, then count
                // This uses SQL Server indexes for (AccountId, CreatedAt, Amount)
                // Result: Millions of transactions filtered in SQL, not in C# memory
                var highValueTransferCount = await _context.Transactions
                    .AsNoTracking()
                    .Where(t => t.AccountId == fromAccount.AccountId && t.TransactionType == "Transfer" && t.CreatedAt >= since && Math.Abs(t.Amount) > 10000m)
                    .CountAsync()
                    .ConfigureAwait(false);

                // SCENARIO 2: Fraud Detection Business Logic
                // Flag if >3 high-value transfers (>$10,000) in 24 hours
                // Real-world: This would integrate with dedicated fraud service
                // Current: Demonstrates pattern for Copilot-assisted detection
                var isFraudDetected = highValueTransferCount > 3;

                fromAccount.Balance -= request.Amount;
                toAccount.Balance += request.Amount;

                var debitTransaction = new Transaction
                {
                    AccountId = fromAccount.AccountId,
                    Amount = -request.Amount,
                    TransactionType = "Transfer",
                    CreatedAt = DateTime.UtcNow,
                    IsFraudDetected = isFraudDetected,
                    Description = $"Transfer to {request.ToAccountNumber}"
                };

                var creditTransaction = new Transaction
                {
                    AccountId = toAccount.AccountId,
                    Amount = request.Amount,
                    TransactionType = "Transfer",
                    CreatedAt = DateTime.UtcNow,
                    IsFraudDetected = false,
                    Description = $"Transfer from account {fromAccount.AccountNumber ?? request.FromAccountId.ToString()}"
                };

                _context.Transactions.AddRange(debitTransaction, creditTransaction);

                await _context.SaveChangesAsync().ConfigureAwait(false);

                return TransferResult.SuccessResult(debitTransaction.TransactionId, isFraudDetected);
            }
            catch (DbUpdateException dbEx)
            {
                return TransferResult.Failure(new[] { $"Database update failed: {dbEx.Message}" });
            }
            catch (Exception ex)
            {
                return TransferResult.Failure(new[] { $"An unexpected error occurred: {ex.Message}" });
            }
        }
    }
}

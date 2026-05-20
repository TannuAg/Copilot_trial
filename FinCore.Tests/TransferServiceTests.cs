using FinCore.Services;
using FinCore.Services.Data;
using FinCore.Services.Models;
using FinCore.Services.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace FinCore.Tests
{
    // Comprehensive unit tests for the TransferService class using in-memory database.
    public class TransferServiceTests : IDisposable
    {
        private readonly BankingContext _context;
        private readonly TransferService _transferService;

        public TransferServiceTests()
        {
            var options = new DbContextOptionsBuilder<BankingContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            _context = new BankingContext(options);
            _transferService = new TransferService(_context);
        }

        // Test 1: Valid transfer should succeed with correct balance updates.
        [Fact]
        public async Task ValidTransfer_ShouldSucceed()
        {
            // Arrange
            var fromAccount = new Account
            {
                AccountId = 1,
                AccountNumber = "ACC001",
                Balance = 5000m,
                CreatedAt = DateTime.UtcNow
            };

            var toAccount = new Account
            {
                AccountId = 2,
                AccountNumber = "ACC002",
                Balance = 2000m,
                CreatedAt = DateTime.UtcNow
            };

            _context.Accounts.AddRange(fromAccount, toAccount);
            await _context.SaveChangesAsync();

            var request = new TransferRequest
            {
                FromAccountId = 1,
                ToAccountNumber = "ACC002",
                Amount = 1000m
            };

            // Act
            var result = await _transferService.ProcessTransferAsync(request);

            // Assert
            Assert.True(result.Success);
            Assert.NotNull(result.TransactionId);
            Assert.False(result.IsFraudDetected);
            Assert.Empty(result.Errors);

            // Verify database state
            var updatedFromAccount = await _context.Accounts.FindAsync(1);
            var updatedToAccount = await _context.Accounts.FindAsync(2);

            Assert.Equal(4000m, updatedFromAccount?.Balance);
            Assert.Equal(3000m, updatedToAccount?.Balance);

            var transactions = await _context.Transactions.ToListAsync();
            Assert.Equal(2, transactions.Count);
        }

        // Test 2: Insufficient balance should fail and not create transaction.
        [Fact]
        public async Task InsufficientBalance_ShouldFail()
        {
            // Arrange
            var fromAccount = new Account
            {
                AccountId = 1,
                AccountNumber = "ACC001",
                Balance = 500m,
                CreatedAt = DateTime.UtcNow
            };

            var toAccount = new Account
            {
                AccountId = 2,
                AccountNumber = "ACC002",
                Balance = 2000m,
                CreatedAt = DateTime.UtcNow
            };

            _context.Accounts.AddRange(fromAccount, toAccount);
            await _context.SaveChangesAsync();

            var request = new TransferRequest
            {
                FromAccountId = 1,
                ToAccountNumber = "ACC002",
                Amount = 1000m
            };

            // Act
            var result = await _transferService.ProcessTransferAsync(request);

            // Assert
            Assert.False(result.Success);
            Assert.Contains("Insufficient funds", result.Errors.First());
            Assert.Null(result.TransactionId);

            // Verify database state unchanged
            var account = await _context.Accounts.FindAsync(1);
            Assert.Equal(500m, account?.Balance);

            var transactions = await _context.Transactions.ToListAsync();
            Assert.Empty(transactions);
        }

        // Test 3: Multiple large transfers within 24 hours should trigger fraud detection.
        [Fact]
        public async Task FraudDetected_ShouldFlag()
        {
            // Arrange
            var fromAccount = new Account
            {
                AccountId = 1,
                AccountNumber = "ACC001",
                Balance = 150000m,
                CreatedAt = DateTime.UtcNow
            };

            var toAccount = new Account
            {
                AccountId = 2,
                AccountNumber = "ACC002",
                Balance = 2000m,
                CreatedAt = DateTime.UtcNow
            };

            _context.Accounts.AddRange(fromAccount, toAccount);

            // Seed 4 large transfers in the last 24 hours
            var now = DateTime.UtcNow;
            for (int i = 0; i < 4; i++)
            {
                _context.Transactions.Add(new Transaction
                {
                    AccountId = 1,
                    Amount = -15000m,
                    TransactionType = "Transfer",
                    CreatedAt = now.AddHours(-i),
                    IsFraudDetected = false,
                    Description = $"Previous transfer {i}"
                });
            }

            await _context.SaveChangesAsync();

            var request = new TransferRequest
            {
                FromAccountId = 1,
                ToAccountNumber = "ACC002",
                Amount = 12000m
            };

            // Act
            var result = await _transferService.ProcessTransferAsync(request);

            // Assert
            Assert.True(result.Success);
            Assert.True(result.IsFraudDetected);
            Assert.Empty(result.Errors);

            var createdTransaction = await _context.Transactions
                .FirstOrDefaultAsync(t => t.Amount == -12000m);
            Assert.NotNull(createdTransaction);
            Assert.True(createdTransaction.IsFraudDetected);
        }

        // Test 4: Invalid amount (zero or negative) should fail.
        [Fact]
        public async Task InvalidAmount_ShouldFail()
        {
            // Arrange
            var account = new Account
            {
                AccountId = 1,
                AccountNumber = "ACC001",
                Balance = 5000m,
                CreatedAt = DateTime.UtcNow
            };

            _context.Accounts.Add(account);
            await _context.SaveChangesAsync();

            var request = new TransferRequest
            {
                FromAccountId = 1,
                ToAccountNumber = "ACC002",
                Amount = -500m
            };

            // Act
            var result = await _transferService.ProcessTransferAsync(request);

            // Assert
            Assert.False(result.Success);
            Assert.True(result.Errors.Any(e => e.Contains("greater than")));
            Assert.Null(result.TransactionId);

            var transactions = await _context.Transactions.ToListAsync();
            Assert.Empty(transactions);
        }

        // Test 5: Non-existent source account should fail.
        [Fact]
        public async Task SourceAccountNotFound_ShouldFail()
        {
            // Arrange
            var toAccount = new Account
            {
                AccountId = 2,
                AccountNumber = "ACC002",
                Balance = 2000m,
                CreatedAt = DateTime.UtcNow
            };

            _context.Accounts.Add(toAccount);
            await _context.SaveChangesAsync();

            var request = new TransferRequest
            {
                FromAccountId = 999,
                ToAccountNumber = "ACC002",
                Amount = 1000m
            };

            // Act
            var result = await _transferService.ProcessTransferAsync(request);

            // Assert
            Assert.False(result.Success);
            Assert.Contains("Source account does not exist", result.Errors.First());
            Assert.Null(result.TransactionId);

            var transactions = await _context.Transactions.ToListAsync();
            Assert.Empty(transactions);
        }

        // Test 6: Non-existent destination account should fail.
        [Fact]
        public async Task DestinationAccountNotFound_ShouldFail()
        {
            // Arrange
            var fromAccount = new Account
            {
                AccountId = 1,
                AccountNumber = "ACC001",
                Balance = 5000m,
                CreatedAt = DateTime.UtcNow
            };

            _context.Accounts.Add(fromAccount);
            await _context.SaveChangesAsync();

            var request = new TransferRequest
            {
                FromAccountId = 1,
                ToAccountNumber = "NONEXISTENT",
                Amount = 1000m
            };

            // Act
            var result = await _transferService.ProcessTransferAsync(request);

            // Assert
            Assert.False(result.Success);
            Assert.Contains("Destination account does not exist", result.Errors.First());
            Assert.Null(result.TransactionId);

            var transactions = await _context.Transactions.ToListAsync();
            Assert.Empty(transactions);
        }

        // Test 7: Null request should fail.
        [Fact]
        public async Task NullRequest_ShouldFail()
        {
            // Act
            var result = await _transferService.ProcessTransferAsync(null!);

            // Assert
            Assert.False(result.Success);
            Assert.Contains("Transfer request is required", result.Errors.First());
            Assert.Null(result.TransactionId);

            var transactions = await _context.Transactions.ToListAsync();
            Assert.Empty(transactions);
        }

        // Cleanup: Dispose context after each test.
        public void Dispose()
        {
            _context?.Dispose();
        }
    }
}

using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinCore.Services
{
    // Represents a banking transaction record for an account.
    public class Transaction
    {
        [Key]
        public int TransactionId { get; set; }

        [Required]
        public int AccountId { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        [Required]
        [StringLength(50)]
        public string TransactionType { get; set; } = null!;

        [Required]
        public DateTime CreatedAt { get; set; }

        public bool IsFraudDetected { get; set; }

        [StringLength(500)]
        public string? Description { get; set; }

        public Account Account { get; set; } = null!;
    }
}

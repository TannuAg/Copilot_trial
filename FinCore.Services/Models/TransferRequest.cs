using System.ComponentModel.DataAnnotations;

namespace FinCore.Services.Models
{
    // Request DTO used to submit a transfer between bank accounts.
    public class TransferRequest
    {
        [Required]
        public int FromAccountId { get; set; }

        [Required]
        [StringLength(20)]
        public string ToAccountNumber { get; set; } = null!;

        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Transfer amount must be greater than 0.")]
        public decimal Amount { get; set; }
    }
}

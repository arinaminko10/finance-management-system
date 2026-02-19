using System.ComponentModel.DataAnnotations;

namespace FinanceApp.API.DTOs
{
    public class TransactionCreateDto
    {
        [Required]
        [Range(0.01, double.MaxValue)]
        public decimal Amount { get; set; }
        
        [Required]
        public DateTime Date { get; set; } = DateTime.UtcNow;
        
        [MaxLength(500)]
        public string? Description { get; set; }
        
        [Required]
        public bool IsExpense { get; set; } = true;
        
        public bool IsTransfer { get; set; } = false;
        
        [Required]
        public int AccountId { get; set; }
        
        public int? TargetAccountId { get; set; }
        
        public int? CategoryId { get; set; }
        
        public int? UserId { get; set; }
        
        public bool IsRecurring { get; set; } = false;
        
        [MaxLength(50)]
        public string? RecurrencePeriod { get; set; }
        
        public DateTime? RecurrenceEndDate { get; set; }
    }

    public class TransactionResponseDto
    {
        public int Id { get; set; }
        public decimal Amount { get; set; }
        public DateTime Date { get; set; }
        public string? Description { get; set; }
        public bool IsExpense { get; set; }
        public bool IsTransfer { get; set; }
        public int AccountId { get; set; }
        public int? TargetAccountId { get; set; }
        public int? CategoryId { get; set; }
        public int UserId { get; set; }
        public bool IsRecurring { get; set; }
        public string? RecurrencePeriod { get; set; }
        public DateTime? RecurrenceEndDate { get; set; }
        public DateTime CreatedAt { get; set; }
        
        public string? AccountName { get; set; }
        public string? CategoryName { get; set; }
    }

    public class TransactionUpdateDto
    {
        [Required]
        [Range(0.01, double.MaxValue, ErrorMessage = "Сумма должна быть больше 0")]
        public decimal Amount { get; set; }

        [Required]
        public DateTime Date { get; set; } = DateTime.UtcNow;

        [StringLength(500)]
        public string? Description { get; set; }

        [Required]
        public bool IsExpense { get; set; }

        public bool IsTransfer { get; set; }

        [Required]
        public int AccountId { get; set; }

        public int? CategoryId { get; set; }
    }

    public class TransactionSummaryDto
    {
        public decimal TotalIncome { get; set; }
        public decimal TotalExpenses { get; set; }
        public decimal TotalTransfers { get; set; }
        public int TransactionCount { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}

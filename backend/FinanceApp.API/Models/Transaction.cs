using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinanceApp.API.Models
{
    public class Transaction : BaseEntity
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
        
        public int? CategoryId { get; set; }
        
        [Required]
        public int UserId { get; set; }
        
        public bool IsRecurring { get; set; } = false;
        
        [MaxLength(50)]
        public string? RecurrencePeriod { get; set; }
        
        public DateTime? RecurrenceEndDate { get; set; }
        
        // Навигационные свойства
        [ForeignKey("AccountId")]
        public virtual Account Account { get; set; } = null!;
        
        [ForeignKey("CategoryId")]
        public virtual Category? Category { get; set; }
        
        [ForeignKey("UserId")]
        public virtual User User { get; set; } = null!;
    }
}

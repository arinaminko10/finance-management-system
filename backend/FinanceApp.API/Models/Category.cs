using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinanceApp.API.Models
{
    public class Category : BaseEntity
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        
        public string? Description { get; set; }
        
        [MaxLength(50)]
        public string? Icon { get; set; }
        
        [MaxLength(7)]
        public string? Color { get; set; } = "#000000";
        
        [Required]
        public int UserId { get; set; }
        
        public int? ParentCategoryId { get; set; }
        
        public bool IsSystem { get; set; } = false;
        
        // Навигационные свойства
        [ForeignKey("UserId")]
        public virtual User User { get; set; } = null!;
        
        [ForeignKey("ParentCategoryId")]
        public virtual Category? ParentCategory { get; set; }
        
        // Коллекции
        public virtual ICollection<Category> SubCategories { get; set; } = new List<Category>();
        public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
        public virtual ICollection<Budget> Budgets { get; set; } = new List<Budget>();
    }
}
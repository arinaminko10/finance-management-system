using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FinanceApp.API.Models
{
    public enum UserRole
    {
        User,
        Admin,
        Manager
    }

    public class User : BaseEntity
    {
        [Required]
        [MaxLength(100)]
        public string FullName { get; set; } = string.Empty;
        
        [Required]
        [EmailAddress]
        [MaxLength(100)]
        public string Email { get; set; } = string.Empty;
        
        [Required]
        [MaxLength(255)]
        public string PasswordHash { get; set; } = string.Empty;
        
        [Required]
        [MaxLength(20)]
        public string Role { get; set; } = UserRole.User.ToString();
        
        public DateTime? LastLogin { get; set; }
        
        public DateTime? LastLogout { get; set; }
        
        [MaxLength(50)]
        public string? Currency { get; set; } = "RUB";
        
        public bool IsActive { get; set; } = true;

        // Навигационные свойства
        [InverseProperty("User")]
        public virtual ICollection<Account> Accounts { get; set; } = new List<Account>();
        
        [InverseProperty("User")]
        public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
        
        [InverseProperty("User")]
        public virtual ICollection<Category> Categories { get; set; } = new List<Category>();
        
        [InverseProperty("User")]
        public virtual ICollection<Budget> Budgets { get; set; } = new List<Budget>();
    }
}

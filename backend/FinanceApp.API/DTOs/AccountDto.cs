using System.ComponentModel.DataAnnotations;

namespace FinanceApp.API.DTOs
{
    public class AccountDto
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Название счета обязательно")]
        [StringLength(100, ErrorMessage = "Название не должно превышать 100 символов")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Тип счета обязателен")]
        [StringLength(50, ErrorMessage = "Тип не должен превышать 50 символов")]
        public string Type { get; set; } = "Checking";

        [Required(ErrorMessage = "Баланс обязателен")]
        [Range(0, double.MaxValue, ErrorMessage = "Баланс не может быть отрицательным")]
        public decimal Balance { get; set; }

        [Required(ErrorMessage = "Валюта обязательна")]
        [StringLength(10, ErrorMessage = "Валюта не должна превышать 10 символов")]
        public string Currency { get; set; } = "RUB";
        
        public string? Description { get; set; }
        
        public bool IsDefault { get; set; } = false;
        
        public bool IsActive { get; set; } = true;
    
        public int? UserId { get; set; }
        
        public string? UserName { get; set; }

        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }
}

using System.ComponentModel.DataAnnotations;

namespace FinanceApp.API.DTOs
{
    public class CategoryCreateDto
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [MaxLength(500)]
        public string? Description { get; set; }
        
        [MaxLength(50)]
        public string? Icon { get; set; }
        
        [MaxLength(7)]
        public string? Color { get; set; } = "#f06292";
        
        public int? ParentCategoryId { get; set; }
    
        public int? UserId { get; set; }
        public bool IsSystem { get; set; } = false;
    }

    public class CategoryUpdateDto
    {
        public int Id { get; set; }
        
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [MaxLength(500)]
        public string? Description { get; set; }
        
        [MaxLength(50)]
        public string? Icon { get; set; }
        
        [MaxLength(7)]
        public string? Color { get; set; } = "#f06292";
        
        public int? ParentCategoryId { get; set; }
        
        public int? UserId { get; set; }
        public bool IsSystem { get; set; }
    }

    public class CategoryResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Icon { get; set; }
        public string? Color { get; set; }
        public int? ParentCategoryId { get; set; }
        public int UserId { get; set; }
        public string? UserName { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsSystem { get; set; }
    }
}
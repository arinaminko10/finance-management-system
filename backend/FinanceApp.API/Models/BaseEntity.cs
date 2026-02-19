using System;
using System.ComponentModel.DataAnnotations;

namespace FinanceApp.API.Models
{
    public abstract class BaseEntity
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        public int CreatedBy { get; set; }
        
        [Required]
        public DateTime CreatedAt { get; set; }
        
        public int? UpdatedBy { get; set; }
        
        public DateTime? UpdatedAt { get; set; }

        public int? DeletedBy { get; set; }
        
        public DateTime? DeletedAt { get; set; }
    }
}

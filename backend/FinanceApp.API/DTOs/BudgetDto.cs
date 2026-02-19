using System.ComponentModel.DataAnnotations;

namespace FinanceApp.API.DTOs
{
    public class BudgetCreateDto
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [Required]
        [Range(0, double.MaxValue)]
        public decimal PlannedAmount { get; set; }
        
        [Required]
        public DateTime StartDate { get; set; }
        
        [Required]
        public DateTime EndDate { get; set; }
    
        public int? CategoryId { get; set; }

        public int? UserId { get; set; }
    }

    public class BudgetResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal PlannedAmount { get; set; }
        public decimal? ActualAmount { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int? CategoryId { get; set; }
        public int UserId { get; set; }
        public DateTime CreatedAt { get; set; }
        
        public string? CategoryName { get; set; }
        public string? UserName { get; set; }

        public decimal SpentAmount => ActualAmount ?? 0;
        public decimal RemainingAmount => PlannedAmount - SpentAmount;
        public double ProgressPercentage => PlannedAmount > 0 
            ? (double)(SpentAmount / PlannedAmount * 100) 
            : 0;
        public bool IsExceeded => SpentAmount > PlannedAmount;
        
        public bool IsActive 
        {
            get
            {
                var now = DateTime.UtcNow.Date;
                var start = StartDate.Date;
                var end = EndDate.Date;
                return now <= end;
            }
        }

        public decimal DailyBudget => GetDailyBudget();
        public int DaysRemaining => GetDaysRemaining();
        public int TotalDays => GetTotalDays();

        private decimal GetDailyBudget()
        {
            if (DaysRemaining <= 0) return 0;
            return Math.Max(0, RemainingAmount / DaysRemaining);
        }

        private int GetDaysRemaining()
        {
            var now = DateTime.UtcNow;
            if (now.Date > EndDate.Date) return 0;
            return Math.Max(1, (int)(EndDate.Date - now.Date).TotalDays);
        }

        private int GetTotalDays()
        {
            return Math.Max(1, (int)(EndDate.Date - StartDate.Date).TotalDays);
        }
    }

    public class BudgetUpdateDto
    {
        public int Id { get; set; }
        
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;
        
        [Required]
        [Range(0, double.MaxValue)]
        public decimal PlannedAmount { get; set; }
        
        [Required]
        public DateTime StartDate { get; set; }
        
        [Required]
        public DateTime EndDate { get; set; }
        
        public int? CategoryId { get; set; }
        
        public int? UserId { get; set; }
    }

    public class BudgetStatsDto
    {
        public int TotalBudgets { get; set; }
        public int ActiveBudgets { get; set; }
        public int CompletedBudgets { get; set; }
        public int ExceededBudgets { get; set; }
        public decimal TotalPlanned { get; set; }
        public decimal TotalSpent { get; set; }
        public decimal AverageUtilization { get; set; }
        public List<BudgetCategoryStatsDto> Categories { get; set; } = new();
        public List<BudgetUserStatsDto> Users { get; set; } = new();
    }

    public class BudgetCategoryStatsDto
    {
        public string Category { get; set; } = string.Empty;
        public int BudgetCount { get; set; }
        public decimal TotalPlanned { get; set; }
        public decimal TotalSpent { get; set; }
        public double Utilization => TotalPlanned > 0 ? (double)(TotalSpent / TotalPlanned * 100) : 0;
    }

    public class BudgetUserStatsDto
    {
        public string UserName { get; set; } = string.Empty;
        public int BudgetCount { get; set; }
        public decimal TotalPlanned { get; set; }
        public decimal TotalSpent { get; set; }
        public double Utilization => TotalPlanned > 0 ? (double)(TotalSpent / TotalPlanned * 100) : 0;
    }
}
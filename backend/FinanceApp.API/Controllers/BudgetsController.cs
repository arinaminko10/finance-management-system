using FinanceApp.API.Data;
using FinanceApp.API.DTOs;
using FinanceApp.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FinanceApp.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class BudgetsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public BudgetsController(AppDbContext context)
        {
            _context = context;
        }

        private int GetUserId()
        {
            var userIdClaim = User.FindFirst("userId")?.Value ?? User.FindFirst("id")?.Value;
            return int.Parse(userIdClaim ?? "0");
        }

        private string GetUserRole()
        {
            return User.FindFirst(ClaimTypes.Role)?.Value ?? "User";
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<BudgetResponseDto>>> GetBudgets()
        {
            var userId = GetUserId();
            var userRole = GetUserRole();
            
            IQueryable<Budget> query = _context.Budgets
                .Include(b => b.Category)
                .Include(b => b.User)
                .Where(b => b.DeletedAt == null);

            if (userRole != "Admin" && userRole != "Manager")
            {
                query = query.Where(b => b.UserId == userId);
            }

            var budgets = await query
                .Select(b => new BudgetResponseDto
                {
                    Id = b.Id,
                    Name = b.Name,
                    PlannedAmount = b.PlannedAmount,
                    ActualAmount = b.ActualAmount,
                    StartDate = b.StartDate,
                    EndDate = b.EndDate,
                    CategoryId = b.CategoryId,
                    UserId = b.UserId,
                    UserName = b.User.FullName ?? b.User.Email,
                    CreatedAt = b.CreatedAt,
                    CategoryName = b.Category != null ? b.Category.Name : "Без категории"
                })
                .ToListAsync();

            return Ok(budgets);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<BudgetResponseDto>> GetBudget(int id)
        {
            var userId = GetUserId();
            var userRole = GetUserRole();
            
            IQueryable<Budget> query = _context.Budgets
                .Include(b => b.Category)
                .Include(b => b.User)
                .Where(b => b.Id == id && b.DeletedAt == null);

            if (userRole != "Admin" && userRole != "Manager")
            {
                query = query.Where(b => b.UserId == userId);
            }

            var budget = await query.FirstOrDefaultAsync();

            if (budget == null)
            {
                return NotFound(new { message = "Бюджет не найден" });
            }

            var budgetDto = new BudgetResponseDto
            {
                Id = budget.Id,
                Name = budget.Name,
                PlannedAmount = budget.PlannedAmount,
                ActualAmount = budget.ActualAmount,
                StartDate = budget.StartDate,
                EndDate = budget.EndDate,
                CategoryId = budget.CategoryId,
                UserId = budget.UserId,
                UserName = budget.User.FullName ?? budget.User.Email,
                CreatedAt = budget.CreatedAt,
                CategoryName = budget.Category != null ? budget.Category.Name : "Без категории"
            };

            return Ok(budgetDto);
        }

        [HttpPost]
        public async Task<ActionResult<BudgetResponseDto>> CreateBudget(BudgetCreateDto dto)
        {
            var userId = GetUserId();
            var userRole = GetUserRole();
            
            int targetUserId = userId;
            
            if (userRole == "Admin" && dto.UserId.HasValue && dto.UserId.Value > 0)
            {
                targetUserId = dto.UserId.Value;
            }
            else if (userRole == "Manager")
            {
                if (dto.UserId.HasValue && dto.UserId.Value != userId)
                {
                    return BadRequest(new { message = "Менеджер может создавать бюджеты только для себя" });
                }
                targetUserId = userId;
            }
            else if (dto.UserId.HasValue && dto.UserId.Value != userId && userRole != "Admin")
            {
                return BadRequest(new { message = "Вы можете создавать бюджеты только для себя" });
            }

            if (dto.CategoryId.HasValue)
            {
                var category = await _context.Categories
                    .FirstOrDefaultAsync(c => c.Id == dto.CategoryId.Value && 
                        (c.UserId == targetUserId || c.IsSystem));

                if (category == null)
                {
                    return BadRequest("Выбранная категория не существует");
                }
            }

            if (dto.EndDate <= dto.StartDate)
            {
                return BadRequest("Дата окончания должна быть больше даты начала");
            }

            var budget = new Budget
            {
                Name = dto.Name,
                PlannedAmount = dto.PlannedAmount,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                CategoryId = dto.CategoryId,
                UserId = targetUserId,
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Budgets.Add(budget);
            await _context.SaveChangesAsync();

            await UpdateBudgetActualAmount(budget);

            var response = new BudgetResponseDto
            {
                Id = budget.Id,
                Name = budget.Name,
                PlannedAmount = budget.PlannedAmount,
                ActualAmount = budget.ActualAmount,
                StartDate = budget.StartDate,
                EndDate = budget.EndDate,
                CategoryId = budget.CategoryId,
                UserId = budget.UserId,
                CreatedAt = budget.CreatedAt
            };

            return CreatedAtAction(nameof(GetBudget), new { id = budget.Id }, response);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateBudget(int id, BudgetUpdateDto dto)
        {
            if (id != dto.Id)
            {
                return BadRequest(new { message = "ID не совпадает" });
            }

            var userId = GetUserId();
            var userRole = GetUserRole();
            
            IQueryable<Budget> query = _context.Budgets
                .Where(b => b.Id == id && b.DeletedAt == null);

            if (userRole != "Admin")
            {
                query = query.Where(b => b.UserId == userId);
            }

            var budget = await query.FirstOrDefaultAsync();

            if (budget == null)
            {
                return NotFound(new { message = "Бюджет не найден" });
            }

            int targetUserId = budget.UserId;
            if (userRole == "Admin" && dto.UserId.HasValue)
            {
                targetUserId = dto.UserId.Value;
            }

            if (dto.CategoryId.HasValue)
            {
                var category = await _context.Categories
                    .FirstOrDefaultAsync(c => c.Id == dto.CategoryId.Value && 
                        (c.UserId == targetUserId || c.IsSystem));

                if (category == null)
                {
                    return BadRequest("Выбранная категория не существует");
                }
            }

            if (dto.EndDate <= dto.StartDate)
            {
                return BadRequest("Дата окончания должна быть больше даты начала");
            }

            var oldCategoryId = budget.CategoryId;
            var oldStartDate = budget.StartDate;
            var oldEndDate = budget.EndDate;
            var oldUserId = budget.UserId;

            budget.Name = dto.Name;
            budget.PlannedAmount = dto.PlannedAmount;
            budget.StartDate = dto.StartDate;
            budget.EndDate = dto.EndDate;
            budget.CategoryId = dto.CategoryId;
            budget.UpdatedAt = DateTime.UtcNow;
            budget.UpdatedBy = userId;

            if (userRole == "Admin" && dto.UserId.HasValue)
            {
                budget.UserId = dto.UserId.Value;
            }

            if (oldCategoryId != budget.CategoryId || 
                oldStartDate != budget.StartDate || 
                oldEndDate != budget.EndDate || 
                oldUserId != budget.UserId)
            {
                await UpdateBudgetActualAmount(budget);
            }

            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBudget(int id)
        {
            var userId = GetUserId();
            var userRole = GetUserRole();
            
            IQueryable<Budget> query = _context.Budgets.Where(b => b.Id == id);

            if (userRole != "Admin")
            {
                query = query.Where(b => b.UserId == userId);
            }

            var budget = await query.FirstOrDefaultAsync();

            if (budget == null)
            {
                return NotFound(new { message = "Бюджет не найден" });
            }

            if (budget.DeletedAt != null)
            {
                return BadRequest(new { message = "Бюджет уже удален" });
            }

            budget.DeletedAt = DateTime.UtcNow;
            budget.DeletedBy = userId;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Бюджет успешно удален" });
        }

        [HttpGet("current")]
        public async Task<ActionResult<IEnumerable<BudgetResponseDto>>> GetCurrentBudgets()
        {
            var userId = GetUserId();
            var userRole = GetUserRole();
            
            var currentDate = DateTime.UtcNow;

            IQueryable<Budget> query = _context.Budgets
                .Include(b => b.Category)
                .Include(b => b.User)
                .Where(b => b.DeletedAt == null &&
                           b.StartDate <= currentDate && 
                           b.EndDate >= currentDate);

            if (userRole != "Admin" && userRole != "Manager")
            {
                query = query.Where(b => b.UserId == userId);
            }

            var budgets = await query
                .Select(b => new BudgetResponseDto
                {
                    Id = b.Id,
                    Name = b.Name,
                    PlannedAmount = b.PlannedAmount,
                    ActualAmount = b.ActualAmount,
                    StartDate = b.StartDate,
                    EndDate = b.EndDate,
                    CategoryId = b.CategoryId,
                    UserId = b.UserId,
                    UserName = b.User.FullName ?? b.User.Email,
                    CreatedAt = b.CreatedAt,
                    CategoryName = b.Category != null ? b.Category.Name : "Без категории"
                })
                .ToListAsync();

            return Ok(budgets);
        }

        [HttpGet("stats")]
        public async Task<ActionResult<BudgetStatsDto>> GetBudgetStats()
        {
            var userId = GetUserId();
            var userRole = GetUserRole();
            
            var currentDate = DateTime.UtcNow;

            IQueryable<Budget> query = _context.Budgets
                .Include(b => b.Category)
                .Include(b => b.User)
                .Where(b => b.DeletedAt == null);

            if (userRole != "Admin" && userRole != "Manager")
            {
                query = query.Where(b => b.UserId == userId);
            }

            var budgets = await query.ToListAsync();

            var currentBudgets = budgets
                .Where(b => b.StartDate <= currentDate && b.EndDate >= currentDate)
                .ToList();

            var completedBudgets = budgets
                .Where(b => b.EndDate < currentDate)
                .ToList();

            var exceededBudgets = budgets
                .Where(b => b.ActualAmount > b.PlannedAmount)
                .ToList();

            var totalSpent = budgets.Sum(b => b.ActualAmount ?? 0);
            var totalPlanned = budgets.Sum(b => b.PlannedAmount);
            var avgUtilization = totalPlanned > 0 ? totalSpent / totalPlanned * 100 : 0;

            var stats = new BudgetStatsDto
            {
                TotalBudgets = budgets.Count,
                ActiveBudgets = currentBudgets.Count,
                CompletedBudgets = completedBudgets.Count,
                ExceededBudgets = exceededBudgets.Count,
                TotalPlanned = totalPlanned,
                TotalSpent = totalSpent,
                AverageUtilization = avgUtilization,
                Categories = budgets
                    .GroupBy(b => b.Category != null ? b.Category.Name : "Без категории")
                    .Select(g => new BudgetCategoryStatsDto
                    {
                        Category = g.Key,
                        BudgetCount = g.Count(),
                        TotalPlanned = g.Sum(b => b.PlannedAmount),
                        TotalSpent = g.Sum(b => b.ActualAmount ?? 0)
                    })
                    .ToList(),
                Users = budgets
                    .GroupBy(b => b.User.FullName ?? b.User.Email)
                    .Select(g => new BudgetUserStatsDto
                    {
                        UserName = g.Key,
                        BudgetCount = g.Count(),
                        TotalPlanned = g.Sum(b => b.PlannedAmount),
                        TotalSpent = g.Sum(b => b.ActualAmount ?? 0)
                    })
                    .ToList()
            };

            return Ok(stats);
        }

        [HttpGet("by-user/{userId}")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<IEnumerable<BudgetResponseDto>>> GetBudgetsByUser(int userId)
        {
            var budgets = await _context.Budgets
                .Include(b => b.Category)
                .Include(b => b.User)
                .Where(b => b.UserId == userId && b.DeletedAt == null)
                .Select(b => new BudgetResponseDto
                {
                    Id = b.Id,
                    Name = b.Name,
                    PlannedAmount = b.PlannedAmount,
                    ActualAmount = b.ActualAmount,
                    StartDate = b.StartDate,
                    EndDate = b.EndDate,
                    CategoryId = b.CategoryId,
                    UserId = b.UserId,
                    UserName = b.User.FullName ?? b.User.Email,
                    CreatedAt = b.CreatedAt,
                    CategoryName = b.Category != null ? b.Category.Name : "Без категории"
                })
                .ToListAsync();

            return Ok(budgets);
        }

        [HttpPost("recalculate")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> RecalculateAllBudgets()
        {
            var budgets = await _context.Budgets
                .Where(b => b.DeletedAt == null)
                .ToListAsync();

            foreach (var budget in budgets)
            {
                await UpdateBudgetActualAmount(budget);
            }

            await _context.SaveChangesAsync();

            return Ok(new { 
                message = "Все бюджеты пересчитаны", 
                count = budgets.Count 
            });
        }

        [HttpPost("recalculate/{id}")]
        public async Task<IActionResult> RecalculateBudgetById(int id)
        {
            var userId = GetUserId();
            var userRole = GetUserRole();
            
            IQueryable<Budget> query = _context.Budgets.Where(b => b.Id == id && b.DeletedAt == null);

            if (userRole != "Admin" && userRole != "Manager")
            {
                query = query.Where(b => b.UserId == userId);
            }

            var budget = await query.FirstOrDefaultAsync();

            if (budget == null)
            {
                return NotFound(new { message = "Бюджет не найден" });
            }

            await UpdateBudgetActualAmount(budget);
            await _context.SaveChangesAsync();

            return Ok(new { 
                message = "Бюджет пересчитан", 
                newActualAmount = budget.ActualAmount 
            });
        }

        private async Task UpdateBudgetActualAmount(Budget budget)
        {
            decimal transactionSpentAmount;
            
            if (budget.CategoryId.HasValue)
            {
                transactionSpentAmount = await _context.Transactions
                    .Where(t => t.UserId == budget.UserId &&
                               t.CategoryId == budget.CategoryId.Value &&
                               t.IsExpense &&
                               !t.IsTransfer &&
                               t.DeletedAt == null &&
                               t.Date >= budget.StartDate &&
                               t.Date <= budget.EndDate)
                    .SumAsync(t => (decimal?)t.Amount) ?? 0;
            }
            else
            {
                transactionSpentAmount = await _context.Transactions
                    .Where(t => t.UserId == budget.UserId &&
                               t.IsExpense &&
                               !t.IsTransfer &&
                               t.DeletedAt == null &&
                               t.Date >= budget.StartDate &&
                               t.Date <= budget.EndDate)
                    .SumAsync(t => (decimal?)t.Amount) ?? 0;
            }

            budget.ActualAmount = transactionSpentAmount;
        }
    }
}

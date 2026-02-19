using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using FinanceApp.API.Data;
using FinanceApp.API.Models;
using System.Security.Claims;

namespace FinanceApp.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReportsController(AppDbContext context)
        {
            _context = context;
        }

        private int GetUserId()
        {
            var userIdClaim = User.FindFirst("userId")?.Value
                ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (int.TryParse(userIdClaim, out int userId))
            {
                return userId;
            }

            return 0;
        }

        private string GetUserRole()
        {
            return User.FindFirst(ClaimTypes.Role)?.Value ?? "User";
        }

        [HttpGet("summary")]
        public async Task<ActionResult> GetSummary(
            [FromQuery] DateTime? startDate, 
            [FromQuery] DateTime? endDate,
            [FromQuery] int? userId = null)
        {
            var currentUserId = GetUserId();
            var userRole = GetUserRole();

            int targetUserId = currentUserId;
        
            if ((userRole == "Admin" || userRole == "Manager") && userId.HasValue)
            {
                targetUserId = userId.Value;
            }
            else if (userId.HasValue && userId.Value != currentUserId)
            {
                return Forbid();
            }

            var periodEnd = endDate ?? DateTime.UtcNow;
            var periodStart = startDate ?? new DateTime(periodEnd.Year, periodEnd.Month, 1);

            var transactions = await _context.Transactions
                .Include(t => t.Category)
                .Include(t => t.User)
                .Where(t => t.UserId == targetUserId &&
                           t.Date >= periodStart &&
                           t.Date <= periodEnd &&
                           t.DeletedAt == null)
                .ToListAsync();

            var totalIncome = transactions
                .Where(t => !t.IsExpense)
                .Sum(t => t.Amount);

            var totalExpense = transactions
                .Where(t => t.IsExpense)
                .Sum(t => t.Amount);

            var balance = totalIncome - totalExpense;

            var previousPeriodStart = periodStart.AddMonths(-1);
            var previousPeriodEnd = periodStart.AddDays(-1);

            var previousTransactions = await _context.Transactions
                .Where(t => t.UserId == targetUserId &&
                           t.Date >= previousPeriodStart &&
                           t.Date <= previousPeriodEnd &&
                           t.DeletedAt == null)
                .ToListAsync();

            var previousIncome = previousTransactions
                .Where(t => !t.IsExpense)
                .Sum(t => t.Amount);

            var previousExpense = previousTransactions
                .Where(t => t.IsExpense)
                .Sum(t => t.Amount);

            var incomeChange = previousIncome > 0
                ? Math.Round(((totalIncome - previousIncome) / previousIncome) * 100, 1)
                : (totalIncome > 0 ? 100 : 0);

            var expenseChange = previousExpense > 0
                ? Math.Round(((totalExpense - previousExpense) / previousExpense) * 100, 1)
                : (totalExpense > 0 ? 100 : 0);

            var user = await _context.Users.FindAsync(targetUserId);

            return Ok(new
            {
                user = user != null ? new
                {
                    id = user.Id,
                    fullName = user.FullName,
                    email = user.Email
                } : null,
                period = new
                {
                    start = periodStart,
                    end = periodEnd
                },
                totals = new
                {
                    income = totalIncome,
                    expense = totalExpense,
                    balance = balance
                },
                changes = new
                {
                    income = incomeChange,
                    expense = expenseChange
                }
            });
        }

        [HttpGet("monthly")]
        public async Task<ActionResult> GetMonthlyTrend(
            [FromQuery] int months = 6,
            [FromQuery] int? userId = null)
        {
            var currentUserId = GetUserId();
            var userRole = GetUserRole();
            int targetUserId = currentUserId;

            if ((userRole == "Admin" || userRole == "Manager") && userId.HasValue)
            {
                targetUserId = userId.Value;
            }
            else if (userId.HasValue && userId.Value != currentUserId)
            {
                return Forbid();
            }

            var endDate = DateTime.UtcNow;
            var startDate = endDate.AddMonths(-months);

            var monthlyData = new List<dynamic>();

            for (int i = 0; i < months; i++)
            {
                var monthStart = startDate.AddMonths(i);
                var monthEnd = monthStart.AddMonths(1).AddDays(-1);

                var monthTransactions = await _context.Transactions
                    .Where(t => t.UserId == targetUserId &&
                               t.Date >= monthStart &&
                               t.Date <= monthEnd &&
                               t.DeletedAt == null)
                    .ToListAsync();

                var income = monthTransactions
                    .Where(t => !t.IsExpense)
                    .Sum(t => t.Amount);

                var expense = monthTransactions
                    .Where(t => t.IsExpense)
                    .Sum(t => t.Amount);

                var monthNames = new[] { "Янв", "Фев", "Мар", "Апр", "Май", "Июн", "Июл", "Авг", "Сен", "Окт", "Ноя", "Дек" };
                var monthShort = $"{monthNames[monthStart.Month - 1]} {monthStart.Year}";

                monthlyData.Add(new
                {
                    month = monthStart.ToString("MMMM yyyy"),
                    monthShort = monthShort,
                    income = income,
                    expense = expense,
                    balance = income - expense
                });
            }

            var user = await _context.Users.FindAsync(targetUserId);

            return Ok(new
            {
                user = user != null ? new
                {
                    id = user.Id,
                    fullName = user.FullName,
                    email = user.Email
                } : null,
                months = monthlyData
            });
        }

        [HttpGet("category-breakdown")]
        public async Task<ActionResult> GetCategoryBreakdown(
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate,
            [FromQuery] int limit = 8,
            [FromQuery] int? userId = null)
        {
            var currentUserId = GetUserId();
            var userRole = GetUserRole();
            int targetUserId = currentUserId;
        
            if ((userRole == "Admin" || userRole == "Manager") && userId.HasValue)
            {
                targetUserId = userId.Value;
            }
            else if (userId.HasValue && userId.Value != currentUserId)
            {
                return Forbid();
            }

            var periodEnd = endDate ?? DateTime.UtcNow;
            var periodStart = startDate ?? new DateTime(periodEnd.Year, periodEnd.Month, 1);

            var categories = await _context.Transactions
                .Include(t => t.Category)
                .Where(t => t.UserId == targetUserId &&
                           t.IsExpense &&
                           t.CategoryId.HasValue &&
                           t.Date >= periodStart &&
                           t.Date <= periodEnd &&
                           t.DeletedAt == null)
                .GroupBy(t => new { t.CategoryId, CategoryName = t.Category!.Name })
                .Select(g => new
                {
                    CategoryId = g.Key.CategoryId,
                    CategoryName = g.Key.CategoryName,
                    Amount = g.Sum(t => t.Amount),
                    TransactionCount = g.Count()
                })
                .OrderByDescending(x => x.Amount)
                .Take(limit)
                .ToListAsync();

            var totalExpense = categories.Sum(c => c.Amount);

            var result = categories.Select(c => new
            {
                c.CategoryId,
                c.CategoryName,
                c.Amount,
                c.TransactionCount,
                Percentage = totalExpense > 0 ? Math.Round((c.Amount / totalExpense) * 100, 1) : 0
            });

            var user = await _context.Users.FindAsync(targetUserId);

            return Ok(new
            {
                user = user != null ? new
                {
                    id = user.Id,
                    fullName = user.FullName,
                    email = user.Email
                } : null,
                period = new
                {
                    start = periodStart,
                    end = periodEnd
                },
                categories = result
            });
        }

        [HttpGet("top-transactions")]
        public async Task<ActionResult> GetTopTransactions(
            [FromQuery] int limit = 5,
            [FromQuery] string type = "expense",
            [FromQuery] int? userId = null)
        {
            var currentUserId = GetUserId();
            var userRole = GetUserRole();
            int targetUserId = currentUserId;
            
            if ((userRole == "Admin" || userRole == "Manager") && userId.HasValue)
            {
                targetUserId = userId.Value;
            }
            else if (userId.HasValue && userId.Value != currentUserId)
            {
                return Forbid();
            }

            IQueryable<Transaction> query = _context.Transactions
                .Include(t => t.Category)
                .Include(t => t.User)
                .Where(t => t.UserId == targetUserId && t.DeletedAt == null);

            if (type.ToLower() == "expense")
            {
                query = query.Where(t => t.IsExpense);
            }
            else if (type.ToLower() == "income")
            {
                query = query.Where(t => !t.IsExpense);
            }

            var transactions = await query
                .OrderByDescending(t => t.Amount)
                .Take(limit)
                .Select(t => new
                {
                    t.Id,
                    t.Date,
                    t.Amount,
                    t.Description,
                    t.IsExpense,
                    t.IsTransfer,
                    CategoryName = t.Category != null ? t.Category.Name : "Без категории",
                    UserName = t.User != null ? t.User.FullName : "Неизвестно"
                })
                .ToListAsync();

            var user = await _context.Users.FindAsync(targetUserId);

            return Ok(new
            {
                user = user != null ? new
                {
                    id = user.Id,
                    fullName = user.FullName,
                    email = user.Email
                } : null,
                transactions = transactions
            });
        }

        [HttpGet("users-summary")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult> GetUsersSummary(
            [FromQuery] DateTime? startDate,
            [FromQuery] DateTime? endDate)
        {
            var periodEnd = endDate ?? DateTime.UtcNow;
            var periodStart = startDate ?? new DateTime(periodEnd.Year, periodEnd.Month, 1);

            var users = await _context.Users
                .Where(u => u.IsActive && u.DeletedAt == null)
                .ToListAsync();

            var userSummaries = new List<dynamic>();

            foreach (var user in users)
            {
                var transactions = await _context.Transactions
                    .Where(t => t.UserId == user.Id &&
                               t.Date >= periodStart &&
                               t.Date <= periodEnd &&
                               t.DeletedAt == null)
                    .ToListAsync();

                var totalIncome = transactions
                    .Where(t => !t.IsExpense)
                    .Sum(t => t.Amount);

                var totalExpense = transactions
                    .Where(t => t.IsExpense)
                    .Sum(t => t.Amount);

                var balance = totalIncome - totalExpense;

                userSummaries.Add(new
                {
                    userId = user.Id,
                    fullName = user.FullName,
                    email = user.Email,
                    role = user.Role,
                    totals = new
                    {
                        income = totalIncome,
                        expense = totalExpense,
                        balance = balance
                    },
                    transactionCount = transactions.Count
                });
            }

            return Ok(new
            {
                period = new
                {
                    start = periodStart,
                    end = periodEnd
                },
                totalUsers = userSummaries.Count,
                users = userSummaries
            });
        }
    }
}

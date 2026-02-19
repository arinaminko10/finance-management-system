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
    public class AccountsController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ILogger<AccountsController> _logger;

        public AccountsController(AppDbContext context, ILogger<AccountsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<AccountDto>>> GetAccounts()
        {
            var userIdClaim = User.FindFirst("userId")?.Value ?? User.FindFirst("id")?.Value;
            var userId = int.Parse(userIdClaim ?? "0");
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value ?? "User";
            
            IQueryable<Account> query = _context.Accounts
                .Include(a => a.User)
                .Where(a => a.DeletedAt == null);

            if (userRole != "Admin" && userRole != "Manager")
            {
                query = query.Where(a => a.UserId == userId);
            }

            var accounts = await query
                .Select(a => new AccountDto
                {
                    Id = a.Id,
                    Name = a.Name,
                    Type = a.Type,
                    Balance = a.Balance,
                    Currency = a.Currency,
                    Description = a.Description,
                    IsDefault = a.IsDefault,
                    IsActive = a.IsActive,
                    UserId = a.UserId,
                    UserName = a.User.FullName ?? a.User.Email,
                    CreatedAt = a.CreatedAt,
                    UpdatedAt = a.UpdatedAt
                })
                .ToListAsync();

            return Ok(accounts);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<AccountDto>> GetAccount(int id)
        {
            var userIdClaim = User.FindFirst("userId")?.Value ?? User.FindFirst("id")?.Value;
            var userId = int.Parse(userIdClaim ?? "0");
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value ?? "User";
            
            IQueryable<Account> query = _context.Accounts
                .Include(a => a.User)
                .Where(a => a.Id == id && a.DeletedAt == null);

            if (userRole != "Admin" && userRole != "Manager")
            {
                query = query.Where(a => a.UserId == userId);
            }

            var account = await query
                .Select(a => new AccountDto
                {
                    Id = a.Id,
                    Name = a.Name,
                    Type = a.Type,
                    Balance = a.Balance,
                    Currency = a.Currency,
                    Description = a.Description,
                    IsDefault = a.IsDefault,
                    IsActive = a.IsActive,
                    UserId = a.UserId,
                    UserName = a.User.FullName ?? a.User.Email,
                    CreatedAt = a.CreatedAt,
                    UpdatedAt = a.UpdatedAt
                })
                .FirstOrDefaultAsync();

            if (account == null)
            {
                return NotFound(new { message = "Счет не найден" });
            }

            return Ok(account);
        }

        [HttpPost]
        public async Task<ActionResult<AccountDto>> CreateAccount(AccountDto accountDto)
        {
            var userIdClaim = User.FindFirst("userId")?.Value ?? User.FindFirst("id")?.Value;
            var userId = int.Parse(userIdClaim ?? "0");
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value ?? "User";
            
            int targetUserId = userId;
            
            if (userRole == "Admin" && accountDto.UserId.HasValue && accountDto.UserId.Value > 0)
            {
                targetUserId = accountDto.UserId.Value;
            }
            else if (userRole == "Manager")
            {
                if (accountDto.UserId.HasValue && accountDto.UserId.Value != userId)
                {
                    return BadRequest(new { message = "Менеджер может создавать счета только для себя" });
                }
                targetUserId = userId;
            }
            else if (accountDto.UserId.HasValue && accountDto.UserId.Value != userId && userRole != "Admin")
            {
                return BadRequest(new { message = "Вы можете создавать счета только для себя" });
            }

            var account = new Account
            {
                Name = accountDto.Name,
                Type = accountDto.Type ?? "Checking",
                Balance = accountDto.Balance,
                Currency = accountDto.Currency ?? "RUB",
                Description = accountDto.Description,
                IsDefault = accountDto.IsDefault,
                IsActive = accountDto.IsActive,
                UserId = targetUserId,
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Accounts.Add(account);
            await _context.SaveChangesAsync();

            accountDto.Id = account.Id;
            accountDto.CreatedAt = account.CreatedAt;
            accountDto.UserId = targetUserId;

            return CreatedAtAction(nameof(GetAccount), new { id = account.Id }, accountDto);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateAccount(int id, AccountDto accountDto)
        {
            if (id != accountDto.Id)
            {
                return BadRequest(new { message = "ID не совпадает" });
            }

            var userIdClaim = User.FindFirst("userId")?.Value ?? User.FindFirst("id")?.Value;
            var userId = int.Parse(userIdClaim ?? "0");
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value ?? "User";
            
            IQueryable<Account> query = _context.Accounts
                .Where(a => a.Id == id && a.DeletedAt == null);

            if (userRole != "Admin")
            {
                query = query.Where(a => a.UserId == userId);
            }

            var account = await query.FirstOrDefaultAsync();

            if (account == null)
            {
                return NotFound(new { message = "Счет не найден" });
            }

            if (userRole == "Admin" && accountDto.UserId.HasValue)
            {
                account.UserId = accountDto.UserId.Value;
            }

            account.Name = accountDto.Name;
            account.Type = accountDto.Type ?? "Checking";
            account.Balance = accountDto.Balance;
            account.Currency = accountDto.Currency ?? "RUB";
            account.Description = accountDto.Description;
            account.IsDefault = accountDto.IsDefault;
            account.IsActive = accountDto.IsActive;
            account.UpdatedAt = DateTime.UtcNow;
            account.UpdatedBy = userId;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteAccount(int id)
        {
            var userIdClaim = User.FindFirst("userId")?.Value ?? User.FindFirst("id")?.Value;
            var userId = int.Parse(userIdClaim ?? "0");
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value ?? "User";
            
            IQueryable<Account> query = _context.Accounts.Where(a => a.Id == id);

            if (userRole != "Admin")
            {
                query = query.Where(a => a.UserId == userId);
            }

            var account = await query.FirstOrDefaultAsync();

            if (account == null)
            {
                return NotFound(new { message = "Счет не найден" });
            }

            if (account.DeletedAt != null)
            {
                return BadRequest(new { message = "Счет уже удален" });
            }

            account.DeletedAt = DateTime.UtcNow;
            account.DeletedBy = userId;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Счет успешно удален" });
        }

        [HttpGet("total-balance")]
        public async Task<ActionResult<object>> GetTotalBalance()
        {
            var userIdClaim = User.FindFirst("userId")?.Value ?? User.FindFirst("id")?.Value;
            var userId = int.Parse(userIdClaim ?? "0");
            var userRole = User.FindFirst(ClaimTypes.Role)?.Value ?? "User";
            
            IQueryable<Account> query = _context.Accounts
                .Where(a => a.DeletedAt == null && a.IsActive);

            if (userRole != "Admin" && userRole != "Manager")
            {
                query = query.Where(a => a.UserId == userId);
            }

            var totalBalance = await query.SumAsync(a => a.Balance);
            var accountsCount = await query.CountAsync();

            return Ok(new
            {
                TotalBalance = totalBalance,
                AccountsCount = accountsCount,
                Currency = "RUB"
            });
        }

        [HttpGet("by-user/{userId}")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<IEnumerable<AccountDto>>> GetAccountsByUser(int userId)
        {
            var accounts = await _context.Accounts
                .Include(a => a.User)
                .Where(a => a.UserId == userId && a.DeletedAt == null)
                .Select(a => new AccountDto
                {
                    Id = a.Id,
                    Name = a.Name,
                    Type = a.Type,
                    Balance = a.Balance,
                    Currency = a.Currency,
                    Description = a.Description,
                    IsDefault = a.IsDefault,
                    IsActive = a.IsActive,
                    UserId = a.UserId,
                    UserName = a.User.FullName ?? a.User.Email,
                    CreatedAt = a.CreatedAt,
                    UpdatedAt = a.UpdatedAt
                })
                .ToListAsync();

            return Ok(accounts);
        }

        [HttpGet("stats")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<object>> GetAccountsStats()
        {
            var stats = await _context.Accounts
                .Include(a => a.User)
                .Where(a => a.DeletedAt == null)
                .GroupBy(a => a.Currency)
                .Select(g => new
                {
                    Currency = g.Key,
                    TotalBalance = g.Sum(a => a.Balance),
                    AccountCount = g.Count(),
                    Users = g.Select(a => a.UserId).Distinct().Count()
                })
                .ToListAsync();

            return Ok(new
            {
                TotalAccounts = await _context.Accounts.CountAsync(a => a.DeletedAt == null),
                ActiveAccounts = await _context.Accounts.CountAsync(a => a.DeletedAt == null && a.IsActive),
                InactiveAccounts = await _context.Accounts.CountAsync(a => a.DeletedAt == null && !a.IsActive),
                TotalUsers = await _context.Users.CountAsync(u => u.IsActive && u.DeletedAt == null),
                CurrencyStats = stats
            });
        }
    }
}

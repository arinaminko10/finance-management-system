using FinanceApp.API.Attributes;
using FinanceApp.API.Data;
using FinanceApp.API.DTOs;
using FinanceApp.API.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace FinanceApp.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [AuthorizeWithRole("Admin")]
    public class AdminController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("users")]
        public async Task<ActionResult<IEnumerable<SimpleUserDto>>> GetAllUsers()
        {
            var users = await _context.Users
                .OrderByDescending(u => u.CreatedAt)
                .Select(u => new SimpleUserDto
                {
                    Id = u.Id,
                    FullName = u.FullName ?? string.Empty,
                    Email = u.Email ?? string.Empty,
                    Role = u.Role ?? "User",
                    Currency = u.Currency ?? "RUB",
                    IsActive = u.IsActive,
                    CreatedAt = u.CreatedAt,
                    LastLogin = u.LastLogin
                })
                .ToListAsync();

            return Ok(users);
        }

        [HttpGet("users-simple")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<IEnumerable<UserSimpleDto>>> GetUsersSimple()
        {
            var users = await _context.Users
                .Where(u => u.IsActive && u.DeletedAt == null)
                .OrderBy(u => u.FullName ?? u.Email)
                .Select(u => new UserSimpleDto
                {
                    Id = u.Id,
                    FullName = string.IsNullOrWhiteSpace(u.FullName) ? u.Email : u.FullName,
                    Email = u.Email,
                    Role = u.Role
                })
                .ToListAsync();

            return Ok(users);
        }

        [HttpPut("users/{id}/role")]
        public async Task<IActionResult> UpdateUserRole(int id, [FromBody] UpdateUserRoleDto dto)
        {
            var user = await _context.Users.FindAsync(id);
            
            if (user == null)
            {
                return NotFound(new { message = "Пользователь не найден" });
            }

            var validRoles = new[] { "User", "Admin", "Manager" };
            if (!validRoles.Contains(dto.Role, StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest(new { message = "Неверная роль. Допустимые значения: User, Admin, Manager" });
            }

            var currentUserId = GetCurrentUserId();
            if (user.Id == currentUserId)
            {
                return BadRequest(new { message = "Нельзя изменить свою собственную роль" });
            }

            user.Role = dto.Role;
            user.UpdatedAt = DateTime.UtcNow;
            user.UpdatedBy = currentUserId;

            await _context.SaveChangesAsync();

            return Ok(new { 
                message = "Роль пользователя успешно обновлена", 
                newRole = user.Role 
            });
        }

        [HttpPut("users/{id}/status")]
        public async Task<IActionResult> UpdateUserStatus(int id, [FromBody] UpdateUserStatusDto dto)
        {
            var user = await _context.Users.FindAsync(id);
            
            if (user == null)
            {
                return NotFound(new { message = "Пользователь не найден" });
            }

            var currentUserId = GetCurrentUserId();
            if (user.Id == currentUserId)
            {
                return BadRequest(new { message = "Нельзя изменять статус своего аккаунта" });
            }

            user.IsActive = dto.IsActive;
            user.UpdatedAt = DateTime.UtcNow;
            user.UpdatedBy = currentUserId;

            await _context.SaveChangesAsync();

            return Ok(new { 
                message = $"Пользователь успешно {(dto.IsActive ? "активирован" : "деактивирован")}",
                isActive = user.IsActive 
            });
        }

        [HttpPost("users")]
        public async Task<IActionResult> CreateUser([FromBody] CreateUserByAdminDto dto)
        {
            if (dto == null)
            {
                return BadRequest(new { message = "Данные пользователя не могут быть пустыми" });
            }

            if (string.IsNullOrWhiteSpace(dto.Email))
            {
                return BadRequest(new { message = "Email обязателен" });
            }

            if (string.IsNullOrWhiteSpace(dto.Password))
            {
                return BadRequest(new { message = "Пароль обязателен" });
            }

            if (dto.Password.Length < 6)
            {
                return BadRequest(new { message = "Пароль должен быть не менее 6 символов" });
            }

            var existingUser = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == dto.Email);
            
            if (existingUser != null)
            {
                return BadRequest(new { message = "Пользователь с таким email уже существует" });
            }

            var validRoles = new[] { "User", "Admin", "Manager" };
            if (!validRoles.Contains(dto.Role, StringComparer.OrdinalIgnoreCase))
            {
                return BadRequest(new { message = "Неверная роль. Допустимые значения: User, Admin, Manager" });
            }

            var user = new User
            {
                FullName = dto.FullName.Trim(),
                Email = dto.Email.Trim(),
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Role = dto.Role,
                Currency = "RUB",
                IsActive = dto.IsActive,
                CreatedBy = GetCurrentUserId()
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            var userResponse = new
            {
                user.Id,
                user.FullName,
                user.Email,
                user.Role,
                user.IsActive,
                user.CreatedAt
            };

            return CreatedAtAction(nameof(GetAllUsers), new { id = user.Id }, userResponse);
        }

        [HttpPut("users/{id}/reset-password")]
        public async Task<IActionResult> ResetUserPassword(int id, [FromBody] ResetPasswordDto dto)
        {
            var user = await _context.Users.FindAsync(id);
            
            if (user == null)
            {
                return NotFound(new { message = "Пользователь не найден" });
            }

            var currentUserId = GetCurrentUserId();
            if (user.Id == currentUserId)
            {
                return BadRequest(new { message = "Нельзя сбрасывать пароль своего аккаунта" });
            }

            if (string.IsNullOrWhiteSpace(dto.NewPassword))
            {
                return BadRequest(new { message = "Новый пароль не может быть пустым" });
            }

            if (dto.NewPassword.Length < 6)
            {
                return BadRequest(new { message = "Пароль должен быть не менее 6 символов" });
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
            user.UpdatedAt = DateTime.UtcNow;
            user.UpdatedBy = currentUserId;

            await _context.SaveChangesAsync();

            return Ok(new { 
                message = "Пароль успешно сброшен"
            });
        }

        [HttpGet("stats")]
        public async Task<ActionResult<AdminStatsDto>> GetAdminStats()
        {
            var totalUsers = await _context.Users.CountAsync();
            var activeUsers = await _context.Users.CountAsync(u => u.IsActive);
            var inactiveUsers = totalUsers - activeUsers;

            var usersByRole = await _context.Users
                .Where(u => u.IsActive)
                .GroupBy(u => u.Role)
                .Select(g => new RoleCountDto
                {
                    Role = g.Key ?? "User",
                    Count = g.Count()
                })
                .ToListAsync();

            var totalAccounts = await _context.Accounts
                .CountAsync(a => a.IsActive && a.DeletedAt == null);
            
            var totalTransactions = await _context.Transactions
                .CountAsync(t => t.DeletedAt == null);

            var totalCategories = await _context.Categories
                .CountAsync(c => c.DeletedAt == null);

            return Ok(new AdminStatsDto
            {
                TotalUsers = totalUsers,
                ActiveUsers = activeUsers,
                InactiveUsers = inactiveUsers,
                UsersByRole = usersByRole,
                TotalAccounts = totalAccounts,
                TotalTransactions = totalTransactions,
                TotalCategories = totalCategories
            });
        }

        private int GetCurrentUserId()
        {
            var userIdClaim = User.FindFirst("userId")?.Value 
                ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            
            if (int.TryParse(userIdClaim, out int userId))
            {
                return userId;
            }
            return 0;
        }
    }

    public class SimpleUserDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Currency { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLogin { get; set; }
    }

    public class UserSimpleDto
    {
        public int Id { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
    }

    public class UpdateUserRoleDto
    {
        public string Role { get; set; } = string.Empty;
    }

    public class UpdateUserStatusDto
    {
        public bool IsActive { get; set; }
    }

    public class CreateUserByAdminDto
    {
        public string FullName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string Role { get; set; } = "User";
        public bool IsActive { get; set; } = true;
    }

    public class AdminStatsDto
    {
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int InactiveUsers { get; set; }
        public List<RoleCountDto> UsersByRole { get; set; } = new();
        public int TotalAccounts { get; set; }
        public int TotalTransactions { get; set; }
        public int TotalCategories { get; set; }
    }

    public class RoleCountDto
    {
        public string Role { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}

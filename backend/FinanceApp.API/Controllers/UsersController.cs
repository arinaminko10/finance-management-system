using FinanceApp.API.Data;
using FinanceApp.API.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FinanceApp.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize] // Доступно всем авторизованным пользователям
    public class UsersController : ControllerBase
    {
        private readonly AppDbContext _context;

        public UsersController(AppDbContext context)
        {
            _context = context;
        }

        // GET: api/users/me
        [HttpGet("me")]
        public async Task<ActionResult<CurrentUserDto>> GetCurrentUserInfo()
        {
            var currentUserId = GetCurrentUserId();
            
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == currentUserId && u.IsActive && u.DeletedAt == null);
            
            if (user == null)
            {
                return NotFound(new { message = "Пользователь не найден" });
            }

            return Ok(new CurrentUserDto
            {
                Id = user.Id,
                FullName = user.FullName ?? user.Email,
                Email = user.Email,
                Role = user.Role,
                Currency = user.Currency ?? "RUB",
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt,
                LastLogin = user.LastLogin
            });
        }

        // PUT: api/users/me
        [HttpPut("me")]
        public async Task<IActionResult> UpdateCurrentUser([FromBody] UpdateUserDto dto)
        {
            var currentUserId = GetCurrentUserId();
            
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Id == currentUserId && u.IsActive && u.DeletedAt == null);
            
            if (user == null)
            {
                return NotFound(new { message = "Пользователь не найден" });
            }

            // Обновляем только разрешенные поля
            if (!string.IsNullOrWhiteSpace(dto.FullName))
            {
                user.FullName = dto.FullName.Trim();
            }

            if (!string.IsNullOrWhiteSpace(dto.Currency))
            {
                user.Currency = dto.Currency.Trim();
            }

            user.UpdatedAt = DateTime.UtcNow;
            user.UpdatedBy = currentUserId;

            await _context.SaveChangesAsync();

            return Ok(new { 
                message = "Данные пользователя успешно обновлены",
                user = new CurrentUserDto
                {
                    Id = user.Id,
                    FullName = user.FullName ?? user.Email,
                    Email = user.Email,
                    Role = user.Role,
                    Currency = user.Currency ?? "RUB",
                    IsActive = user.IsActive,
                    CreatedAt = user.CreatedAt,
                    LastLogin = user.LastLogin
                }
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

    // DTO классы (только необходимые)
    public class CurrentUserDto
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

    public class UpdateUserDto
    {
        public string? FullName { get; set; }
        public string? Currency { get; set; }
    }
}

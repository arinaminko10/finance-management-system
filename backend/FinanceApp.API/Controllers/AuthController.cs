using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FinanceApp.API.Data;
using FinanceApp.API.DTOs;
using FinanceApp.API.Models;
using FinanceApp.API.Services;
using FinanceApp.API.Helpers;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Authorization;

namespace FinanceApp.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly ISlavicNameGenerator _nameGenerator;
        private readonly JwtSettings _jwtSettings;

        public AuthController(
            AppDbContext context,
            ISlavicNameGenerator nameGenerator,
            IOptions<JwtSettings> jwtSettings)
        {
            _context = context;
            _nameGenerator = nameGenerator;
            _jwtSettings = jwtSettings.Value;
        }

        [HttpPost("register")]
        public async Task<ActionResult<AuthResponseDto>> Register(RegisterDto dto)
        {
            if (await _context.Users.AnyAsync(u => u.Email == dto.Email))
                return BadRequest(new { message = "Пользователь с таким email уже существует" });

            bool isFirstUser = !await _context.Users.AnyAsync();
            
            string userRole;
            
            if (isFirstUser)
            {
                userRole = UserRole.Admin.ToString();
            }
            else if (!string.IsNullOrEmpty(dto.Role) && 
                    Enum.TryParse<UserRole>(dto.Role, true, out var requestedRole))
            {
                var currentUserId = GetCurrentUserId();
                
                if (currentUserId == 0)
                {
                    userRole = UserRole.User.ToString();
                }
                else
                {
                    var currentUser = await _context.Users.FindAsync(currentUserId);
                    
                    if (currentUser == null || currentUser.Role != UserRole.Admin.ToString())
                    {
                        userRole = UserRole.User.ToString();
                    }
                    else
                    {
                        userRole = requestedRole.ToString();
                    }
                }
            }
            else
            {
                userRole = UserRole.User.ToString();
            }

            var fullName = string.IsNullOrWhiteSpace(dto.FullName) 
                ? _nameGenerator.GenerateFullName() 
                : dto.FullName;

            var user = new User
            {
                FullName = fullName,
                Email = dto.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
                Role = userRole,
                Currency = dto.Currency ?? "RUB",
                IsActive = true,
                CreatedBy = isFirstUser ? 0 : GetCurrentUserId(),
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            if (isFirstUser)
            {
                user.CreatedBy = user.Id;
                await _context.SaveChangesAsync();
            }

            var token = GenerateJwtToken(user);

            return Ok(new AuthResponseDto
            {
                Token = token,
                TokenExpires = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes),
                User = new UserResponseDto
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email,
                    Role = user.Role,
                    CreatedAt = user.CreatedAt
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
        
        [HttpGet("check-first-user")]
        public async Task<IActionResult> CheckFirstUser()
        {
            bool isFirstUser = !await _context.Users.AnyAsync();
            return Ok(new { isFirstUser });
        }

        [HttpPost("login")]
        public async Task<ActionResult<AuthResponseDto>> Login(LoginDto loginDto)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Email == loginDto.Email && u.IsActive);

            if (user == null || !BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash))
            {
                return Unauthorized(new { message = "Неверный email или пароль" });
            }

            user.LastLogin = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            var token = GenerateJwtToken(user);

            return Ok(new AuthResponseDto
            {
                Token = token,
                TokenExpires = DateTime.UtcNow.AddDays(7),
                User = new UserResponseDto
                {
                    Id = user.Id,
                    FullName = user.FullName,
                    Email = user.Email,
                    Role = user.Role,
                    CreatedAt = user.CreatedAt
                }
            });
        }

        [HttpPost("logout")]
        [Authorize]
        public async Task<IActionResult> Logout()
        {
            try
            {
                var userId = GetCurrentUserId();
                var user = await _context.Users.FindAsync(userId);
                
                if (user != null)
                {
                    user.LastLogout = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                }
                
                return Ok(new { message = "Вы успешно вышли из системы" });
            }
            catch (Exception ex)
            {
                return Ok(new { message = "Выход выполнен", warning = ex.Message });
            }
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<ActionResult<UserResponseDto>> GetCurrentUser()
        {
            var userIdClaim = User.FindFirst("userId")?.Value ?? User.FindFirst("id")?.Value;
            if (string.IsNullOrEmpty(userIdClaim) || !int.TryParse(userIdClaim, out int userId))
                return Unauthorized(new { message = "Токен не содержит идентификатора пользователя" });

            var user = await _context.Users.FindAsync(userId);
            if (user == null || !user.IsActive)
                return Unauthorized(new { message = "Пользователь не найден или деактивирован" });

            return Ok(new UserResponseDto
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                CreatedAt = user.CreatedAt
            });
        }

        [HttpGet("generate-name")]
        public ActionResult GenerateSlavicName()
        {
            return Ok(new { fullName = _nameGenerator.GenerateFullName() });
        }

        [HttpGet("check-admin")]
        [Authorize]
        public async Task<IActionResult> CheckAdmin()
        {
            var userId = GetCurrentUserId();
            var user = await _context.Users.FindAsync(userId);
            
            return Ok(new { 
                isAdmin = user?.Role == UserRole.Admin.ToString(),
                isManager = user?.Role == UserRole.Manager.ToString(),
                email = user?.Email 
            });
        }

        [HttpGet("check-manager")]
        [Authorize]
        public async Task<IActionResult> CheckManager()
        {
            var userId = GetCurrentUserId();
            var user = await _context.Users.FindAsync(userId);
            
            return Ok(new { 
                isManager = user?.Role == UserRole.Manager.ToString(),
                email = user?.Email 
            });
        }

        [HttpGet("users")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<IEnumerable<UserResponseDto>>> GetUsersList()
        {
            var users = await _context.Users
                .Where(u => u.IsActive && u.DeletedAt == null)
                .OrderBy(u => u.FullName)
                .Select(u => new UserResponseDto
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    Role = u.Role,
                    CreatedAt = u.CreatedAt
                })
                .ToListAsync();

            return Ok(users);
        }

        private string GenerateJwtToken(User user)
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.ASCII.GetBytes(_jwtSettings.SecretKey);

            var tokenDescriptor = new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim("userId", user.Id.ToString()),
                    new Claim("email", user.Email),
                    new Claim("role", user.Role),
                    new Claim("fullName", user.FullName),
                    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
                }),
                Expires = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpirationMinutes),
                SigningCredentials = new SigningCredentials(
                    new SymmetricSecurityKey(key),
                    SecurityAlgorithms.HmacSha256Signature),
                Issuer = _jwtSettings.Issuer,
                Audience = _jwtSettings.Audience
            };

            return tokenHandler.WriteToken(tokenHandler.CreateToken(tokenDescriptor));
        }
    }
}

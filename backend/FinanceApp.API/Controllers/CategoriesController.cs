using FinanceApp.API.Data;
using FinanceApp.API.DTOs;
using FinanceApp.API.Models;
using FinanceApp.API.Repositories.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace FinanceApp.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class CategoriesController : ControllerBase
    {
        private readonly ICategoryRepository _categoryRepository;
        private readonly AppDbContext _context;

        public CategoriesController(ICategoryRepository categoryRepository, AppDbContext context)
        {
            _categoryRepository = categoryRepository;
            _context = context;
        }

        private int GetUserId()
        {
            var userIdClaim = User.FindFirst("userId")?.Value
                              ?? User.FindFirst("id")?.Value
                              ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return int.Parse(userIdClaim ?? "0");
        }

        private string GetUserRole()
        {
            return User.FindFirst("role")?.Value 
                ?? User.FindFirst(ClaimTypes.Role)?.Value 
                ?? "User";
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<CategoryResponseDto>>> GetCategories()
        {
            var userId = GetUserId();
            var userRole = GetUserRole();

            IQueryable<Category> query = _context.Categories
                .Include(c => c.User)
                .Where(c => c.DeletedAt == null);

            if (userRole != "Admin" && userRole != "Manager")
            {
                query = query.Where(c => c.UserId == userId || c.IsSystem == true);
            }

            var categories = await query.ToListAsync();

            var response = categories.Select(c => new CategoryResponseDto
            {
                Id = c.Id,
                Name = c.Name,
                Description = c.Description,
                Icon = c.Icon,
                Color = c.Color,
                ParentCategoryId = c.ParentCategoryId,
                UserId = c.UserId,
                UserName = c.User?.FullName ?? c.User?.Email,
                IsSystem = c.IsSystem,
                CreatedAt = c.CreatedAt
            });

            return Ok(response);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<CategoryResponseDto>> GetCategory(int id)
        {
            var userId = GetUserId();
            var userRole = GetUserRole();

            IQueryable<Category> query = _context.Categories
                .Include(c => c.User)
                .Where(c => c.Id == id && c.DeletedAt == null);

            if (userRole != "Admin" && userRole != "Manager")
            {
                query = query.Where(c => c.UserId == userId || c.IsSystem == true);
            }

            var category = await query.FirstOrDefaultAsync();

            if (category == null)
            {
                return NotFound(new { message = "Категория не найдена" });
            }

            var response = new CategoryResponseDto
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                Icon = category.Icon,
                Color = category.Color,
                ParentCategoryId = category.ParentCategoryId,
                UserId = category.UserId,
                UserName = category.User?.FullName ?? category.User?.Email,
                IsSystem = category.IsSystem,
                CreatedAt = category.CreatedAt
            };

            return Ok(response);
        }

        [HttpPost]
        public async Task<ActionResult<CategoryResponseDto>> CreateCategory(CategoryCreateDto categoryDto)
        {
            var userId = GetUserId();
            var userRole = GetUserRole();
            
            int targetUserId = userId;
            
            if (userRole == "Admin" && categoryDto.UserId.HasValue && categoryDto.UserId.Value > 0)
            {
                targetUserId = categoryDto.UserId.Value;
            }
            else if (userRole == "Manager")
            {
                if (categoryDto.UserId.HasValue && categoryDto.UserId.Value != userId)
                {
                    return BadRequest(new { message = "Менеджер может создавать категории только для себя" });
                }
                targetUserId = userId;
            }
            else if (categoryDto.UserId.HasValue && categoryDto.UserId.Value != userId && userRole != "Admin")
            {
                return BadRequest(new { message = "Вы можете создавать категории только для себя" });
            }

            if (categoryDto.ParentCategoryId.HasValue)
            {
                var parentCategory = await _context.Categories
                    .FirstOrDefaultAsync(c => c.Id == categoryDto.ParentCategoryId.Value && 
                                           c.DeletedAt == null &&
                                           (c.UserId == targetUserId || c.IsSystem == true));
                
                if (parentCategory == null)
                {
                    return BadRequest(new { message = "Родительская категория не найдена" });
                }
            }

            var category = new Category
            {
                Name = categoryDto.Name,
                Description = categoryDto.Description,
                Icon = categoryDto.Icon,
                Color = categoryDto.Color ?? "#f06292",
                ParentCategoryId = categoryDto.ParentCategoryId,
                UserId = targetUserId,
                IsSystem = (userRole == "Admin" && categoryDto.IsSystem),
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.Categories.Add(category);
            await _context.SaveChangesAsync();

            var response = new CategoryResponseDto
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                Icon = category.Icon,
                Color = category.Color,
                ParentCategoryId = category.ParentCategoryId,
                UserId = category.UserId,
                IsSystem = category.IsSystem,
                CreatedAt = category.CreatedAt
            };

            return CreatedAtAction(nameof(GetCategory), new { id = category.Id }, response);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateCategory(int id, CategoryUpdateDto categoryDto)
        {
            if (id != categoryDto.Id)
            {
                return BadRequest(new { message = "ID не совпадает" });
            }

            var userId = GetUserId();
            var userRole = GetUserRole();

            IQueryable<Category> query = _context.Categories
                .Where(c => c.Id == id && c.DeletedAt == null);

            if (userRole != "Admin")
            {
                query = query.Where(c => c.UserId == userId && c.IsSystem == false);
            }

            var category = await query.FirstOrDefaultAsync();

            if (category == null)
            {
                return NotFound(new { message = "Категория не найдена" });
            }

            if (category.IsSystem && userRole != "Admin")
            {
                return BadRequest(new { message = "Нельзя редактировать системные категории" });
            }

            if (userRole == "Manager" && categoryDto.UserId.HasValue && categoryDto.UserId.Value != category.UserId)
            {
                return BadRequest(new { message = "Менеджер не может менять владельца категории" });
            }

            if (categoryDto.ParentCategoryId.HasValue)
            {
                var parentCategory = await _context.Categories
                    .FirstOrDefaultAsync(c => c.Id == categoryDto.ParentCategoryId.Value && 
                                           c.DeletedAt == null &&
                                           (c.UserId == category.UserId || c.IsSystem == true));
                
                if (parentCategory == null)
                {
                    return BadRequest(new { message = "Родительская категория не найдена" });
                }
            }

            category.Name = categoryDto.Name;
            category.Description = categoryDto.Description;
            category.Icon = categoryDto.Icon;
            category.Color = categoryDto.Color ?? "#f06292";
            category.ParentCategoryId = categoryDto.ParentCategoryId;
            category.UpdatedAt = DateTime.UtcNow;
            category.UpdatedBy = userId;

            if (userRole == "Admin")
            {
                if (categoryDto.UserId.HasValue)
                {
                    category.UserId = categoryDto.UserId.Value;
                }
                category.IsSystem = categoryDto.IsSystem;
            }

            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var userId = GetUserId();
            var userRole = GetUserRole();

            IQueryable<Category> query = _context.Categories.Where(c => c.Id == id);

            if (userRole != "Admin")
            {
                query = query.Where(c => c.UserId == userId && c.IsSystem == false);
            }

            var category = await query.FirstOrDefaultAsync();

            if (category == null)
            {
                return NotFound(new { message = "Категория не найдена" });
            }

            if (category.DeletedAt != null)
            {
                return BadRequest(new { message = "Категория уже удалена" });
            }

            var hasTransactions = await _context.Transactions
                .AnyAsync(t => t.CategoryId == id && t.DeletedAt == null);
                
            var hasBudgets = await _context.Budgets
                .AnyAsync(b => b.CategoryId == id && b.DeletedAt == null);
            
            if (hasTransactions || hasBudgets)
            {
                return BadRequest(new { 
                    message = "Нельзя удалить категорию, так как она связана с транзакциями или бюджетами" 
                });
            }

            category.DeletedAt = DateTime.UtcNow;
            category.DeletedBy = userId;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Категория успешно удалена" });
        }

        [HttpGet("by-user/{userId}")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<IEnumerable<CategoryResponseDto>>> GetCategoriesByUser(int userId)
        {
            var categories = await _context.Categories
                .Include(c => c.User)
                .Where(c => c.UserId == userId && c.DeletedAt == null)
                .Select(c => new CategoryResponseDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    Icon = c.Icon,
                    Color = c.Color,
                    ParentCategoryId = c.ParentCategoryId,
                    UserId = c.UserId,
                    UserName = c.User.FullName ?? c.User.Email,
                    IsSystem = c.IsSystem,
                    CreatedAt = c.CreatedAt
                })
                .ToListAsync();

            return Ok(categories);
        }

        [HttpGet("system")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<IEnumerable<CategoryResponseDto>>> GetSystemCategories()
        {
            var categories = await _context.Categories
                .Include(c => c.User)
                .Where(c => c.IsSystem && c.DeletedAt == null)
                .Select(c => new CategoryResponseDto
                {
                    Id = c.Id,
                    Name = c.Name,
                    Description = c.Description,
                    Icon = c.Icon,
                    Color = c.Color,
                    ParentCategoryId = c.ParentCategoryId,
                    UserId = c.UserId,
                    UserName = c.User.FullName ?? c.User.Email,
                    IsSystem = c.IsSystem,
                    CreatedAt = c.CreatedAt
                })
                .ToListAsync();

            return Ok(categories);
        }
    }
}

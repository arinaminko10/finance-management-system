using FinanceApp.API.DTOs;
using FinanceApp.API.Models;
using FinanceApp.API.Repositories.Interfaces;
using FinanceApp.API.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace FinanceApp.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class TransactionsController : ControllerBase
    {
        private readonly ITransactionRepository _transactionRepository;
        private readonly IBudgetUpdateService _budgetUpdateService;

        public TransactionsController(
            ITransactionRepository transactionRepository,
            IBudgetUpdateService budgetUpdateService)
        {
            _transactionRepository = transactionRepository;
            _budgetUpdateService = budgetUpdateService;
        }

        private int GetUserId()
        {
            var userIdClaim = User.FindFirst("userId")?.Value
                              ?? User.FindFirst("id")?.Value
                              ?? User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (int.TryParse(userIdClaim, out int userId))
                return userId;
            
            return 0;
        }

        private string GetUserRole()
        {
            return User.FindFirst(ClaimTypes.Role)?.Value ?? "User";
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<TransactionResponseDto>>> GetTransactions()
        {
            var userId = GetUserId();
            var userRole = GetUserRole();
            
            IEnumerable<Transaction> transactions;
            
            if (userRole == "Admin" || userRole == "Manager")
            {
                transactions = await _transactionRepository.GetAllForAdminAsync();
            }
            else
            {
                transactions = await _transactionRepository.GetAllAsync(userId);
            }

            var response = transactions.Select(t => new TransactionResponseDto
            {
                Id = t.Id,
                Amount = t.Amount,
                Date = t.Date,
                Description = t.Description,
                IsExpense = t.IsExpense,
                IsTransfer = t.IsTransfer,
                AccountId = t.AccountId,
                AccountName = t.Account?.Name,
                CategoryId = t.CategoryId,
                CategoryName = t.Category?.Name,
                UserId = t.UserId,
                CreatedAt = t.CreatedAt
            }).ToList();

            return Ok(response);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<TransactionResponseDto>> GetTransaction(int id)
        {
            var userId = GetUserId();
            var userRole = GetUserRole();
            
            Transaction? transaction;
            
            if (userRole == "Admin" || userRole == "Manager")
            {
                transaction = await _transactionRepository.GetByIdForAdminAsync(id);
            }
            else
            {
                transaction = await _transactionRepository.GetByIdAsync(id, userId);
            }

            if (transaction == null)
                return NotFound(new { message = "Транзакция не найдена" });

            var response = new TransactionResponseDto
            {
                Id = transaction.Id,
                Amount = transaction.Amount,
                Date = transaction.Date,
                Description = transaction.Description,
                IsExpense = transaction.IsExpense,
                IsTransfer = transaction.IsTransfer,
                AccountId = transaction.AccountId,
                AccountName = transaction.Account?.Name,
                CategoryId = transaction.CategoryId,
                CategoryName = transaction.Category?.Name,
                UserId = transaction.UserId,
                CreatedAt = transaction.CreatedAt
            };

            return Ok(response);
        }

        [HttpPost]
        public async Task<ActionResult<TransactionResponseDto>> CreateTransaction(TransactionCreateDto dto)
        {
            try
            {
                var userId = GetUserId();
                var userRole = GetUserRole();
                
                if (userId == 0)
                    return Unauthorized(new { message = "Пользователь не авторизован" });

                Transaction transaction;
                
                if (userRole == "Admin")
                {
                    int targetUserId = dto.UserId ?? userId;
                    transaction = await _transactionRepository.CreateForAdminAsync(dto, userId, targetUserId);
                }
                else if (userRole == "Manager")
                {
                    if (dto.UserId.HasValue && dto.UserId.Value != userId)
                    {
                        return BadRequest(new { message = "Менеджер может создавать транзакции только для себя" });
                    }
                    transaction = await _transactionRepository.CreateAsync(dto, userId);
                }
                else
                {
                    transaction = await _transactionRepository.CreateAsync(dto, userId);
                }

                if (transaction.IsExpense && !transaction.IsTransfer)
                {
                    await _budgetUpdateService.UpdateBudgetsOnTransactionAsync(transaction);
                }

                var response = new TransactionResponseDto
                {
                    Id = transaction.Id,
                    Amount = transaction.Amount,
                    Date = transaction.Date,
                    Description = transaction.Description,
                    IsExpense = transaction.IsExpense,
                    IsTransfer = transaction.IsTransfer,
                    AccountId = transaction.AccountId,
                    CategoryId = transaction.CategoryId,
                    UserId = transaction.UserId,
                    CreatedAt = transaction.CreatedAt
                };

                return CreatedAtAction(nameof(GetTransaction), new { id = transaction.Id }, response);
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateTransaction(int id, TransactionUpdateDto dto)
        {
            try
            {
                var userId = GetUserId();
                var userRole = GetUserRole();
                
                if (userId == 0)
                    return Unauthorized(new { message = "Пользователь не авторизован" });

                Transaction? oldTransaction = null;
                if (userRole == "Admin" || userRole == "Manager")
                {
                    oldTransaction = await _transactionRepository.GetByIdForAdminAsync(id);
                }
                else
                {
                    oldTransaction = await _transactionRepository.GetByIdAsync(id, userId);
                }

                if (oldTransaction == null)
                    return NotFound(new { message = "Транзакция не найдена" });

                if (userRole != "Admin" && oldTransaction.UserId != userId)
                {
                    return Forbid();
                }

                Transaction newTransaction;
                if (userRole == "Admin")
                {
                    newTransaction = await _transactionRepository.UpdateForAdminAsync(id, dto, userId);
                }
                else if (userRole == "Manager")
                {
                    if (oldTransaction.UserId != userId)
                    {
                        return Forbid();
                    }
                    newTransaction = await _transactionRepository.UpdateAsync(id, dto, userId);
                }
                else
                {
                    newTransaction = await _transactionRepository.UpdateAsync(id, dto, userId);
                }

                if (oldTransaction.IsExpense || newTransaction.IsExpense)
                {
                    await _budgetUpdateService.UpdateBudgetsOnTransactionUpdateAsync(oldTransaction, newTransaction);
                }
                
                return Ok(new { message = "Транзакция успешно обновлена" });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteTransaction(int id)
        {
            try
            {
                var userId = GetUserId();
                var userRole = GetUserRole();
                
                if (userId == 0)
                    return Unauthorized(new { message = "Пользователь не авторизован" });

                Transaction? transaction = null;
                if (userRole == "Admin" || userRole == "Manager")
                {
                    transaction = await _transactionRepository.GetByIdForAdminAsync(id);
                }
                else
                {
                    transaction = await _transactionRepository.GetByIdAsync(id, userId);
                }

                if (transaction == null)
                    return NotFound(new { message = "Транзакция не найдена" });

                if (userRole != "Admin" && transaction.UserId != userId)
                {
                    return Forbid();
                }

                if (userRole == "Admin")
                {
                    await _transactionRepository.SoftDeleteForAdminAsync(id, userId);
                }
                else
                {
                    await _transactionRepository.SoftDeleteAsync(id, userId);
                }

                if (transaction.IsExpense && !transaction.IsTransfer)
                {
                    await _budgetUpdateService.UpdateBudgetsOnTransactionAsync(transaction, true);
                }
                
                return Ok(new { message = "Транзакция успешно удалена" });
            }
            catch (KeyNotFoundException)
            {
                return NotFound(new { message = "Транзакция не найдена" });
            }
            catch (Exception ex)
            {
                return BadRequest(new { message = ex.Message });
            }
        }

        [HttpGet("by-user/{userId}")]
        [Authorize(Roles = "Admin,Manager")]
        public async Task<ActionResult<IEnumerable<TransactionResponseDto>>> GetTransactionsByUser(int userId)
        {
            var transactions = await _transactionRepository.GetAllAsync(userId);

            var response = transactions.Select(t => new TransactionResponseDto
            {
                Id = t.Id,
                Amount = t.Amount,
                Date = t.Date,
                Description = t.Description,
                IsExpense = t.IsExpense,
                IsTransfer = t.IsTransfer,
                AccountId = t.AccountId,
                AccountName = t.Account?.Name,
                CategoryId = t.CategoryId,
                CategoryName = t.Category?.Name,
                UserId = t.UserId,
                CreatedAt = t.CreatedAt
            }).ToList();

            return Ok(response);
        }

        [HttpGet("by-category/{categoryId}")]
        public async Task<ActionResult<IEnumerable<TransactionResponseDto>>> GetTransactionsByCategory(int categoryId)
        {
            var userId = GetUserId();
            var userRole = GetUserRole();
            
            IEnumerable<Transaction> transactions;
            
            if (userRole == "Admin" || userRole == "Manager")
            {
                transactions = await _transactionRepository.GetByCategoryForAdminAsync(categoryId);
            }
            else
            {
                transactions = await _transactionRepository.GetByCategoryAsync(categoryId, userId);
            }

            var response = transactions.Select(t => new TransactionResponseDto
            {
                Id = t.Id,
                Amount = t.Amount,
                Date = t.Date,
                Description = t.Description,
                IsExpense = t.IsExpense,
                IsTransfer = t.IsTransfer,
                AccountId = t.AccountId,
                AccountName = t.Account?.Name,
                CategoryId = t.CategoryId,
                CategoryName = t.Category?.Name,
                UserId = t.UserId,
                CreatedAt = t.CreatedAt
            }).ToList();

            return Ok(response);
        }

        [HttpGet("summary")]
        public async Task<ActionResult<TransactionSummaryDto>> GetTransactionSummary(
            [FromQuery] DateTime? startDate = null,
            [FromQuery] DateTime? endDate = null)
        {
            var userId = GetUserId();
            var userRole = GetUserRole();
            
            var transactions = await _transactionRepository.GetByDateRangeAsync(
                userId, userRole, startDate, endDate);

            var summary = new TransactionSummaryDto
            {
                TotalIncome = transactions.Where(t => !t.IsExpense && !t.IsTransfer)
                    .Sum(t => t.Amount),
                TotalExpenses = transactions.Where(t => t.IsExpense && !t.IsTransfer)
                    .Sum(t => t.Amount),
                TotalTransfers = transactions.Where(t => t.IsTransfer)
                    .Sum(t => t.Amount),
                TransactionCount = transactions.Count(),
                StartDate = startDate,
                EndDate = endDate
            };

            return Ok(summary);
        }
    }
}

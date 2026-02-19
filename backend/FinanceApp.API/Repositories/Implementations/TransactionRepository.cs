using Microsoft.EntityFrameworkCore;
using FinanceApp.API.Data;
using FinanceApp.API.Models;
using FinanceApp.API.Repositories.Interfaces;
using FinanceApp.API.DTOs;
using FinanceApp.API.Services;

namespace FinanceApp.API.Repositories.Implementations
{
    public class TransactionRepository : ITransactionRepository
    {
        private readonly AppDbContext _context;
        private readonly IBudgetUpdateService _budgetUpdateService;

        public TransactionRepository(AppDbContext context, IBudgetUpdateService budgetUpdateService)
        {
            _context = context;
            _budgetUpdateService = budgetUpdateService;
        }

        public async Task<IEnumerable<Transaction>> GetAllAsync(int userId)
        {
            return await _context.Transactions
                .Include(t => t.Account)
                .Include(t => t.Category)
                .Include(t => t.User)
                .Where(t => t.UserId == userId && t.DeletedAt == null)
                .OrderByDescending(t => t.Date)
                .ToListAsync();
        }

        public async Task<Transaction?> GetByIdAsync(int id, int userId)
        {
            return await _context.Transactions
                .Include(t => t.Account)
                .Include(t => t.Category)
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId && t.DeletedAt == null);
        }

        public async Task<Transaction> CreateAsync(TransactionCreateDto dto, int userId)
        {
            return await CreateTransactionInternalAsync(dto, userId, userId);
        }

        public async Task<IEnumerable<Transaction>> GetAllForAdminAsync()
        {
            return await _context.Transactions
                .Include(t => t.Account)
                .Include(t => t.Category)
                .Include(t => t.User)
                .Where(t => t.DeletedAt == null)
                .OrderByDescending(t => t.Date)
                .ToListAsync();
        }

        public async Task<Transaction?> GetByIdForAdminAsync(int id)
        {
            return await _context.Transactions
                .Include(t => t.Account)
                .Include(t => t.Category)
                .Include(t => t.User)
                .FirstOrDefaultAsync(t => t.Id == id && t.DeletedAt == null);
        }

        public async Task<Transaction> CreateForAdminAsync(TransactionCreateDto dto, int adminUserId, int targetUserId)
        {
            return await CreateTransactionInternalAsync(dto, adminUserId, targetUserId);
        }

        public async Task<Transaction> UpdateAsync(int id, TransactionUpdateDto dto, int userId)
        {
            return await UpdateTransactionInternalAsync(id, dto, userId, userId);
        }

        public async Task<Transaction> UpdateForAdminAsync(int id, TransactionUpdateDto dto, int adminUserId)
        {
            var transaction = await GetByIdForAdminAsync(id);
            if (transaction == null)
                throw new KeyNotFoundException("Транзакция не найдена");
            
            return await UpdateTransactionInternalAsync(id, dto, adminUserId, transaction.UserId);
        }

        public async Task SoftDeleteAsync(int id, int userId)
        {
            var transaction = await GetByIdAsync(id, userId);
            if (transaction != null)
            {
                await SoftDeleteTransactionInternalAsync(transaction, userId);
            }
            else
            {
                throw new KeyNotFoundException("Транзакция не найдена или у вас нет к ней доступа");
            }
        }

        public async Task SoftDeleteForAdminAsync(int id, int adminUserId)
        {
            var transaction = await GetByIdForAdminAsync(id);
            if (transaction != null)
            {
                await SoftDeleteTransactionInternalAsync(transaction, adminUserId);
            }
            else
            {
                throw new KeyNotFoundException("Транзакция не найдена");
            }
        }

        public async Task<IEnumerable<Transaction>> GetByCategoryAsync(int categoryId, int userId)
        {
            return await _context.Transactions
                .Include(t => t.Account)
                .Include(t => t.Category)
                .Include(t => t.User)
                .Where(t => t.UserId == userId && 
                           t.CategoryId == categoryId && 
                           t.DeletedAt == null)
                .OrderByDescending(t => t.Date)
                .ToListAsync();
        }

        public async Task<IEnumerable<Transaction>> GetByCategoryForAdminAsync(int categoryId)
        {
            return await _context.Transactions
                .Include(t => t.Account)
                .Include(t => t.Category)
                .Include(t => t.User)
                .Where(t => t.CategoryId == categoryId && t.DeletedAt == null)
                .OrderByDescending(t => t.Date)
                .ToListAsync();
        }

        public async Task<IEnumerable<Transaction>> GetByDateRangeAsync(
            int userId, 
            string userRole, 
            DateTime? startDate, 
            DateTime? endDate)
        {
            var query = _context.Transactions
                .Include(t => t.Account)
                .Include(t => t.Category)
                .Include(t => t.User)
                .Where(t => t.DeletedAt == null);

            if (userRole != "Admin" && userRole != "Manager")
            {
                query = query.Where(t => t.UserId == userId);
            }

            if (startDate.HasValue)
            {
                query = query.Where(t => t.Date >= startDate.Value);
            }
            
            if (endDate.HasValue)
            {
                query = query.Where(t => t.Date <= endDate.Value);
            }

            return await query
                .OrderByDescending(t => t.Date)
                .ToListAsync();
        }

        private async Task UpdateAccountBalance(int accountId, decimal amount, bool isExpense, int updatedByUserId)
        {
            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == accountId && a.DeletedAt == null);

            if (account != null)
            {
                if (isExpense)
                {
                    account.Balance -= amount;
                }
                else
                {
                    account.Balance += amount;
                }
                
                account.UpdatedAt = DateTime.UtcNow;
                account.UpdatedBy = updatedByUserId;
            }
        }

        private async Task RollbackAccountBalance(int accountId, decimal amount, bool isExpense, int updatedByUserId)
        {
            var account = await _context.Accounts
                .FirstOrDefaultAsync(a => a.Id == accountId && a.DeletedAt == null);

            if (account != null)
            {
                if (isExpense)
                {
                    account.Balance += amount;
                }
                else
                {
                    account.Balance -= amount;
                }
                
                account.UpdatedAt = DateTime.UtcNow;
                account.UpdatedBy = updatedByUserId;
            }
        }

        private async Task<Transaction> CreateTransactionInternalAsync(
            TransactionCreateDto dto, 
            int createdByUserId, 
            int targetUserId)
        {
            using var transactionScope = await _context.Database.BeginTransactionAsync();
            try
            {
                var transaction = new Transaction
                {
                    Amount = dto.Amount,
                    Date = dto.Date,
                    Description = dto.Description,
                    IsExpense = dto.IsExpense,
                    IsTransfer = dto.IsTransfer,
                    AccountId = dto.AccountId,
                    CategoryId = dto.CategoryId,
                    UserId = targetUserId,
                    CreatedBy = createdByUserId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Transactions.Add(transaction);
                await UpdateAccountBalance(dto.AccountId, dto.Amount, dto.IsExpense, createdByUserId);
                await _context.SaveChangesAsync();

                if (dto.IsExpense && !dto.IsTransfer)
                {
                    await _budgetUpdateService.UpdateBudgetsOnTransactionAsync(transaction);
                }

                await transactionScope.CommitAsync();
                return transaction;
            }
            catch
            {
                await transactionScope.RollbackAsync();
                throw;
            }
        }

        private async Task<Transaction> UpdateTransactionInternalAsync(
            int id, 
            TransactionUpdateDto dto, 
            int updatedByUserId,
            int targetUserId)
        {
            using var transactionScope = await _context.Database.BeginTransactionAsync();
            try
            {
                Transaction? transaction = await GetByIdForAdminAsync(id);
                if (transaction == null || (targetUserId != 0 && transaction.UserId != targetUserId))
                    throw new KeyNotFoundException("Транзакция не найдена");

                var oldTransaction = new Transaction
                {
                    Amount = transaction.Amount,
                    Date = transaction.Date,
                    IsExpense = transaction.IsExpense,
                    IsTransfer = transaction.IsTransfer,
                    AccountId = transaction.AccountId,
                    CategoryId = transaction.CategoryId,
                    UserId = transaction.UserId
                };

                await RollbackAccountBalance(transaction.AccountId, transaction.Amount, transaction.IsExpense, updatedByUserId);
                
                transaction.Amount = dto.Amount;
                transaction.Date = dto.Date;
                transaction.Description = dto.Description;
                transaction.IsExpense = dto.IsExpense;
                transaction.IsTransfer = dto.IsTransfer;
                transaction.AccountId = dto.AccountId;
                transaction.CategoryId = dto.CategoryId;
                transaction.UpdatedAt = DateTime.UtcNow;
                transaction.UpdatedBy = updatedByUserId;

                await UpdateAccountBalance(dto.AccountId, dto.Amount, dto.IsExpense, updatedByUserId);
                await _context.SaveChangesAsync();

                await _budgetUpdateService.UpdateBudgetsOnTransactionUpdateAsync(oldTransaction, transaction);
                await transactionScope.CommitAsync();

                return transaction;
            }
            catch
            {
                await transactionScope.RollbackAsync();
                throw;
            }
        }

        private async Task SoftDeleteTransactionInternalAsync(
            Transaction transaction, 
            int deletedByUserId)
        {
            using var transactionScope = await _context.Database.BeginTransactionAsync();
            try
            {
                await RollbackAccountBalance(transaction.AccountId, transaction.Amount, transaction.IsExpense, deletedByUserId);
                transaction.DeletedAt = DateTime.UtcNow;
                transaction.DeletedBy = deletedByUserId;

                if (transaction.IsExpense && !transaction.IsTransfer)
                {
                    await _budgetUpdateService.UpdateBudgetsOnTransactionAsync(transaction, true);
                }

                await _context.SaveChangesAsync();
                await transactionScope.CommitAsync();
            }
            catch
            {
                await transactionScope.RollbackAsync();
                throw;
            }
        }
    }
}

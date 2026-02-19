using FinanceApp.API.Data;
using FinanceApp.API.Models;
using Microsoft.EntityFrameworkCore;

namespace FinanceApp.API.Services
{
    public interface IBudgetUpdateService
    {
        Task UpdateBudgetsOnTransactionAsync(Transaction transaction, bool isDelete = false);
        Task UpdateBudgetsOnTransactionUpdateAsync(Transaction oldTransaction, Transaction newTransaction);
        Task RecalculateBudgetAsync(int budgetId);
    }

    public class BudgetUpdateService : IBudgetUpdateService
    {
        private readonly AppDbContext _context;

        public BudgetUpdateService(AppDbContext context)
        {
            _context = context;
        }

        public async Task UpdateBudgetsOnTransactionAsync(Transaction transaction, bool isDelete = false)
        {
            if (transaction.IsTransfer)
                return; // Игнорируем переводы

            // ТОЛЬКО РАСХОДЫ влияют на бюджет
            // ДОХОДЫ НЕ влияют на бюджет вообще!
            if (!transaction.IsExpense)
                return;

            var transactionAmount = transaction.Amount;
            if (isDelete)
            {
                transactionAmount = -transactionAmount; // При удалении отменяем эффект
            }

            // Находим все активные бюджеты для пользователя в дату транзакции
            var budgets = await _context.Budgets
                .Where(b => b.UserId == transaction.UserId &&
                           b.DeletedAt == null &&
                           b.StartDate <= transaction.Date &&
                           b.EndDate >= transaction.Date)
                .ToListAsync();

            foreach (var budget in budgets)
            {
                // Проверяем соответствие категории
                bool shouldUpdate = false;
                
                if (!budget.CategoryId.HasValue && !transaction.CategoryId.HasValue)
                {
                    // Оба без категории
                    shouldUpdate = true;
                }
                else if (budget.CategoryId.HasValue && transaction.CategoryId.HasValue && 
                         budget.CategoryId.Value == transaction.CategoryId.Value)
                {
                    // Категории совпадают
                    shouldUpdate = true;
                }
                else if (!budget.CategoryId.HasValue && transaction.CategoryId.HasValue)
                {
                    // Бюджет без категории, транзакция с категорией
                    shouldUpdate = true;
                }

                if (shouldUpdate)
                {
                    budget.ActualAmount = (budget.ActualAmount ?? 0) + transactionAmount;
                    budget.UpdatedAt = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync();
        }

        public async Task UpdateBudgetsOnTransactionUpdateAsync(Transaction oldTransaction, Transaction newTransaction)
        {
            // Обрабатываем старую транзакцию как удаленную
            if (oldTransaction.IsExpense && !oldTransaction.IsTransfer)
            {
                await UpdateBudgetsOnTransactionAsync(oldTransaction, true);
            }

            // Обрабатываем новую транзакцию как созданную
            if (newTransaction.IsExpense && !newTransaction.IsTransfer)
            {
                await UpdateBudgetsOnTransactionAsync(newTransaction, false);
            }
        }

        public async Task RecalculateBudgetAsync(int budgetId)
        {
            var budget = await _context.Budgets
                .FirstOrDefaultAsync(b => b.Id == budgetId && b.DeletedAt == null);

            if (budget == null)
                return;

            // Пересчитываем только расходы (без доходов и переводов)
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
            budget.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        // Вспомогательный метод для пересчета всех бюджетов пользователя
        public async Task RecalculateUserBudgetsAsync(int userId)
        {
            var budgets = await _context.Budgets
                .Where(b => b.UserId == userId && b.DeletedAt == null)
                .ToListAsync();

            foreach (var budget in budgets)
            {
                await RecalculateBudgetAsync(budget.Id);
            }
        }
    }
}

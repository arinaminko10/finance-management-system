using FinanceApp.API.DTOs;
using FinanceApp.API.Models;

namespace FinanceApp.API.Repositories.Interfaces
{
    public interface ITransactionRepository
    {
        // Методы для User
        Task<IEnumerable<Transaction>> GetAllAsync(int userId);
        Task<Transaction?> GetByIdAsync(int id, int userId);
        Task<Transaction> CreateAsync(TransactionCreateDto dto, int userId);
        Task<Transaction> UpdateAsync(int id, TransactionUpdateDto dto, int userId);
        Task SoftDeleteAsync(int id, int userId);
        
        // Методы для Admin (полный доступ)
        Task<IEnumerable<Transaction>> GetAllForAdminAsync();
        Task<Transaction?> GetByIdForAdminAsync(int id);
        Task<Transaction> CreateForAdminAsync(TransactionCreateDto dto, int adminUserId, int targetUserId);
        Task<Transaction> UpdateForAdminAsync(int id, TransactionUpdateDto dto, int adminUserId);
        Task SoftDeleteForAdminAsync(int id, int adminUserId);

        // Методы фильтрации для всех ролей
        Task<IEnumerable<Transaction>> GetByCategoryAsync(int categoryId, int userId);
        Task<IEnumerable<Transaction>> GetByCategoryForAdminAsync(int categoryId);
        
        // Метод для получения транзакций по диапазону дат
        Task<IEnumerable<Transaction>> GetByDateRangeAsync(int userId, string userRole, DateTime? startDate, DateTime? endDate);
    }
}

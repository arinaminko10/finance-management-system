using FinanceApp.API.DTOs;
using FinanceApp.API.Models;

namespace FinanceApp.API.Repositories.Interfaces
{
    public interface ICategoryRepository
    {
        Task<List<Category>> GetAllAsync(int userId);

        Task<Category?> GetByIdAsync(int id, int userId);

        Task<Category> CreateAsync(Category category);
        Task UpdateAsync(Category category);
        Task SoftDeleteAsync(Category category);
    }
}

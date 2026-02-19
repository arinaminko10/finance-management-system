using FinanceApp.API.Models;
using FinanceApp.API.Services;
using BCrypt.Net;

namespace FinanceApp.API.Data
{
    public static class SeedData
    {
        public static async Task Initialize(AppDbContext context)
        {
            if (context.Users.Any())
            {
                Console.WriteLine("⚠️ Users already exist, skipping seed.");
                return;
            }

            var nameGenerator = new SlavicNameGenerator();

            // 1. Администратор
            var admin = new User
            {
                FullName = "Аришка Повелитель",
                Email = "arina23@swaga.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
                Role = "Admin",
                IsActive = true,
                CreatedBy = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedBy = 1,
                UpdatedAt = DateTime.UtcNow
            };

            // 2. Менеджер
            var manager = new User
            {
                FullName = "Адилька Крутышка Питупи Арбитраж все дела",
                Email = "adilyabillion@rich.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Manager123!"),
                Role = "Manager",
                IsActive = true,
                CreatedBy = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedBy = 1,
                UpdatedAt = DateTime.UtcNow
            };

            // 3. Обычный пользователь
            var user = new User
            {
                FullName = nameGenerator.GenerateFullName(),
                Email = "user@financeapp.com",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("User123!"),
                Role = "User",
                IsActive = true,
                CreatedBy = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedBy = 1,
                UpdatedAt = DateTime.UtcNow
            };

            context.Users.AddRange(admin, manager, user);
            await context.SaveChangesAsync();

            admin.CreatedBy = admin.Id;
            manager.CreatedBy = manager.Id;
            user.CreatedBy = user.Id;
            await context.SaveChangesAsync();

            Console.WriteLine("✅ Seed data created successfully!");
            Console.WriteLine($"Admin: {admin.Email} / Admin123!");
            Console.WriteLine($"Manager: {manager.Email} / Manager123!");
            Console.WriteLine($"User: {user.Email} / User123!");
        }
    }
}
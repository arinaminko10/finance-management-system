using Microsoft.EntityFrameworkCore;
using FinanceApp.API.Models;
using System.Linq.Expressions;

namespace FinanceApp.API.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<Budget> Budgets { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            foreach (var relationship in modelBuilder.Model.GetEntityTypes()
                .SelectMany(e => e.GetForeignKeys()))
            {
                relationship.DeleteBehavior = DeleteBehavior.NoAction;
            }

            // 1. Soft Delete фильтр
            modelBuilder.Entity<User>().HasQueryFilter(u => u.DeletedAt == null);
            modelBuilder.Entity<Account>().HasQueryFilter(a => a.DeletedAt == null);
            modelBuilder.Entity<Category>().HasQueryFilter(c => c.DeletedAt == null);
            modelBuilder.Entity<Transaction>().HasQueryFilter(t => t.DeletedAt == null);
            modelBuilder.Entity<Budget>().HasQueryFilter(b => b.DeletedAt == null);

            // 2. Уникальный Email
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            // 3. Decimal precision
            modelBuilder.Entity<Account>()
                .Property(a => a.Balance)
                .HasPrecision(18, 2);
            
            modelBuilder.Entity<Transaction>()
                .Property(t => t.Amount)
                .HasPrecision(18, 2);
            
            modelBuilder.Entity<Budget>()
                .Property(b => b.PlannedAmount)
                .HasPrecision(18, 2);
            
            modelBuilder.Entity<Budget>()
                .Property(b => b.ActualAmount)
                .HasPrecision(18, 2);

            // 4. Индексы
            modelBuilder.Entity<Transaction>()
                .HasIndex(t => t.Date);
            
            modelBuilder.Entity<Transaction>()
                .HasIndex(t => t.UserId);
            
            modelBuilder.Entity<Transaction>()
                .HasIndex(t => t.AccountId);
            
            modelBuilder.Entity<Budget>()
                .HasIndex(b => b.UserId);
            
            modelBuilder.Entity<Category>()
                .HasIndex(c => c.UserId);
            
            modelBuilder.Entity<Account>()
                .HasIndex(a => a.UserId);
        }
    }
}
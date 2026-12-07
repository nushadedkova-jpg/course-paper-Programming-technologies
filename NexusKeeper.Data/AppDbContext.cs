using Microsoft.EntityFrameworkCore;
using NexusKeeper.Models;

namespace NexusKeeper.Data;

public class AppDbContext : DbContext
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Transaction> Transactions => Set<Transaction>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Email уникален (Use Case "Регистрация")
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // У одного пользователя не может быть двух категорий с одним именем и типом
        modelBuilder.Entity<Category>()
            .HasIndex(c => new { c.UserId, c.Name, c.Type })
            .IsUnique();

        // Тип хранится строкой ("Income"/"Expense") — удобнее читать в БД
        modelBuilder.Entity<Category>()
            .Property(c => c.Type)
            .HasConversion<string>()
            .HasMaxLength(10);

        modelBuilder.Entity<Category>()
            .HasOne(c => c.User)
            .WithMany(u => u.Categories)
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Transaction>()
            .HasOne(t => t.User)
            .WithMany(u => u.Transactions)
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        // Нельзя удалить категорию, пока в ней есть операции
        modelBuilder.Entity<Transaction>()
            .HasOne(t => t.Category)
            .WithMany(c => c.Transactions)
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Transaction>()
            .Property(t => t.Amount)
            .HasPrecision(18, 2);

        modelBuilder.Entity<Transaction>()
            .Ignore(t => t.HasReceipt);

        modelBuilder.Entity<Transaction>()
            .HasIndex(t => new { t.UserId, t.Date });
    }
}

using System.Text.RegularExpressions;
using NexusKeeper.Data.Repositories;
using NexusKeeper.Models;

namespace NexusKeeper.Core.Services;

public interface IAuthService
{
    Task<User> RegisterAsync(string fullName, string email, string password);
    Task<User> LoginAsync(string email, string password);
}

public class AuthService : IAuthService
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);

    private readonly IUserRepository _users;
    private readonly ICategoryRepository _categories;
    private readonly IPasswordHasher _hasher;

    public AuthService(IUserRepository users, ICategoryRepository categories, IPasswordHasher hasher)
    {
        _users = users;
        _categories = categories;
        _hasher = hasher;
    }

    public async Task<User> RegisterAsync(string fullName, string email, string password)
    {
        fullName = (fullName ?? string.Empty).Trim();
        email = NormalizeEmail(email);

        if (fullName.Length is < 2 or > 100)
            throw new BusinessRuleException("Имя должно содержать от 2 до 100 символов.");
        if (!IsValidEmail(email))
            throw new BusinessRuleException("Введите корректный email.");
        if (string.IsNullOrEmpty(password) || password.Length < 6)
            throw new BusinessRuleException("Пароль должен содержать не менее 6 символов.");
        if (await _users.EmailExistsAsync(email))
            throw new BusinessRuleException("Пользователь с таким email уже зарегистрирован.");

        var user = new User
        {
            FullName = fullName,
            Email = email,
            PasswordHash = _hasher.Hash(password)
        };
        await _users.AddAsync(user);
        await _categories.AddRangeAsync(DefaultCategories.For(user.Id));
        return user;
    }

    public async Task<User> LoginAsync(string email, string password)
    {
        var user = await _users.GetByEmailAsync(NormalizeEmail(email));
        if (user is null || !_hasher.Verify(password ?? string.Empty, user.PasswordHash))
            throw new BusinessRuleException("Неверный email или пароль.");
        return user;
    }

    private static string NormalizeEmail(string? email) => (email ?? string.Empty).Trim().ToLowerInvariant();

    private static bool IsValidEmail(string email) => email.Length <= 200 && EmailRegex.IsMatch(email);
}

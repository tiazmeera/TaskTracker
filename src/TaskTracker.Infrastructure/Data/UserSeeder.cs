using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Domain.Entities;
using TaskTracker.Domain.Enums;

namespace TaskTracker.Infrastructure.Data;

public record SeedUser(string Username, string Password, UserRole Role);

public class UserSeeder
{
    private readonly AppDbContext _db;
    private readonly IPasswordHasher<User> _hasher;

    public UserSeeder(AppDbContext db, IPasswordHasher<User> hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    public async Task SeedAsync(IEnumerable<SeedUser> seedUsers)
    {
        foreach (var seed in seedUsers)
        {
            if (await _db.Users.AnyAsync(u => u.Username == seed.Username))
                continue;

            var user = new User { Username = seed.Username, Role = seed.Role };
            user.PasswordHash = _hasher.HashPassword(user, seed.Password);
            _db.Users.Add(user);
        }

        await _db.SaveChangesAsync();
    }
}
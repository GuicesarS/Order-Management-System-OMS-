using OrderManagement.Domain.Entities.User;
using OrderManagement.Domain.Enums;
using OrderManagement.Domain.ValueObjects;
using OrderManagement.Infrastructure.Security.Cryptography;

namespace OrderManagement.Infrastructure.Data.Seed;

public static class DatabaseSeeder
{
    // Cria o primeiro Admin a partir da configuração (SeedAdmin:Email e
    // SeedAdmin:Password). Sem os dois valores não cria nada: só
    // appsettings.Development.json traz valores por omissão.
    public static void Seed(OrderManagementDbContext context, string? adminEmail, string? adminPassword)
    {
        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
            return;

        if (context.Users.Any())
            return;

        var admin = new User(
            name: "Admin",
            email: Email.Create(adminEmail),
            passwordHash: new PasswordHasher().Hash(adminPassword),
            role: UserRole.Admin
        );

        context.Users.Add(admin);
        context.SaveChanges();
    }
}

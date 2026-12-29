using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OrderManagement.Communication.Dtos.Auth;
using OrderManagement.Communication.Dtos.User;
using OrderManagement.Communication.Responses;
using OrderManagement.Infrastructure.Data;

namespace OrderManagement.IntegrationTests;

// Arranca a API real em memória e troca só a base de dados: SQLite em memória
// em vez de SQL Server, para os testes correrem sem serviços externos.
public class OmsApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "admin-test-password";

    private const string OperatorEmail = "operator@test.local";
    private const string OperatorPassword = "operator-test-password";

    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected virtual bool ConfigureSeedAdmin => true;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // A base em memória existe enquanto esta ligação estiver aberta.
        _connection.Open();

        builder.UseEnvironment("Testing");
        builder.UseSetting("Settings:Jwt:SigningKey", new string('t', 64));
        builder.UseSetting("Settings:Jwt:ExpirationTimeMinutes", "5");

        if (ConfigureSeedAdmin)
        {
            builder.UseSetting("SeedAdmin:Email", AdminEmail);
            builder.UseSetting("SeedAdmin:Password", AdminPassword);
        }

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<OrderManagementDbContext>>();
            services.AddDbContext<OrderManagementDbContext>(options => options
                .UseSqlite(_connection)
                .ReplaceService<IMigrator, SchemaFromModelMigrator>());
        });
    }

    public HttpClient CreateHttpsClient() =>
        CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

    public Task<HttpClient> CreateAdminClientAsync() => CreateLoggedInClientAsync(AdminEmail, AdminPassword);

    public async Task<HttpClient> CreateOperatorClientAsync()
    {
        using (var scope = Services.CreateScope())
        {
            var context = scope.ServiceProvider.GetRequiredService<OrderManagementDbContext>();
            if (!context.Users.Any(u => u.Email.Value == OperatorEmail))
            {
                var admin = await CreateAdminClientAsync();
                var response = await admin.PostAsJsonAsync("/api/User", new CreateUserDto
                {
                    Name = "Operator",
                    Email = OperatorEmail,
                    Password = OperatorPassword,
                    Role = "Operator"
                });
                response.EnsureSuccessStatusCode();
            }
        }

        return await CreateLoggedInClientAsync(OperatorEmail, OperatorPassword);
    }

    private async Task<HttpClient> CreateLoggedInClientAsync(string email, string password)
    {
        var client = CreateHttpsClient();
        var response = await client.PostAsJsonAsync("/api/Auth/login", new LoginDto { Email = email, Password = password });
        response.EnsureSuccessStatusCode();

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.AccessToken);
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _connection.Dispose();
    }
}

// As migrations são T-SQL e não correm em SQLite. Quando o Program chama
// Migrate(), o esquema é criado a partir do modelo do EF Core.
public class SchemaFromModelMigrator(ICurrentDbContext current) : IMigrator
{
    public void Migrate(string? targetMigration = null) => current.Context.Database.EnsureCreated();

    public Task MigrateAsync(string? targetMigration = null, CancellationToken cancellationToken = default) =>
        current.Context.Database.EnsureCreatedAsync(cancellationToken);

    public string GenerateScript(
        string? fromMigration = null,
        string? toMigration = null,
        MigrationsSqlGenerationOptions options = MigrationsSqlGenerationOptions.Default) =>
        throw new NotSupportedException();
}

using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using OrderManagement.Communication.Dtos.Auth;
using OrderManagement.Communication.Responses;
using OrderManagement.Infrastructure.Data;

namespace OrderManagement.IntegrationTests;

public class AuthenticationTests(OmsApiFactory factory) : IClassFixture<OmsApiFactory>
{
    [Fact]
    public async Task Login_WithValidCredentials_ReturnsToken()
    {
        var response = await LoginAsync(OmsApiFactory.AdminEmail, OmsApiFactory.AdminPassword);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>();
        auth!.AccessToken.Should().NotBeNullOrWhiteSpace();
    }

    [Theory]
    [InlineData(OmsApiFactory.AdminEmail, "wrong-password")]
    [InlineData("nobody@test.local", OmsApiFactory.AdminPassword)]
    public async Task Login_WithInvalidCredentials_ReturnsUnauthorized(string email, string password)
    {
        var response = await LoginAsync(email, password);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Theory]
    [InlineData("/api/Customer")]
    [InlineData("/api/Customer/3f2504e0-4f89-41d3-9a0c-0305e82c3301")]
    [InlineData("/api/Order")]
    [InlineData("/api/Order/3f2504e0-4f89-41d3-9a0c-0305e82c3301")]
    public async Task Get_CustomersAndOrders_WithoutToken_ReturnsUnauthorized(string url)
    {
        var response = await factory.CreateHttpsClient().GetAsync(url);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Get_Products_WithoutToken_ReturnsOk()
    {
        var response = await factory.CreateHttpsClient().GetAsync("/api/Product");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public void Startup_WithoutSeedAdminSettings_CreatesNoUsers()
    {
        using var factoryWithoutSeed = new FactoryWithoutSeedAdmin();
        using var scope = factoryWithoutSeed.Services.CreateScope();

        scope.ServiceProvider.GetRequiredService<OrderManagementDbContext>().Users.Should().BeEmpty();
    }

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        factory.CreateHttpsClient().PostAsJsonAsync("/api/Auth/login", new LoginDto { Email = email, Password = password });

    private class FactoryWithoutSeedAdmin : OmsApiFactory
    {
        protected override bool ConfigureSeedAdmin => false;
    }
}

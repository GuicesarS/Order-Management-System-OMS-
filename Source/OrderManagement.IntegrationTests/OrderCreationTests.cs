using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using OrderManagement.Communication.Dtos.Customer;
using OrderManagement.Communication.Dtos.Order;
using OrderManagement.Communication.Dtos.OrderItem;
using OrderManagement.Communication.Dtos.Product;
using OrderManagement.Communication.Responses;

namespace OrderManagement.IntegrationTests;

public class OrderCreationTests(OmsApiFactory factory) : IClassFixture<OmsApiFactory>
{
    [Fact]
    public async Task CreateOrder_AsAdmin_ReturnsCreatedAndCanBeRead()
    {
        var admin = await factory.CreateAdminClientAsync();
        var order = await BuildValidOrderAsync(admin);

        var response = await admin.PostAsJsonAsync("/api/Order", order);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await response.Content.ReadFromJsonAsync<OrderResponse>();
        created!.TotalAmount.Should().Be(20m);

        var stored = await admin.GetFromJsonAsync<OrderResponse>(response.Headers.Location);
        stored!.Id.Should().Be(created.Id);
        stored.Items.Should().HaveCount(1);
    }

    [Fact]
    public async Task CreateOrder_AsOperator_ReturnsForbidden()
    {
        var order = await BuildValidOrderAsync(await factory.CreateAdminClientAsync());
        var operatorClient = await factory.CreateOperatorClientAsync();

        var response = await operatorClient.PostAsJsonAsync("/api/Order", order);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetOrders_AsOperator_ReturnsOk()
    {
        var operatorClient = await factory.CreateOperatorClientAsync();

        var response = await operatorClient.GetAsync("/api/Order");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static async Task<CreateOrderDto> BuildValidOrderAsync(HttpClient admin)
    {
        var customer = await PostAsync<CustomerResponse>(admin, "/api/Customer", new CreateCustomerDto
        {
            Name = "Test Customer",
            Email = "customer@test.local",
            Phone = "3519000000000",
            Address = "Test Street 1"
        });

        var product = await PostAsync<ProductResponse>(admin, "/api/Product", new CreateProductDto
        {
            Name = "Test Product",
            Sku = "SKU-1",
            Price = 10m,
            StockQuantity = 5,
            IsActive = true
        });

        return new CreateOrderDto
        {
            CustomerId = customer.Id,
            Items = [new CreateOrderItemDto { ProductId = product.Id, Quantity = 2, UnitPrice = 10m }]
        };
    }

    private static async Task<T> PostAsync<T>(HttpClient client, string url, object body)
    {
        var response = await client.PostAsJsonAsync(url, body);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }
}

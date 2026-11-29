using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EticaretMicroservice.Basket.Api.Consumers;
using EticaretMicroservice.Basket.Api.Models;
using EticaretMicroservice.Basket.IntegrationTests.Infrastructure;
using EticaretMicroservice.Shared.Events;
using FluentAssertions;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace EticaretMicroservice.Basket.IntegrationTests;

[Collection(BasketApiCollection.Name)]
public class BasketTests(BasketApiFactory factory)
{
    private const string BasketUrl = "/api/basket";

    [Fact]
    public async Task Get_Anonymous_ReturnsUnauthorized()
    {
        using var client = factory.CreateClient();
        using var response = await client.GetAsync(BasketUrl);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Get_WithoutSavedBasket_ReturnsEmptyBasketForCurrentUser()
    {
        var userId = Guid.NewGuid().ToString();
        using var client = CreateClient(userId);

        var basket = await GetBasketAsync(client);

        basket.UserId.Should().Be(userId);
        basket.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Post_ThenGet_ReturnsSavedItemsAndTotalPrice()
    {
        var userId = Guid.NewGuid().ToString();
        using var client = CreateClient(userId);
        var items = new[] { CreateItem("product-1", 2, 12.50m), CreateItem("product-2", 3, 4.25m) };
        await SaveBasketAsync(client, userId, items);

        using var response = await client.GetAsync(BasketUrl);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var basket = json.Deserialize<CustomerBasket>(new JsonSerializerOptions(JsonSerializerDefaults.Web));

        basket!.UserId.Should().Be(userId);
        basket.Items.Should().BeEquivalentTo(items, options => options.WithStrictOrdering());
        json.GetProperty("totalPrice").GetDecimal().Should().Be(37.75m);
    }

    [Fact]
    public async Task Post_DropsItemsWithZeroOrNegativeQuantity()
    {
        var userId = Guid.NewGuid().ToString();
        using var client = CreateClient(userId);
        var validItem = CreateItem("valid", 2, 10m);

        await SaveBasketAsync(client, userId, validItem,
            CreateItem("zero", 0, 5m), CreateItem("negative", -1, 5m));

        var basket = await GetBasketAsync(client);
        basket.Items.Should().BeEquivalentTo(new[] { validItem });
    }

    [Fact]
    public async Task Post_WithAnotherUserId_SavesOnlyForAuthenticatedUser()
    {
        var userId = Guid.NewGuid().ToString();
        var otherUserId = Guid.NewGuid().ToString();
        using var client = CreateClient(userId);
        using var otherClient = CreateClient(otherUserId);
        var originalItem = CreateItem("original", 1, 10m);
        var newItem = CreateItem("new", 2, 25m);
        await SaveBasketAsync(otherClient, otherUserId, originalItem);

        await SaveBasketAsync(client, otherUserId, newItem);

        var basket = await GetBasketAsync(client);
        basket.UserId.Should().Be(userId);
        basket.Items.Should().BeEquivalentTo(new[] { newItem });

        var otherBasket = await GetBasketAsync(otherClient);
        otherBasket.UserId.Should().Be(otherUserId);
        otherBasket.Items.Should().BeEquivalentTo(new[] { originalItem });
    }

    [Fact]
    public async Task Delete_ThenGet_ReturnsEmptyBasket()
    {
        var userId = Guid.NewGuid().ToString();
        using var client = CreateClient(userId);
        await SaveBasketAsync(client, userId, CreateItem("product-1", 1, 10m));
        (await GetBasketAsync(client)).Items.Should().ContainSingle();

        using var response = await client.DeleteAsync(BasketUrl);
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var basket = await GetBasketAsync(client);
        basket.UserId.Should().Be(userId);
        basket.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Post_SetsRedisExpirationOfAboutThirtyDaysOnUserIdKey()
    {
        var userId = Guid.NewGuid().ToString();
        using var client = CreateClient(userId);
        await SaveBasketAsync(client, userId, CreateItem("product-1", 1, 10m));

        using var redis = await ConnectionMultiplexer.ConnectAsync(factory.RedisConnectionString);
        var database = redis.GetDatabase();

        (await database.KeyExistsAsync(userId)).Should().BeTrue();
        var ttl = await database.KeyTimeToLiveAsync(userId);
        ttl.Should().NotBeNull();
        ttl!.Value.Should().BeGreaterThan(TimeSpan.FromDays(29)).And.BeLessThanOrEqualTo(TimeSpan.FromDays(30));
    }

    [Fact]
    public async Task PaymentCompleted_ClearsOnlyBuyersBasket()
    {
        var buyerId = Guid.NewGuid().ToString();
        var otherUserId = Guid.NewGuid().ToString();
        using var buyerClient = CreateClient(buyerId);
        using var otherClient = CreateClient(otherUserId);
        var otherItem = CreateItem("other-product", 3, 20m);
        await SaveBasketAsync(buyerClient, buyerId, CreateItem("paid-product", 1, 12m));
        await SaveBasketAsync(otherClient, otherUserId, otherItem);
        (await GetBasketAsync(buyerClient)).Items.Should().ContainSingle();

        var harness = factory.Services.GetRequiredService<ITestHarness>();
        var consumer = harness.GetConsumerHarness<BasketPaymentCompletedEventConsumer>();
        var correlationId = Guid.NewGuid();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));

        await harness.Bus.Publish(new PaymentCompletedEvent
        {
            CorrelationId = correlationId,
            BuyerId = buyerId,
            OrderId = 1
        }, timeout.Token);

        (await consumer.Consumed.Any<PaymentCompletedEvent>(
            message => message.Context.Message.CorrelationId == correlationId, timeout.Token)).Should().BeTrue();

        var buyerBasket = await GetBasketAsync(buyerClient);
        buyerBasket.UserId.Should().Be(buyerId);
        buyerBasket.Items.Should().BeEmpty();

        var otherBasket = await GetBasketAsync(otherClient);
        otherBasket.UserId.Should().Be(otherUserId);
        otherBasket.Items.Should().BeEquivalentTo(new[] { otherItem });
    }

    private HttpClient CreateClient(string userId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, userId);
        return client;
    }

    private static async Task<CustomerBasket> GetBasketAsync(HttpClient client)
    {
        using var response = await client.GetAsync(BasketUrl);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<CustomerBasket>())!;
    }

    private static async Task SaveBasketAsync(HttpClient client, string userId, params BasketItem[] items)
    {
        var basket = new CustomerBasket { UserId = userId, Items = items.ToList() };
        using var response = await client.PostAsJsonAsync(BasketUrl, basket);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    private static BasketItem CreateItem(string productId, int quantity, decimal price) => new()
    {
        ProductId = productId,
        ProductName = $"Ürün {productId}",
        ImageUrl = $"/images/{productId}.png",
        Quantity = quantity,
        Price = price
    };
}

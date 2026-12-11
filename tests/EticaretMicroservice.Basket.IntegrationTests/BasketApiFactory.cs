using System.Security.Cryptography;
using System.Text;
using EticaretMicroservice.Basket.Api.Services;
using EticaretMicroservice.Basket.IntegrationTests.Infrastructure;
using MassTransit;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Testcontainers.Redis;

namespace EticaretMicroservice.Basket.IntegrationTests;

public class BasketApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private static readonly string TestPublicKey = CreatePublicKey();
    private readonly RedisContainer _redisContainer = new RedisBuilder("redis:7-alpine").Build();

    public string RedisConnectionString => _redisContainer.GetConnectionString();

    public FakeCatalogClient Catalog { get; } = new();

    public Task InitializeAsync() => _redisContainer.StartAsync();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Redis:ConnectionString", _redisContainer.GetConnectionString());
        builder.UseSetting("Jwt:PublicKey", TestPublicKey);
        // Açık OTLP exporter her host kapanışında erişilemeyen collector'ı bekler
        builder.UseSetting("OTEL_SDK_DISABLED", "true");

        builder.ConfigureTestServices(services =>
        {
            services.AddMassTransitTestHarness();
            services.RemoveAll<ICatalogClient>();
            services.AddSingleton<ICatalogClient>(Catalog);
            services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName;
                    options.DefaultChallengeScheme = TestAuthHandler.SchemeName;
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, _ => { });
        });
    }

    public override async ValueTask DisposeAsync()
    {
        try
        {
            await base.DisposeAsync();
        }
        finally
        {
            await _redisContainer.DisposeAsync();
        }
    }

    Task IAsyncLifetime.DisposeAsync() => DisposeAsync().AsTask();

    private static string CreatePublicKey()
    {
        using var rsa = RSA.Create(2048);
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(rsa.ExportSubjectPublicKeyInfoPem()));
    }
}

[CollectionDefinition(Name)]
public class BasketApiCollection : ICollectionFixture<BasketApiFactory>
{
    public const string Name = "BasketApi";
}

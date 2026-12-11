using EticaretMicroservice.Basket.Api.Consumers;
using EticaretMicroservice.Basket.Api.Services;
using EticaretMicroservice.Shared.Extensions;
using HealthChecks.UI.Client;
using MassTransit;
using Microsoft.Extensions.Http.Resilience;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using OpenTelemetry.Logs;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSharedSwagger();

builder.Services.AddSharedOpenTelemetry(builder.Configuration, "Basket.Api");
builder.Logging.AddOpenTelemetry(loggingOptions =>
{
    loggingOptions.IncludeFormattedMessage = true;
    loggingOptions.IncludeScopes = true;
    loggingOptions.AddOtlpExporter(); // Logları OTLP üzerinden Aspire Dashboard'a gönderir
});
var redisConnString = builder.Configuration["Redis:ConnectionString"]
    ?? builder.Configuration.GetConnectionString("Redis")
    ?? "localhost:6379";

builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = redisConnString;
});

builder.Services.AddScoped<IBasketService, BasketService>();

// Sepet okunurken ürün fiyatları katalogdan tazelenir; Catalog'a erişim, zaman aşımı ve retry politikası burada tanımlanır
var catalogUrl = builder.Configuration["ServiceUrls:Catalog"] ?? "http://catalog.api:8080";

builder.Services.AddHttpClient<ICatalogClient, CatalogClient>(client =>
{
    client.BaseAddress = new Uri(catalogUrl);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
})
.AddStandardResilienceHandler(options =>
{
    options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(2);
    options.TotalRequestTimeout.Timeout = TimeSpan.FromSeconds(5);
    options.Retry.MaxRetryAttempts = 1;
});

var rabbitHost = builder.Configuration["RabbitMQ:Host"] ?? "localhost";
var rabbitUser = builder.Configuration["RabbitMQ:Username"] ?? "guest";
var rabbitPass = builder.Configuration["RabbitMQ:Password"] ?? "guest";

builder.Services.AddHealthChecks()
    .AddRedis(
        redisConnectionString: redisConnString,
        name: "Basket-Redis",
        tags: new[] { "cache", "redis" })
    .AddRabbitMQ(
        rabbitConnectionString: $"amqp://{rabbitUser}:{rabbitPass}@{rabbitHost}:5672/",
        name: "Basket-RabbitMQ",
        tags: new[] { "messagebus", "rabbitmq" });

// Ödeme tamamlanınca kullanıcının sepeti temizlenir
builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<BasketPaymentCompletedEventConsumer>();

    x.SetKebabCaseEndpointNameFormatter();

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(rabbitHost, "/", h =>
        {
            h.Username(rabbitUser);
            h.Password(rabbitPass);
        });

        cfg.ConfigureSharedRetryAndDeadLetter(context);

        cfg.ReceiveEndpoint("basket-payment-completed-queue", e =>
        {
            e.ConfigureConsumer<BasketPaymentCompletedEventConsumer>(context);
        });
    });
});

builder.Services.AddSharedCors();

builder.Services.AddSharedJwtAuthentication(builder.Configuration);

var app = builder.Build();

app.UseCustomExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(CorsExtensions.PolicyName);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks("/health", new HealthCheckOptions
{
    Predicate = _ => true,
    ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse
});

app.Run();

// WebApplicationFactory<Program> entegrasyon testlerinin erişebilmesi için
public partial class Program { }
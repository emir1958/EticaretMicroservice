using EticaretMicroservice.Services.Order.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace EticaretMicroservice.IntegrationTests;

[Collection(OrderApiCollection.Name)]
public class OrderFulfillmentMigrationTests(OrderApiFactory factory)
{
    [Fact]
    public async Task AddOrderFulfillmentStatus_BackfillsExistingOrdersByOrderStatus()
    {
        var connectionString = factory.GetConnectionString($"OrderDb_Fulfillment_{Guid.NewGuid():N}");
        await using var context = new OrderDbContext(new DbContextOptionsBuilder<OrderDbContext>()
            .UseSqlServer(connectionString, o => o.MigrationsAssembly(typeof(OrderDbContext).Assembly.FullName))
            .Options);
        var migrator = context.GetService<IMigrator>();

        await migrator.MigrateAsync("20261122174848_AddOrderCreatedDateIndex");
        await context.Database.ExecuteSqlRawAsync("""
            INSERT INTO ordering.Orders
                (BuyerId, CreatedDate, OrderStatus, City, District, Street, ZipCode, Line, ContactName, Phone, CorrelationId)
            VALUES (N'legacy-1', SYSUTCDATETIME(), 1, N'İstanbul', N'Kadıköy', N'Moda', N'34710', N'No:1', N'Alıcı', N'', NEWID()),
                   (N'legacy-2', SYSUTCDATETIME(), 2, N'İstanbul', N'Kadıköy', N'Moda', N'34710', N'No:2', N'Alıcı', N'', NEWID()),
                   (N'legacy-3', SYSUTCDATETIME(), 3, N'İstanbul', N'Kadıköy', N'Moda', N'34710', N'No:3', N'Alıcı', N'', NEWID())
            """);

        await migrator.MigrateAsync("20261129133452_AddOrderFulfillmentStatus");

        var statuses = await context.Orders.AsNoTracking()
            .OrderBy(o => o.BuyerId)
            .Select(o => (int)o.FulfillmentStatus)
            .ToListAsync();
        statuses.Should().Equal(1, 4, 1);
    }
}

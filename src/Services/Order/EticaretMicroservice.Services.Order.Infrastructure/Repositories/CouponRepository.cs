using EticaretMicroservice.Services.Order.Application.Interfaces;
using EticaretMicroservice.Services.Order.Domain.Entities;
using EticaretMicroservice.Services.Order.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EticaretMicroservice.Services.Order.Infrastructure.Repositories;

public class CouponRepository : ICouponRepository
{
    private readonly OrderDbContext _context;

    public CouponRepository(OrderDbContext context)
    {
        _context = context;
    }

    public Task<Coupon?> GetByCodeAsync(string code, CancellationToken cancellationToken = default) =>
        _context.Coupons
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Code == code, cancellationToken);

    // Koşul ve artış tek UPDATE ifadesinde olduğu için iki sipariş aynı anda gelse de limit aşılmaz
    public async Task<bool> TryRedeemAsync(string code, DateTime now, CancellationToken cancellationToken = default)
    {
        var affected = await _context.Coupons
            .Where(c => c.Code == code && c.UsedCount < c.UsageLimit && c.ExpiresAt > now)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.UsedCount, c => c.UsedCount + 1), cancellationToken);

        return affected == 1;
    }

    public Task ReleaseAsync(string code, CancellationToken cancellationToken = default) =>
        _context.Coupons
            .Where(c => c.Code == code && c.UsedCount > 0)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.UsedCount, c => c.UsedCount - 1), cancellationToken);
}

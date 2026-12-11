using EticaretMicroservice.Services.Order.Domain.Entities;

namespace EticaretMicroservice.Services.Order.Application.Interfaces;

public interface ICouponRepository
{
    Task<Coupon?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    // Kullanım sayacını yalnızca limit dolmamış ve süresi bitmemişse artırır; başarılıysa true döner
    Task<bool> TryRedeemAsync(string code, DateTime now, CancellationToken cancellationToken = default);
}

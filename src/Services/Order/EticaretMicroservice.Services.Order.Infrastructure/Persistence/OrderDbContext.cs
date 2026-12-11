using EticaretMicroservice.Services.Order.Domain.Entities;
using EticaretMicroservice.Services.Order.Domain.Enums;
using MassTransit;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;

namespace EticaretMicroservice.Services.Order.Infrastructure.Persistence
{
    public class OrderDbContext : DbContext
    {
        public const string DefaultSchema = "ordering";

        public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options)
        {
        }

        public DbSet<Domain.Entities.Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<IdempotentRequest> IdempotentRequests { get; set; }
        public DbSet<Coupon> Coupons { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema(DefaultSchema);

            modelBuilder.Entity<Domain.Entities.Order>(b =>
            {
                b.ToTable("Orders");
                b.HasKey(o => o.Id);
                b.Property(o => o.RowVersion).IsRowVersion();
                b.Property(o => o.CouponCode).HasMaxLength(50);

                // Kullanıcının sipariş geçmişi ve timeout taraması için
                b.HasIndex(o => new { o.BuyerId, o.CreatedDate });
                b.HasIndex(o => new { o.OrderStatus, o.CreatedDate });
                // Admin listesi ("en yeni siparişler") ve dönem raporları CreatedDate'e göre sıralar/filtreler
                b.HasIndex(o => o.CreatedDate);

                // Saga anahtarı: her siparişin süreci tekil olarak bu değerle bulunur
                b.HasIndex(o => o.CorrelationId).IsUnique();

                // Address value object'i Orders tablosunun kolonlarında tutulur
                b.OwnsOne(o => o.Address, a =>
                {
                    a.Property(p => p.ContactName).HasColumnName("ContactName").HasMaxLength(100);
                    a.Property(p => p.Phone).HasColumnName("Phone").HasMaxLength(11);
                    a.Property(p => p.City).HasColumnName("City").HasMaxLength(50);
                    a.Property(p => p.District).HasColumnName("District").HasMaxLength(50);
                    a.Property(p => p.Street).HasColumnName("Street").HasMaxLength(100);
                    a.Property(p => p.ZipCode).HasColumnName("ZipCode").HasMaxLength(10);
                    a.Property(p => p.Line).HasColumnName("Line").HasMaxLength(250);
                });

                b.HasMany(o => o.OrderItems)
                 .WithOne()
                 .HasForeignKey("OrderId")
                 .OnDelete(DeleteBehavior.Cascade);

                b.HasMany(o => o.History)
                 .WithOne()
                 .HasForeignKey("OrderId")
                 .IsRequired()
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<OrderHistoryEntry>(b =>
            {
                b.ToTable("OrderHistory");
                b.HasKey(h => h.Id);
                b.Property(h => h.Note).HasMaxLength(500);
            });

            modelBuilder.Entity<OrderItem>(b =>
            {
                b.ToTable("OrderItems");
                b.HasKey(i => i.Id);
                b.Property(i => i.Price).HasPrecision(18, 2);
                b.Property(i => i.DiscountAmount).HasPrecision(18, 2);
            });

            modelBuilder.Entity<Coupon>(b =>
            {
                b.ToTable("Coupons");
                b.HasKey(c => c.Id);
                b.Property(c => c.Code).HasMaxLength(50).IsRequired();
                b.HasIndex(c => c.Code).IsUnique();
                b.Property(c => c.Value).HasPrecision(18, 2);

                // Admin kupon ekranı yok: örnek kuponlar migration ile eklenir
                b.HasData(
                    new { Id = 1, Code = "HOSGELDIN10", Type = CouponType.Percent, Value = 10m, ExpiresAt = new DateTime(2030, 12, 31, 0, 0, 0, DateTimeKind.Utc), UsageLimit = 1000, UsedCount = 0 },
                    new { Id = 2, Code = "SEPET100", Type = CouponType.FixedAmount, Value = 100m, ExpiresAt = new DateTime(2030, 12, 31, 0, 0, 0, DateTimeKind.Utc), UsageLimit = 100, UsedCount = 0 });
            });

            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<IdempotentRequest>(b =>
            {
                b.ToTable("IdempotentRequests", "ordering");
                b.HasKey(x => x.Id);
                b.Property(x => x.OperationName).HasMaxLength(500).IsRequired();
            });

            // MassTransit transactional outbox/inbox tabloları
            modelBuilder.AddInboxStateEntity();
            modelBuilder.AddOutboxMessageEntity();
            modelBuilder.AddOutboxStateEntity();

            // Order saga instance tablosu
            new OrderStateMap().Configure(modelBuilder);
        }
    }
}
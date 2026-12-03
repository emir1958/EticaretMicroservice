using System.Data.Common;
using Microsoft.Extensions.Logging;

namespace EticaretMicroservice.Shared.Extensions
{
    public static class DatabaseStartupRetry
    {
        private const int MaxAttempts = 12;
        private static readonly TimeSpan Delay = TimeSpan.FromSeconds(10);

        // Azure SQL serverless uykudan yaklaşık bir dakikada döner, bu sürede bağlantılar hata verir (40613).
        // Yalnızca açılış migration'ı içindir; DbContext'in çalışma zamanı davranışını değiştirmez.
        public static void Run(Action migrate, ILogger logger)
        {
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    migrate();
                    return;
                }
                catch (Exception ex) when (attempt < MaxAttempts && IsDatabaseError(ex))
                {
                    logger.LogWarning(ex, "Veritabanı henüz hazır değil (deneme {Attempt}/{MaxAttempts}).", attempt, MaxAttempts);
                    Thread.Sleep(Delay);
                }
            }
        }

        // EF, geçici SQL hatalarını InvalidOperationException içine sarabildiği için tüm zincire bakılır
        private static bool IsDatabaseError(Exception? ex) =>
            ex is not null && (ex is DbException || IsDatabaseError(ex.InnerException));
    }
}

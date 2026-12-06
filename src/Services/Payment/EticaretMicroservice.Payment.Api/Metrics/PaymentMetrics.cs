using System.Diagnostics.Metrics;

namespace EticaretMicroservice.Payment.Api.Metrics;

public static class PaymentMetrics
{
    private static readonly Meter Meter = new("EticaretMicroservice.Payment");

    public static readonly Counter<long> Processed = Meter.CreateCounter<long>("payments.processed");

    public static void RecordSucceeded() => Processed.Add(1, new KeyValuePair<string, object?>("result", "succeeded"));

    public static void RecordFailed() => Processed.Add(1, new KeyValuePair<string, object?>("result", "failed"));
}

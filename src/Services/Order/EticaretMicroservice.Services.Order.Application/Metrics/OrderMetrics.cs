using System.Diagnostics.Metrics;

namespace EticaretMicroservice.Services.Order.Application.Metrics;

public static class OrderMetrics
{
    private static readonly Meter Meter = new("EticaretMicroservice.Order");

    public static readonly Counter<long> OrdersCreated = Meter.CreateCounter<long>("orders.created");

    public static readonly Counter<long> StatusTransitions = Meter.CreateCounter<long>("orders.status_transitions");

    public static readonly Histogram<double> SagaDuration = Meter.CreateHistogram<double>("order_saga.duration", "s");

    public static void RecordTerminal(string status, DateTime sagaCreatedAt)
    {
        var tag = new KeyValuePair<string, object?>("status", status);
        StatusTransitions.Add(1, tag);
        SagaDuration.Record((DateTime.UtcNow - sagaCreatedAt).TotalSeconds, tag);
    }
}

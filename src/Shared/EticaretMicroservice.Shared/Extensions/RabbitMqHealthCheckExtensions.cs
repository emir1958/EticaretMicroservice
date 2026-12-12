using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;

namespace EticaretMicroservice.Shared.Extensions;

public static class RabbitMqHealthCheckExtensions
{
    // HealthChecks.Rabbitmq 9 bağlantıyı kendisi kurmaz; IConnection'ı biz veririz.
    // Bağlantı ilk kontrolde açılır, başarısız olursa bir sonraki kontrolde yeniden denenir.
    public static IHealthChecksBuilder AddRabbitMqHealthCheck(
        this IHealthChecksBuilder builder, string amqpUri, string name, IEnumerable<string> tags)
    {
        var gate = new object();
        Task<IConnection>? connection = null;

        Task<IConnection> GetConnection()
        {
            lock (gate)
            {
                if (connection is null || connection.IsFaulted)
                    connection = new ConnectionFactory { Uri = new Uri(amqpUri) }.CreateConnectionAsync();
                return connection;
            }
        }

        return builder.AddRabbitMQ(_ => GetConnection(), name: name, tags: tags);
    }
}

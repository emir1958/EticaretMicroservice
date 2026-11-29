using System.Net;
using FluentAssertions;

namespace EticaretMicroservice.Gateway.IntegrationTests;

public class OrderRoutesTests(GatewayFactory factory) : IClassFixture<GatewayFactory>
{
    [Theory]
    [InlineData("/api/orders/user/123/cancel")]
    [InlineData("/api/orders/123/fulfillment")]
    public async Task PostOrderAction_ReachesForwarder(string path)
    {
        using var client = factory.CreateClientWithOwnIp();

        var status = await GatewayFactory.SendAsync(client, HttpMethod.Post, path, GatewayFactory.CreateToken("buyer-123"));

        status.Should().Be(HttpStatusCode.OK);
    }
}

using System.Text;
using McpBridge.Application.Messaging.Lem.MapMcpMessage;
using McpBridge.Domain.Messaging.Lem;

namespace McpBridge.Application.Tests.Messaging.Lem;

// TODO(L-14): move under Messaging/Lem/MapMcpMessage/ to mirror the source.
public class McpMessageClassifierTests
{
    [Theory]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/call\"}", LemKind.Request)]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{}}", LemKind.Response)]
    [InlineData("{\"jsonrpc\":\"2.0\",\"id\":\"a\",\"error\":{\"code\":-1}}", LemKind.Response)]
    [InlineData("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}", LemKind.Notification)]
    [InlineData("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/progress\"}", LemKind.StreamDelta)]
    [InlineData("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/cancelled\"}", LemKind.Cancel)]
    public void MapsMcpMessagesToLemKinds(string json, LemKind expected) =>
        Assert.Equal(expected, McpMessageClassifier.Classify(Encoding.UTF8.GetBytes(json)).Kind);
}

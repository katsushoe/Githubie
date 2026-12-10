using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using FluentAssertions;
using Githubie.Infrastructure.Configuration;
using Xunit;

namespace Githubie.Cli.Tests;

public sealed class UserHostTransportTests
{
    private static UserHostConnection Connection => new(Guid.NewGuid(), "test-sid", 1, 123, 456,
        "http://127.0.0.1:45460/mcp", "session-secret-never-print");

    [Fact]
    public async Task Initialize_NegotiatedProtocolIsUsedForSubsequentRequests()
    {
        var requests = 0;
        using var factory = new Factory((request, _) =>
        {
            requests++;
            if (requests == 1)
            {
                request.Headers.Contains("MCP-Protocol-Version").Should().BeFalse();
                return Task.FromResult(JsonResponse("{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{\"protocolVersion\":\"2025-11-25\"}}"));
            }
            request.Headers.GetValues("MCP-Protocol-Version").Single().Should().Be("2025-11-25");
            return Task.FromResult(JsonResponse("{\"jsonrpc\":\"2.0\",\"id\":2,\"result\":{}}"));
        });
        var client = new UserHostMcpClient(factory);
        await client.SendAsync(Connection, "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\"}", TestContext.Current.CancellationToken);
        await client.SendAsync(Connection, "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/list\"}", TestContext.Current.CancellationToken);
        requests.Should().Be(2);
    }

    [Fact]
    public async Task SseTransport_ForwardsNotificationsAndResponseWithoutPrintingCredential()
    {
        using var factory = new Factory((request, _) =>
        {
            request.Headers.GetValues("X-Githubie-Session").Single().Should().Be(Connection.Credential);
            var sse = "event: message\ndata: {\"jsonrpc\":\"2.0\",\"method\":\"notifications/message\",\"params\":{}}\n\nevent: message\ndata: {\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{\"ok\":true}}\n\n";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(sse, Encoding.UTF8, "text/event-stream") });
        });
        var frames = new List<string>();
        await new UserHostMcpClient(factory).StreamAsync(Connection, "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/call\",\"params\":{}}",
            frame => { frames.Add(frame); return Task.CompletedTask; }, TestContext.Current.CancellationToken);
        frames.Should().HaveCount(2);
        frames[0].Should().Contain("notifications/message");
        frames[1].Should().Contain("\"id\":1");
        string.Join('\n', frames).Should().NotContain(Connection.Credential);
    }

    [Fact]
    public async Task StdioBridge_KeepsRequestIdAndStandardJsonRpcOutput()
    {
        using var factory = new Factory(async (request, cancellationToken) =>
        {
            using var document = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(cancellationToken));
            var id = document.RootElement.GetProperty("id").Clone();
            return JsonResponse(JsonSerializer.Serialize(new { jsonrpc = "2.0", id, result = new { ok = true } }));
        });
        var input = new QueuedReader();
        input.Add("{\"jsonrpc\":\"2.0\",\"id\":\"client-42\",\"method\":\"tools/list\"}");
        using var output = new CompletingWriter(input);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        (await UserHostStdioBridge.RunAsync(Connection, new UserHostMcpClient(factory), input, output, timeout.Token)).Should().Be(0);
        using var parsed = JsonDocument.Parse(output.ToString());
        parsed.RootElement.GetProperty("id").GetString().Should().Be("client-42");
        output.ToString().Should().NotContain(Connection.Credential).And.NotContain("ready");
    }

    [Fact]
    public async Task StdioCancellation_CancelsPendingHttpRequestAndReturnsCancellationError()
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var factory = new Factory(async (_, cancellationToken) =>
        {
            started.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return JsonResponse("{}");
        });
        var input = new QueuedReader();
        input.Add("{\"jsonrpc\":\"2.0\",\"id\":9,\"method\":\"tools/call\",\"params\":{}}");
        using var output = new CompletingWriter(input);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        var bridge = UserHostStdioBridge.RunAsync(Connection, new UserHostMcpClient(factory), input, output, timeout.Token);
        await started.Task.WaitAsync(timeout.Token);
        input.Add("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/cancelled\",\"params\":{\"requestId\":9}}");
        (await bridge).Should().Be(0);
        using var parsed = JsonDocument.Parse(output.ToString());
        parsed.RootElement.GetProperty("id").GetInt32().Should().Be(9);
        parsed.RootElement.GetProperty("error").GetProperty("code").GetInt32().Should().Be(-32800);
    }

    [Fact]
    public async Task StandardInputReader_DecodesUtf8JapaneseRegardlessOfConsoleCodePage()
    {
        const string request = "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/call\",\"params\":{\"arguments\":{\"body\":\"## 未署名のインストーラーについて\\n\\\"引用\\\" ✅\"}}}";
        using var reader = UserHostStdioBridge.CreateStandardInputReader(new MemoryStream(Encoding.UTF8.GetBytes(request + "\n")));

        (await reader.ReadLineAsync(TestContext.Current.CancellationToken)).Should().Be(request);
    }

    [Fact]
    public async Task StdioBridge_ForwardsJapaneseBodyUnchangedToTheHost()
    {
        const string body = "## 未署名のインストーラーについて\n\"引用\" ✅";
        string? forwardedBody = null;
        using var factory = new Factory(async (request, cancellationToken) =>
        {
            using var document = JsonDocument.Parse(await request.Content!.ReadAsByteArrayAsync(cancellationToken));
            forwardedBody = document.RootElement.GetProperty("params").GetProperty("arguments").GetProperty("body").GetString();
            return JsonResponse("{\"jsonrpc\":\"2.0\",\"id\":7,\"result\":{\"ok\":true}}");
        });
        var line = JsonSerializer.Serialize(new { jsonrpc = "2.0", id = 7, method = "tools/call", @params = new { name = "github_release_update", arguments = new { body } } },
            new JsonSerializerOptions { Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        using var standardInput = UserHostStdioBridge.CreateStandardInputReader(new MemoryStream(Encoding.UTF8.GetBytes(line + "\n")));
        var input = new QueuedReader();
        input.Add((await standardInput.ReadLineAsync(TestContext.Current.CancellationToken))!);
        using var output = new CompletingWriter(input);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));

        (await UserHostStdioBridge.RunAsync(Connection, new UserHostMcpClient(factory), input, output, timeout.Token)).Should().Be(0);

        forwardedBody.Should().Be(body);
    }

    [Fact]
    public async Task StdioBridge_MalformedLineReturnsParseErrorAndKeepsServingLaterRequests()
    {
        using var factory = new Factory((_, _) => Task.FromResult(JsonResponse("{\"jsonrpc\":\"2.0\",\"id\":3,\"result\":{\"ok\":true}}")));
        var input = new QueuedReader();
        input.Add("{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/call\",\"params\":{\"body\":\"unterminated}");
        input.Add("[1,2]");
        input.Add("{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/list\"}");
        using var output = new CompletingWriter(input, lines: 3);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));

        (await UserHostStdioBridge.RunAsync(Connection, new UserHostMcpClient(factory), input, output, timeout.Token)).Should().Be(0);

        var replies = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(reply => JsonDocument.Parse(reply).RootElement).ToArray();
        replies.Should().HaveCount(3);
        replies[0].GetProperty("error").GetProperty("code").GetInt32().Should().Be(-32700);
        replies[0].GetProperty("id").ValueKind.Should().Be(JsonValueKind.Null);
        replies[1].GetProperty("error").GetProperty("code").GetInt32().Should().Be(-32600);
        replies[2].GetProperty("id").GetInt32().Should().Be(3);
        replies[2].GetProperty("result").GetProperty("ok").GetBoolean().Should().BeTrue();
    }

    private static HttpResponseMessage JsonResponse(string body) => new(HttpStatusCode.OK)
    { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task MetadataOwnerRejection_RefreshesCredentialOnceAndForwardsGeneration()
    {
        var calls = 0;
        var resolutions = 0;
        var refreshed = Connection with { Credential = "rotated-secret", Generation = "new-generation" };
        using var factory = new Factory((request, _) =>
        {
            calls++;
            if (calls == 1) return Task.FromResult(OwnerRejected());
            request.Headers.GetValues("X-Githubie-Session").Single().Should().Be(refreshed.Credential);
            request.Headers.GetValues("X-Githubie-Generation").Single().Should().Be(refreshed.Generation);
            return Task.FromResult(JsonResponse("{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{}}"));
        });
        var client = new UserHostMcpClient(factory, () => { resolutions++; return refreshed; });
        var result = await client.SendAsync(Connection, "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/list\"}", TestContext.Current.CancellationToken);
        calls.Should().Be(2);
        resolutions.Should().Be(1);
        result.Should().NotContain(refreshed.Credential);
    }

    [Theory]
    [InlineData("tools/list", 2, 1)]
    [InlineData("tools/call", 1, 1)]
    public async Task RepeatedOwnerRejection_IsBoundedAndNeverReplaysMutation(string method, int attempts, int refreshes)
    {
        var calls = 0;
        var resolutions = 0;
        using var factory = new Factory((_, _) => { calls++; return Task.FromResult(OwnerRejected()); });
        var client = new UserHostMcpClient(factory, () => { resolutions++; return Connection; });
        var send = () => client.SendAsync(Connection,
            JsonSerializer.Serialize(new { jsonrpc = "2.0", id = 1, method, @params = new { name = "github_repository_commit" } }),
            TestContext.Current.CancellationToken);
        await send.Should().ThrowAsync<HttpRequestException>().WithMessage("user_host_owner_rejected");
        calls.Should().Be(attempts);
        resolutions.Should().Be(refreshes);
    }

    [Fact]
    public async Task HostRestart_MutationIsNotReplayedAndLaterRequestsUseRefreshedConnection()
    {
        var calls = 0;
        var resolutions = 0;
        var original = Connection with { Generation = "old-generation" };
        var refreshed = original with { Credential = "rotated-secret", Generation = "new-generation" };
        using var factory = new Factory((request, _) =>
        {
            calls++;
            if (request.Headers.GetValues("X-Githubie-Generation").Single() != refreshed.Generation)
                return Task.FromResult(OwnerRejected());
            request.Headers.GetValues("X-Githubie-Session").Single().Should().Be(refreshed.Credential);
            return Task.FromResult(JsonResponse("{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{}}"));
        });
        var client = new UserHostMcpClient(factory, () => { resolutions++; return refreshed; });
        const string mutation = "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/call\",\"params\":{\"name\":\"github_repository_commit\"}}";
        var first = () => client.SendAsync(original, mutation, TestContext.Current.CancellationToken);
        await first.Should().ThrowAsync<UserHostMcpClient.UserHostRequestNotExecutedException>();
        calls.Should().Be(1);
        (await client.SendAsync(original, mutation, TestContext.Current.CancellationToken)).Should().NotBeNull();
        (await client.SendAsync(original, "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/call\",\"params\":{\"name\":\"github_repository_status\"}}",
            TestContext.Current.CancellationToken)).Should().NotBeNull();
        calls.Should().Be(3);
        resolutions.Should().Be(1);
    }

    [Fact]
    public async Task HostRestart_MetadataRefreshIsKeptForLaterMutations()
    {
        var resolutions = 0;
        var original = Connection with { Generation = "old-generation" };
        var refreshed = original with { Credential = "rotated-secret", Generation = "new-generation" };
        using var factory = new Factory((request, _) =>
            Task.FromResult(request.Headers.GetValues("X-Githubie-Generation").Single() == refreshed.Generation
                ? JsonResponse("{\"jsonrpc\":\"2.0\",\"id\":1,\"result\":{}}") : OwnerRejected()));
        var client = new UserHostMcpClient(factory, () => { resolutions++; return refreshed; });
        await client.SendAsync(original, "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/list\"}", TestContext.Current.CancellationToken);
        (await client.SendAsync(original, "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/call\",\"params\":{\"name\":\"github_push\"}}",
            TestContext.Current.CancellationToken)).Should().NotBeNull();
        resolutions.Should().Be(1);
    }

    [Fact]
    public async Task StdioBridge_HostRestartReportsMutationAsNotExecuted()
    {
        var refreshed = Connection with { Credential = "rotated-secret", Generation = "new-generation" };
        using var factory = new Factory((_, _) => Task.FromResult(OwnerRejected()));
        var input = new QueuedReader();
        input.Add("{\"jsonrpc\":\"2.0\",\"id\":7,\"method\":\"tools/call\",\"params\":{\"name\":\"github_push\"}}");
        using var output = new CompletingWriter(input);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        (await UserHostStdioBridge.RunAsync(Connection, new UserHostMcpClient(factory, () => refreshed), input, output, timeout.Token))
            .Should().Be(0);
        using var parsed = JsonDocument.Parse(output.ToString());
        parsed.RootElement.GetProperty("id").GetInt32().Should().Be(7);
        parsed.RootElement.GetProperty("error").GetProperty("message").GetString().Should().Contain("was not executed");
        output.ToString().Should().NotContain(refreshed.Credential);
    }

    [Fact]
    public async Task TransportFailure_NeverRefreshesOrReplaysMutation()
    {
        var calls = 0;
        var resolutions = 0;
        using var factory = new Factory((_, _) => { calls++; throw new HttpRequestException("dispatch outcome unknown"); });
        var client = new UserHostMcpClient(factory, () => { resolutions++; return Connection; });
        var send = () => client.SendAsync(Connection,
            "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/call\",\"params\":{\"name\":\"github_repository_commit\"}}",
            TestContext.Current.CancellationToken);
        await send.Should().ThrowAsync<HttpRequestException>();
        calls.Should().Be(1);
        resolutions.Should().Be(0);
    }

    private static HttpResponseMessage OwnerRejected()
    {
        var response = new HttpResponseMessage(HttpStatusCode.Forbidden);
        response.Headers.Add("X-Githubie-Error", "user_host_owner_rejected");
        return response;
    }

    private sealed class Factory(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : IHttpClientFactory, IDisposable
    {
        private readonly Handler _handler = new(respond);
        public HttpClient CreateClient(string name) => new(_handler, disposeHandler: false) { Timeout = Timeout.InfiniteTimeSpan };
        public void Dispose() => _handler.Dispose();
    }
    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => respond(request, cancellationToken);
    }
    private sealed class QueuedReader : TextReader
    {
        private readonly Channel<string> _lines = Channel.CreateUnbounded<string>();
        public void Add(string line) => _lines.Writer.TryWrite(line);
        public void Complete() => _lines.Writer.TryComplete();
        public override async ValueTask<string?> ReadLineAsync(CancellationToken cancellationToken)
        {
            while (await _lines.Reader.WaitToReadAsync(cancellationToken))
                if (_lines.Reader.TryRead(out var line)) return line;
            return null;
        }
    }
    private sealed class CompletingWriter(QueuedReader input, int lines = 1) : StringWriter
    {
        private int _written;

        public override Task WriteLineAsync(string? value)
        {
            WriteLine(value);
            if (Interlocked.Increment(ref _written) >= lines) input.Complete();
            return Task.CompletedTask;
        }
    }
}

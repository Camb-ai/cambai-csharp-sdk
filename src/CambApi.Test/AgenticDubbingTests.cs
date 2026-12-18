using System.Net;
using System.Text;
using System.Text.Json;
using CambApi.Core;
using NUnit.Framework;

namespace CambApi.Test;

// HTTP responses are mocked; these tests do not call the backend or a language model.
[TestFixture]
public class AgenticDubbingTests
{
    [TestCase(null, null)]
    [TestCase(EndToEndDubbingRequestPayloadMode.Standard, null)]
    [TestCase(EndToEndDubbingRequestPayloadMode.Agentic, "Keep the tone formal.")]
    [TestCase(null, "Ignored in standard mode.")]
    [TestCase(EndToEndDubbingRequestPayloadMode.Agentic, "")]
    public async Task CreateSendsOnlySuppliedAgentOptions(
        EndToEndDubbingRequestPayloadMode? mode, string? prompt)
    {
        using var handler = new StubHandler(async request =>
        {
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Post));
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/apis/dub"));
            Assert.That(request.RequestUri.Query, Is.EqualTo("?run_id=42"));
            Assert.That(request.Headers.GetValues("x-api-key"), Is.EqualTo(new[] { "test-key" }));
            Assert.That(request.Content!.Headers.ContentType!.MediaType, Is.EqualTo("application/json"));
            using var json = JsonDocument.Parse(await request.Content.ReadAsStringAsync());
            var body = json.RootElement;
            Assert.That(body.GetProperty("video_url").GetString(), Is.EqualTo("https://example.com/video.mp4"));
            Assert.That(body.GetProperty("source_language").GetInt32(), Is.EqualTo(1));
            Assert.That(body.GetProperty("target_languages")[0].GetInt32(), Is.EqualTo(54));
            Assert.That(body.GetProperty("project_name").GetString(), Is.EqualTo("Example"));
            Assert.That(body.TryGetProperty("run_id", out _), Is.False);
            Assert.That(body.TryGetProperty("mode", out var modeJson), Is.EqualTo(mode.HasValue));
            if (mode.HasValue)
                Assert.That(modeJson.GetString(), Is.EqualTo(mode.Value == EndToEndDubbingRequestPayloadMode.Agentic ? "agentic" : "standard"));
            Assert.That(body.TryGetProperty("prompt", out var promptJson), Is.EqualTo(prompt != null));
            if (prompt != null)
                Assert.That(promptJson.GetString(), Is.EqualTo(prompt));
            return JsonResponse("{\"task_id\":\"agent_example\"}");
        });
        using var http = new HttpClient(handler);
        var client = CreateClient(http);
        var result = await client.Dub.EndToEndDubbingAsync(new EndToEndDubbingRequestPayload
        {
            RunId = 42,
            VideoUrl = "https://example.com/video.mp4",
            SourceLanguage = 1,
            TargetLanguages = new[] { 54 },
            ProjectName = "Example",
            Mode = mode,
            Prompt = prompt
        });
        Assert.That(result.TaskId, Is.EqualTo("agent_example"));
    }

    [Test]
    public void RequestSerializationOmitsUnsetOptions()
    {
        var request = new EndToEndDubbingRequestPayload { VideoUrl = "url", SourceLanguage = 1 };
        using var json = JsonDocument.Parse(JsonSerializer.Serialize(request));
        Assert.That(json.RootElement.TryGetProperty("mode", out _), Is.False);
        Assert.That(json.RootElement.TryGetProperty("prompt", out _), Is.False);
        request.Mode = EndToEndDubbingRequestPayloadMode.Standard;
        request.Prompt = "";
        using var supplied = JsonDocument.Parse(JsonSerializer.Serialize(request));
        Assert.That(supplied.RootElement.GetProperty("mode").GetString(), Is.EqualTo("standard"));
        Assert.That(supplied.RootElement.GetProperty("prompt").GetString(), Is.Empty);
    }

    [TestCase("PENDING", null)]
    [TestCase("SUCCESS", 123)]
    [TestCase("ERROR", 123)]
    public async Task PollAcceptsAgentTaskIdAndStructuredMessage(string status, int? runId)
    {
        using var handler = new StubHandler(request =>
        {
            Assert.That(request.Method, Is.EqualTo(HttpMethod.Get));
            Assert.That(request.RequestUri!.AbsolutePath, Is.EqualTo("/apis/dub/agent_example"));
            return Task.FromResult(JsonResponse(JsonSerializer.Serialize(new
            {
                status,
                run_id = runId,
                exception_reason = (string?)null,
                message = new { side = status == "ERROR" ? "agent" : null, detail = "details", agent = new { runs = new[] { 123 } } }
            })));
        });
        using var http = new HttpClient(handler);
        var result = await CreateClient(http).Dub.GetEndToEndDubbingStatusAsync(
            "agent_example", new GetEndToEndDubbingStatusDubTaskIdGetRequest());
        Assert.That(result.Status.ToString().ToUpperInvariant(), Is.EqualTo(status));
        Assert.That(result.RunId, Is.EqualTo(runId));
        Assert.That(result.Message!.Value.IsT0, Is.True);
        var message = result.Message.Value.AsT0;
        Assert.That(((JsonElement)message["detail"]!).GetString(), Is.EqualTo("details"));
        Assert.That(((JsonElement)message["agent"]!).GetProperty("runs")[0].GetInt32(), Is.EqualTo(123));
    }

    [TestCase("\"legacy message\"")]
    [TestCase("null")]
    public async Task PollStillAcceptsLegacyMessages(string message)
    {
        using var handler = new StubHandler(_ => Task.FromResult(JsonResponse(
            "{\"status\":\"SUCCESS\",\"run_id\":123,\"message\":" + message + "}")));
        using var http = new HttpClient(handler);
        var result = await CreateClient(http).Dub.GetEndToEndDubbingStatusAsync(
            "standard-task", new GetEndToEndDubbingStatusDubTaskIdGetRequest());
        if (message == "null")
            Assert.That(result.Message, Is.Null);
        else
            Assert.That(result.Message!.Value.AsT1, Is.EqualTo("legacy message"));
    }

    private static CambApiClient CreateClient(HttpClient http) => new("test-key", new ClientOptions
    {
        BaseUrl = "https://example.com/apis",
        HttpClient = http
    });

    private static HttpResponseMessage JsonResponse(string json) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
    };

    private sealed class StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => respond(request);
    }
}
